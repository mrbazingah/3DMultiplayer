using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerData : NetworkBehaviour
{
    [SerializeField] TextMeshProUGUI usernameText;
    [SerializeField] NetworkVariable<GameManager.Team> playerTeam;
    [SerializeField] NetworkVariable<Color> playerColor;
    [SerializeField] AbilityHotbarItem[] hotbarItems;
    
    NetworkVariable<bool> isSpectating = new NetworkVariable<bool>();
    NetworkVariable<FixedString64Bytes> username = new NetworkVariable<FixedString64Bytes>();
    // Picked on the team selection screen, becomes the real team when the round starts
    NetworkVariable<GameManager.Team> teamChoice = new NetworkVariable<GameManager.Team>();

    const int maxUsernameLength = 10;

    PlayerMovement myMovement;
    PlayerModelManager myModelManager;
    SpectatorCamera mySpectatorCamera;

    void Awake()
    {
        myMovement = GetComponent<PlayerMovement>();
        myModelManager = GetComponent<PlayerModelManager>();
        mySpectatorCamera = GetComponent<SpectatorCamera>();
    }

    public override void OnNetworkSpawn()
    {
        playerTeam.OnValueChanged += OnTeamChanged;
        OnTeamChanged(playerTeam.Value, playerTeam.Value);

        playerColor.OnValueChanged += OnColorChanged;

        isSpectating.OnValueChanged += OnSpectatingChanged;
        if (isSpectating.Value)
        {
            OnSpectatingChanged(false, true);
        }

        if (IsServer && GameManager.Instance.GetGameStarted())
        {
            isSpectating.Value = true;
        }

        if (IsServer)
        {
            playerColor.Value = GameManager.Instance.GetPlayerColors()[0];
        }

        username.OnValueChanged += OnUsernameChanged;
        OnUsernameChanged(username.Value, username.Value);

        if (IsOwner)
        {
            SetUsernameServerRpc(UsernameManager.GetUsername());
        }
    }

    [Rpc(SendTo.Server)]
    void SetUsernameServerRpc(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName)) { newName = "Player"; }
        if (newName.Length > maxUsernameLength) { newName = newName.Substring(0, maxUsernameLength); }

        username.Value = newName;
    }

    void OnUsernameChanged(FixedString64Bytes previous, FixedString64Bytes current)
    {
        usernameText.text = current.ToString();
    }

    void Update()
    {
        usernameText.enabled = ShouldShowUsername();
    }

    bool ShouldShowUsername()
    {
        if (!IsSpawned || IsOwner || isSpectating.Value) { return false; }

        NetworkObject localPlayer = NetworkManager.SpawnManager.GetLocalPlayerObject();
        if (localPlayer == null) { return false; }

        return localPlayer.GetComponent<PlayerData>().GetPlayerTeam().Value == playerTeam.Value;
    }

    public void SetPlayerTeam(GameManager.Team newTeam)
    {
        if (!IsServer) { return; }
        playerTeam.Value = newTeam;
    }

    public void RequestPlayerColor(Color32 newColor)
    {
        if (!IsSpawned || !IsOwner) { return; }
        SetPlayerColorServerRpc(newColor);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    void SetPlayerColorServerRpc(Color32 newColor)
    {
        newColor.a = 255;
        playerColor.Value = newColor;
    }

    public void RequestTeamChoice(GameManager.Team newChoice)
    {
        if (!IsSpawned || !IsOwner) { return; }
        SetTeamChoiceServerRpc(newChoice);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    void SetTeamChoiceServerRpc(GameManager.Team newChoice)
    {
        if (!TeamSelectManager.Instance.GetIsOpen()) { return; }
        if (newChoice != GameManager.Team.None && newChoice != GameManager.Team.Hunters && newChoice != GameManager.Team.Props) { return; }

        teamChoice.Value = newChoice;
    }

    public void ResetTeamChoice()
    {
        if (!IsServer) { return; }
        teamChoice.Value = GameManager.Team.None;
    }

    void OnTeamChanged(GameManager.Team previous, GameManager.Team current)
    {
        if (!IsOwner) { return; }

        myMovement.UpdateCamLogic(current);

        foreach (AbilityHotbarItem item in hotbarItems)
        {
            item.UpdateTeamIcons(current);
        }
    }

    void OnColorChanged(Color previous, Color current)
    {
        myModelManager.UpdateSilhouetteColor();
    }

    public void SetSpectating(bool spectating)
    {
        if (!IsServer) { return; }
        isSpectating.Value = spectating;
    }

    void OnSpectatingChanged(bool previous, bool current)
    {
        myModelManager.SetSpectating(current);
        myMovement.SetSpectating(current);
        mySpectatorCamera.SetSpectating(current);
    }

    public bool IsSpectating()
    {
        return isSpectating.Value;
    }

    public NetworkVariable<GameManager.Team> GetPlayerTeam()
    {
        return playerTeam;
    }

    public NetworkVariable<Color> GetPlayerColor()
    {
        return playerColor;
    }

    public NetworkVariable<GameManager.Team> GetTeamChoice()
    {
        return teamChoice;
    }

    public NetworkVariable<FixedString64Bytes> GetUsername()
    {
        return username;
    }

    public override void OnNetworkDespawn()
    {
        playerTeam.OnValueChanged -= OnTeamChanged;
        playerColor.OnValueChanged -= OnColorChanged;
        isSpectating.OnValueChanged -= OnSpectatingChanged;
        username.OnValueChanged -= OnUsernameChanged;
    }
}
