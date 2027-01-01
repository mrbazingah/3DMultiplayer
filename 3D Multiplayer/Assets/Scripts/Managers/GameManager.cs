using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Start")]
    [SerializeField] Transform mapSpawnTransform;
    [SerializeField] Transform lobbySpawnTransform;
    [SerializeField] int maxPlayerCount;
    [SerializeField] int hunterValue;
    [SerializeField] List<PlayerData> props = new List<PlayerData>();
    [SerializeField] List<PlayerData> hunters = new List<PlayerData>();
    [Header("UI")]
    [SerializeField] TextMeshProUGUI timerText;
    [SerializeField] GameObject winScreen;
    [SerializeField] Button restartButton;
    [SerializeField] TextMeshProUGUI winScreenTitleText;
    [SerializeField] TextMeshProUGUI restartCountText;
    [Space]
    [SerializeField] List<PlayerMovement> playerList = new List<PlayerMovement>();
    [SerializeField] Color[] playerColors;

    float currentHideTimeFloat;
    float currentSearchTimeFloat;
    int currentHideTimeInt;
    int currentSearchTimeInt;
    bool startHideTime;
    bool startSearchTime;
    bool gameStarted;
    bool roundOver;
    bool huntersWon;

    readonly HashSet<PlayerMovement> restartVotes = new HashSet<PlayerMovement>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        timerText.gameObject.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        ResetRoundUi();
    }

    void Update()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("[GameManager] No Network Manager found");
            SceneManager.LoadScene("Main Menu Scene");
        }

        if (gameStarted)
        {
            // Do stuff
        }

        HideDuration();
        SearchDuration();
    }

    public enum Team
    {
        None,
        Hunters,
        Props,
    }

    public void RegisterPlayer(PlayerMovement player)
    {
        if (player == null || playerList.Contains(player)) { return; }

        playerList.Add(player);

        //player.TeleportTo(lobbySpawnTransform.position);
    }

    public void UnregisterPlayer(PlayerMovement player)
    {
        playerList.Remove(player);
        restartVotes.Remove(player);

        PlayerData pd = player.GetComponent<PlayerData>();
        props.Remove(pd);
        hunters.Remove(pd);

        if (NetworkManager.Singleton == null || NetworkManager.Singleton.ShutdownInProgress) { return; }

        CheckForWinner();
        CheckRestartVotes();
    }

    public void StartGame()
    {
        if (!IsServer /*|| playerList.Count < 2*/) { return; }
        if (gameStarted) { return; }

        gameStarted = true;

        AssignTeam();
    }

    void AssignTeam()
    {
        roundOver = false;

        props.Clear();
        hunters.Clear();

        for (int i = playerList.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            (playerList[i], playerList[randomIndex]) = (playerList[randomIndex], playerList[i]);
        }

        // Divide hunter count
        int hunterCount = Mathf.Max(1, playerList.Count / hunterValue);
        bool playersChooseTeam = GameSettings.Instance.GetPlayersChooseTeam();
        List<PlayerData> undecided = new List<PlayerData>();

        foreach (PlayerMovement player in playerList)
        {
            PlayerData pd = player.GetComponent<PlayerData>();

            Team team = pd.GetPlayerTeam().Value;
            if (team == Team.None && playersChooseTeam)
            {
                team = pd.GetTeamChoice().Value;
            }

            if (team == Team.Hunters)
            {
                hunters.Add(pd);
            }
            else if (team == Team.Props)
            {
                props.Add(pd);
            }
            else
            {
                undecided.Add(pd);
            }
        }

        foreach (PlayerData pd in undecided)
        {
            List<PlayerData> team = hunters.Count < hunterCount ? hunters : props;
            team.Add(pd);
        }

        hunters.ForEach(pd => pd.SetPlayerTeam(Team.Hunters));
        props.ForEach(pd => pd.SetPlayerTeam(Team.Props));

        currentHideTimeFloat = GameSettings.Instance.GetValue(GameSettings.HideTimeId);
        currentHideTimeInt = -1;
        startHideTime = true;

        TeleportPlayers(props.ConvertAll(pd => pd.GetComponent<PlayerMovement>()), mapSpawnTransform.position);
    }

    void HideDuration()
    {
        if (!startHideTime) { return; }

        if (currentHideTimeFloat > 0)
        {
            currentHideTimeFloat -= Time.deltaTime;

            int time = Mathf.RoundToInt(currentHideTimeFloat);

            if (time != currentHideTimeInt)
            {
                currentHideTimeInt = time;
                UpdateTimerTextRpc("Hunters coming in: ", GameSettings.GetTimeText(time));
            }
        }
        else
        {
            TeleportPlayers(hunters.ConvertAll(pd => pd.GetComponent<PlayerMovement>()), mapSpawnTransform.position);
            startHideTime = false;

            currentSearchTimeFloat = GameSettings.Instance.GetValue(GameSettings.SearchTimeId);
            currentSearchTimeInt = -1;
            startSearchTime = true;
        }
    }

    void SearchDuration()
    {
        if (!startSearchTime) { return; }

        if (currentSearchTimeFloat > 0)
        {
            currentSearchTimeFloat -= Time.deltaTime;

            int time = Mathf.RoundToInt(currentSearchTimeFloat);

            if (time != currentSearchTimeInt)
            {
                currentSearchTimeInt = time;
                UpdateTimerTextRpc("Time left: ", GameSettings.GetTimeText(time));
            }
        }
        else
        {
            EndRound(false);
        }
    }

    [Rpc(SendTo.Everyone)]
    void UpdateTimerTextRpc(string text, string time)
    {
        timerText.gameObject.SetActive(true);
        timerText.text = text + time;
    }

    public void CheckForWinner()
    {
        if (!IsServer || !gameStarted || roundOver) { return; }

        bool anyPropAlive = props.Exists(prop => prop != null && !prop.IsSpectating());
        if (!anyPropAlive)
        {
            EndRound(true);
            return;
        }

        bool anyHunterAlive = hunters.Exists(hunter => hunter != null && !hunter.IsSpectating());
        if (!anyHunterAlive)
        {
            EndRound(false);
        }
    }

    void EndRound(bool huntersWin)
    {
        if (roundOver) { return; }

        roundOver = true;
        huntersWon = huntersWin;
        startHideTime = false;
        startSearchTime = false;

        ShowWinScreenRpc(huntersWin);
    }

    // A player who joins on the win screen missed ShowWinScreenRpc
    [Rpc(SendTo.Server)]
    public void RequestWinScreenServerRpc(RpcParams rpcParams = default)
    {
        if (!roundOver) { return; }

        ShowWinScreenRpc(huntersWon, RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
        CheckRestartVotes();
    }

    [Rpc(SendTo.Everyone, AllowTargetOverride = true)]
    void ShowWinScreenRpc(bool huntersWin, RpcParams rpcParams = default)
    {
        NetworkObject localPlayer = NetworkManager.SpawnManager.GetLocalPlayerObject();
        if (localPlayer != null)
        {
            PlayerUIManager uiManager = localPlayer.GetComponent<PlayerUIManager>();
            // Before blocking input, because closing a panel unlocks it
            uiManager.ClosePanels();
            localPlayer.GetComponent<PlayerMovement>().SetCanMove(false);
            uiManager.SetCanPause(false);
            uiManager.SetCrossairVisibleRpc(false);
        }

        winScreen.SetActive(true);
        winScreenTitleText.text = huntersWin ? "Hunters Win!" : "Props Win!";
    }
    
    public void OnRestartGame()
    {
        restartButton.interactable = false;
        RestartGameServerRpc();
    }

    [Rpc(SendTo.Server)]
    void RestartGameServerRpc(RpcParams rpcParams = default)
    {
        ulong senderId = rpcParams.Receive.SenderClientId;
        PlayerMovement voter = playerList.Find(player => player != null && player.OwnerClientId == senderId);
        if (!roundOver || voter == null) { return; }

        restartVotes.Add(voter);
        CheckRestartVotes();
    }

    void CheckRestartVotes()
    {
        if (!roundOver) { return; }

        UpdateRestartCountRpc(restartVotes.Count, playerList.Count);

        if (restartVotes.Count > 0 && restartVotes.Count >= playerList.Count)
        {
            RestartRound();
        }
    }

    void RestartRound()
    {
        restartVotes.Clear();
        roundOver = false;
        gameStarted = false;

        // Before any team is cleared, because ending an ability can depend on the teams
        foreach (PlayerMovement player in playerList)
        {
            if (player == null) { continue; }

            player.GetComponent<AbilityManager>().ResetAbilities();
        }

        TeleportPlayers(playerList, lobbySpawnTransform.position);
        ResetRoundUiRpc();

        foreach (PlayerMovement player in playerList)
        {
            if (player == null) { continue; }

            PlayerData pd = player.GetComponent<PlayerData>();
            pd.SetSpectating(false);
            pd.SetPlayerTeam(Team.None);
            player.GetComponent<DecoyAbility>().DespawnAllDecoys();
            player.GetComponent<PlayerModelManager>().ResetForNewRound();
            player.GetComponent<PlayerHealth>().ResetHealth();
            player.GetComponent<PlayerShooting>().ResetAmmo();
        }
    }

    [Rpc(SendTo.Everyone)]
    void UpdateRestartCountRpc(int count, int playerCount)
    {
        restartCountText.text = $"{count}/{playerCount}";
    }

    [Rpc(SendTo.Everyone)]
    void ResetRoundUiRpc()
    {
        ResetRoundUi();
    }

    void ResetRoundUi()
    {
        winScreen.SetActive(false);
        timerText.gameObject.SetActive(false);
        restartButton.interactable = true;
        restartCountText.text = "";

        NetworkObject localPlayer = NetworkManager.SpawnManager.GetLocalPlayerObject();
        if (localPlayer != null)
        {
            PlayerUIManager uiManager = localPlayer.GetComponent<PlayerUIManager>();
            uiManager.SetCanPause(true);
        }
    }

    void TeleportPlayers(List<PlayerMovement> players, Vector3 pos)
    {
        if (players.Count == 0)
        {
            Debug.LogWarning("[GameManager] No players to teleport");
            return;
        }

        foreach (PlayerMovement player in players)
        {
            if (player == null) { continue; }

            player.TeleportOwnerRpc(pos, Quaternion.identity);
            PlayerUIManager uiManager = player.GetComponent<PlayerUIManager>();
            uiManager.ClosePanelsRpc();
            uiManager.SetCanMoveRpc(true);
            uiManager.SetCrossairVisibleRpc(true);
        }
    }

    public void OnMainMenu()
    {
        ConnectionManager.Instance.LeaveGame("Main Menu Scene");
    }

    public void OnQuitGame()
    {
        ConnectionManager.Instance.LeaveGame();
    }

    public Color[] GetPlayerColors()
    {
        return playerColors;
    }

    public List<PlayerMovement> GetPlayerList()
    {
        return playerList;
    }

    public bool GetGameStarted()
    {
        return gameStarted;
    }
}