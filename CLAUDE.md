# CLAUDE.md

Multiplayer prop hunt game. Hunters shoot and use abilities; props disguise as objects in the map.

- **Unity 6000.3.14f1**, URP 17.3
- **Netcode for GameObjects 2.13** (client-host), Unity Relay via `com.unity.services.multiplayer` (room codes)
- **Input System 1.19** through a `PlayerInput` component
- **Multiplayer Play Mode** for local testing with clones

The Unity project lives in `3D Multiplayer/`, not the repo root. Build scenes: `Assets/Scenes/Main Menu Scene.unity` and `Assets/Scenes/Game Scene.unity`.

## Folder layout (`3D Multiplayer/Assets/`)

| Folder | What's in it |
|---|---|
| `Scripts/Managers/` | `GameManager` (rounds, teams, win condition), `GameSettings` (host's synced and saved game settings), `TeamSelectManager` (team selection screen), `AudioManager` |
| `Scripts/Network/` | `ConnectionManager`, `RelayManager` |
| `Scripts/Player/` | Player components: movement, shooting, health, data, model swapping, spectator camera |
| `Scripts/Player/Abilities/` | `Ability` base class and every ability (`DecoyAbility`, `InvisAbility`, `GrenadeAbility`, ...) |
| `Scripts/Player/UI/` | `PlayerUIManager`, `InputIndicator` |
| `Scripts/Props/` | `Prop`, `PropRegistry` |
| `Scripts/UI/` | Lobby and main menu UI, `Rebind/` for key rebinding |
| `Scripts/Tools/` | `TagReference` (serializable tag field) |
| `Scripts/Editor/` | Editor-only tools: `TagReferenceDrawer`, Prop Registration Tool (`Tools > Prop Registration Tool`) |
| `Scripts/Z_Unused/` | Old code kept for reference. Not used; don't build on it. |
| `Assets/Graphics/`, `Particles/` | Third-party Asset Store packs. Don't edit their scripts; copy or wrap instead. |
| `Prefabs/Player/Player.prefab` | The networked player. Holds almost every player component and the player UI. |
| `Prefabs/UI/` | Local UI prefabs: game setting rows and team selection player chips |
| `DefaultNetworkPrefabs.asset` | The Network Prefabs list the NetworkManager uses |
| `Input System/InputSystem_Actions.inputactions` | All input actions |

## Code conventions

- Fields are private `[SerializeField]`; use `[field: SerializeField] public X Name { get; private set; }` for read-only public values.
- References to components on the same object are cached in `Awake` as `myX` (e.g. `myMovement`, `myData`, `myUiManager`).
- Singletons expose `public static X Instance { get; private set; }` (`GameManager`, `AudioManager`, `ConnectionManager`). Prefer `X.Instance` over `FindFirstObjectByType<X>()`.
- RPC methods use the NGO 2.x `[Rpc(SendTo.X)]` attribute and are named after the target: `...ServerRpc`, `...OwnerRpc`, or just `...Rpc` for `SendTo.Everyone`.
- Getters are `GetX()` methods rather than properties, e.g. `GetPlayerTeam()`, `GetGameStarted()`.
- Tags are referenced with `TagReference` fields, not string literals. New tags must also be added to `ProjectSettings/TagManager.asset`.
- New abilities inherit from `Ability` and override `CanActivate`, `OnActivateServer`/`OnEndServer`, and `OnActivateOwner`/`OnEndOwner`. `Ability` handles the cooldown and duration timing with synced server time. Add the ability component to `Player.prefab` and to the `hunterAbilities` or `propAbilities` array on `AbilityManager`.

## Networking rules

- **The server decides.** Damage, team changes, spawning and despawning happen on the server. Clients ask with a `ServerRpc`, and the server checks the request again (team, ammo, cooldown) before acting.
- `Spawn()` / `Despawn()` only work on the server, and only on objects that have a `NetworkObject`. Local-only effects (particles, trails, audio) use `Instantiate` / `Destroy`.
- Every prefab spawned at runtime with `Spawn()` must be in `DefaultNetworkPrefabs.asset`. Otherwise clients fail with "NetworkPrefab could not be found".
- `NetworkVariable.OnValueChanged` does **not** fire for the value an object spawns with. Subscribe in `OnNetworkSpawn` and then call the handler once by hand (see `PlayerData.OnNetworkSpawn`).
- Plain fields like `GameManager.gameStarted` only exist on the server. Code that runs on clients must use a `NetworkVariable` instead, such as the player's team.
- Effects every player should see go through one `[Rpc(SendTo.Everyone)]` from the server, which passes positions as parameters (see `PlayerShooting.PlayShootEffectsRpc`, `Grenade.ExplosionEffectsRpc`).

## Input

- `PlayerInput` uses **Send Messages**: actions call `OnActionName(InputValue value)` on the player's components.
- **Project-wide Actions must stay set to None** in Project Settings > Input System. If it's set, every action map is enabled at once and inputs like pause fire twice.
- The action maps are `Player`, `Spectator` and `UI`. `PlayerMovement.SetSpectating` switches between `Player` and `Spectator` with `SwitchCurrentActionMap`. An action both maps need (look, zoom, pause) must be in both.

## Unity gotchas in this repo

- Move or rename assets in the Unity Project window, never in the file system, so the `.meta` GUIDs move with them.
- `Fonts/kingsbridge cd rg SDF.asset` gets rewritten every time the game runs, because TextMeshPro regenerates its dynamic atlas. Revert it before committing: `git checkout origin/main -- "3D Multiplayer/Assets/Fonts/kingsbridge cd rg SDF.asset"`.
- NGO rewrites `GlobalObjectIdHash` / `m_InScenePlaced` in prefabs depending on how they were last saved. This is noise; it's harmless.
- The War FX package (`Assets/Graphics/JMO Assets/WarFX`) is stored in Unity's binary format, so its diffs can't be read.
- `GameObject.SetActive(false)` in `Awake` stops children's `Start` from running until they're shown. Don't set references a hidden object needs in its own `Start`.
- If Multiplayer Play Mode clones break, delete `3D Multiplayer/Library/VP` and reopen the project.

## Agent workflow

Always divide work that changes the project between subagents, all running **Opus 5.6**:

1. **Planner** (one agent): investigates and writes the plan. Changes nothing.
2. **Builder** (one agent): makes the changes from the plan and verifies them. Also applies the review fixes.
3. **Reviewer** (one agent): checks the code and networking, and tests the UI, scene and runtime in the Unity editor. Does not edit project files.

The main session coordinates them, takes open gameplay decisions to the owner, and reports the results. Only one agent drives the Unity editor at a time.

## Working with the owner

- Changes go on a feature branch and get merged into `main` by the owner.
- When suggesting a fix, name the **script and line** (`PlayerShooting.cs:158`). For prefab or scene changes, name the asset, the component and the field.
- Keep fixes small and targeted. Don't rewrite or restructure working code unless asked.
- Objects that shouldn't be visible at the start are hidden in `Awake`/`Start`, not left disabled in the scene.
- Gameplay and balance decisions (damage, cooldowns, what an ability does) belong to the owner. Point out the tradeoff and let them choose.
