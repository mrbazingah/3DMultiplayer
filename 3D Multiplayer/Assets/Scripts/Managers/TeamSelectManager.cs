using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class TeamSelectManager : NetworkBehaviour
{
    public static TeamSelectManager Instance { get; private set; }

    [SerializeField] GameObject uiCanvas;
    [SerializeField] GameObject backButtonObject;
    [SerializeField] Button startButton;
    [SerializeField] TextMeshProUGUI statusText;
    [SerializeField] TeamPlayerChip chipPrefab;
    [Header("Columns")]
    [SerializeField] Image huntersColumn;
    [SerializeField] Image noTeamColumn;
    [SerializeField] Image hidersColumn;
    [SerializeField] TextMeshProUGUI huntersText;
    [SerializeField] TextMeshProUGUI noTeamText;
    [SerializeField] TextMeshProUGUI hidersText;
    [SerializeField] Transform huntersList;
    [SerializeField] Transform noTeamList;
    [SerializeField] Transform hidersList;
    [SerializeField] Color columnColor;
    [SerializeField] Color selectedColumnColor;

    NetworkVariable<bool> isSelecting = new NetworkVariable<bool>();

    bool isShown;
    PlayerData localPlayer;
    PlayerMovement localMovement;
    PlayerUIManager localUi;

    readonly Dictionary<PlayerData, TeamPlayerChip> chips = new Dictionary<PlayerData, TeamPlayerChip>();

    void Awake()
    {
        Instance = this;
        uiCanvas.SetActive(false);
    }

    public bool GetIsOpen()
    {
        return IsSpawned && isSelecting.Value;
    }

    public void OpenSelection()
    {
        if (!IsServer || GetIsOpen() || GameManager.Instance.GetGameStarted()) { return; }

        foreach (PlayerData player in GetPlayers())
        {
            player.ResetTeamChoice();
        }

        isSelecting.Value = true;
    }

    public void OnCancelClicked()
    {
        if (!IsServer) { return; }

        isSelecting.Value = false;
    }

    public void OnStartClicked()
    {
        if (!IsServer || !GetIsOpen() || GetBlockReason() != "") { return; }

        isSelecting.Value = false;
        GameManager.Instance.StartGame();
    }

    public void OnHuntersClicked() { ChooseTeam(GameManager.Team.Hunters); }
    public void OnHidersClicked() { ChooseTeam(GameManager.Team.Props); }
    public void OnNoTeamClicked() { ChooseTeam(GameManager.Team.None); }

    void ChooseTeam(GameManager.Team team)
    {
        if (localPlayer == null) { return; }

        // Clicking the team you are in leaves it
        bool isCurrentTeam = localPlayer.GetTeamChoice().Value == team;
        localPlayer.RequestTeamChoice(isCurrentTeam ? GameManager.Team.None : team);
    }

    // Empty when the round can start
    string GetBlockReason()
    {
        int undecided = CountPlayers(GameManager.Team.None);
        int hunters = CountPlayers(GameManager.Team.Hunters);
        int hiders = CountPlayers(GameManager.Team.Props);

        if (undecided + hunters + hiders < 2) { return "At least 2 players are needed"; }
        if (undecided > 0) { return $"Waiting for {undecided} {(undecided == 1 ? "player" : "players")} to choose"; }
        if (hunters == 0) { return "Hunters need at least one player"; }
        if (hiders == 0) { return "Hiders need at least one player"; }

        return "";
    }

    int CountPlayers(GameManager.Team team)
    {
        return GetPlayers().FindAll(player => player.GetTeamChoice().Value == team).Count;
    }

    List<PlayerData> GetPlayers()
    {
        List<PlayerData> players = new List<PlayerData>();
        foreach (PlayerMovement player in GameManager.Instance.GetPlayerList())
        {
            // Clients keep empty entries for players who left
            if (player == null) { continue; }

            players.Add(player.GetComponent<PlayerData>());
        }

        return players;
    }

    // Checked every frame because the local player can spawn after the selection opened
    void Update()
    {
        NetworkObject localObject = GetIsOpen() ? NetworkManager.SpawnManager.GetLocalPlayerObject() : null;
        bool shouldShow = localObject != null;

        if (shouldShow && !isShown)
        {
            Open(localObject);
        }
        else if (!shouldShow && isShown)
        {
            Close();
        }

        uiCanvas.SetActive(isShown && !localUi.GetPauseMenuActive());

        if (!isShown) { return; }

        // PlayerMovement.Start unlocks the input of a player who just joined
        if (!localMovement.IsInputBlocked())
        {
            BlockInput();
        }

        RefreshUi();
    }

    void Open(NetworkObject localObject)
    {
        isShown = true;

        localPlayer = localObject.GetComponent<PlayerData>();
        localMovement = localObject.GetComponent<PlayerMovement>();
        localUi = localObject.GetComponent<PlayerUIManager>();

        localUi.ClosePanels();
        BlockInput();
    }

    void BlockInput()
    {
        localMovement.SetCanMove(false);
        localUi.SetCrossairVisibleRpc(false);
    }

    void Close()
    {
        isShown = false;

        // The player is already gone when leaving the room
        if (localUi == null || !localUi.IsSpawned) { return; }

        localUi.SetCanMoveRpc(true);
        localUi.SetCrossairVisibleRpc(true);
    }

    void RefreshUi()
    {
        List<PlayerData> players = GetPlayers();
        RefreshChips(players);

        huntersText.text = $"Hunters ({CountPlayers(GameManager.Team.Hunters)})";
        noTeamText.text = $"No team ({CountPlayers(GameManager.Team.None)})";
        hidersText.text = $"Hiders ({CountPlayers(GameManager.Team.Props)})";

        GameManager.Team localTeam = localPlayer.GetTeamChoice().Value;
        huntersColumn.color = localTeam == GameManager.Team.Hunters ? selectedColumnColor : columnColor;
        noTeamColumn.color = localTeam == GameManager.Team.None ? selectedColumnColor : columnColor;
        hidersColumn.color = localTeam == GameManager.Team.Props ? selectedColumnColor : columnColor;

        string blockReason = GetBlockReason();
        string readyText = IsServer ? "Ready to start" : "Waiting for the host to start";
        statusText.text = blockReason != "" ? blockReason : readyText;

        backButtonObject.SetActive(IsServer);
        startButton.gameObject.SetActive(IsServer);
        startButton.interactable = blockReason == "";
    }

    void RefreshChips(List<PlayerData> players)
    {
        // Copy, because chips of players who left are removed
        foreach (PlayerData player in new List<PlayerData>(chips.Keys))
        {
            if (players.Contains(player)) { continue; }

            Destroy(chips[player].gameObject);
            chips.Remove(player);
        }

        foreach (PlayerData player in players)
        {
            Transform list = GetList(player.GetTeamChoice().Value);

            if (!chips.TryGetValue(player, out TeamPlayerChip chip))
            {
                chip = Instantiate(chipPrefab, list);
                chips.Add(player, chip);
            }
            else if (chip.transform.parent != list)
            {
                chip.transform.SetParent(list, false);
            }

            chip.Refresh(player);
        }
    }

    Transform GetList(GameManager.Team team)
    {
        if (team == GameManager.Team.Hunters) { return huntersList; }

        return team == GameManager.Team.Props ? hidersList : noTeamList;
    }
}
