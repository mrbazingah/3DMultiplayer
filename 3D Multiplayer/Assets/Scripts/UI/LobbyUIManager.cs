using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class LobbyUIManager : NetworkBehaviour
{
    [SerializeField] GameObject uiCanvas;
    [SerializeField] TextMeshProUGUI roomCodeText;
    [SerializeField] GameObject startGameButtonObject;
    [SerializeField] GameObject copyButtonText;
    [SerializeField] ColorPicker colorPicker;
    [Header("Tabs")]
    [SerializeField] GameObject lobbyPage;
    [SerializeField] GameObject settingsPage;
    [SerializeField] Image lobbyTab;
    [SerializeField] Image settingsTab;
    [SerializeField] TextMeshProUGUI lobbyTabText;
    [SerializeField] TextMeshProUGUI settingsTabText;
    [SerializeField] Color activeTabColor;
    [SerializeField] Color inactiveTabColor;
    [SerializeField] Color activeTabTextColor;
    [SerializeField] Color inactiveTabTextColor;

    string roomCode;
    bool isOpen;

    RelayManager relayManager;
    PlayerMovement playerMovement;

    void Awake()
    {
        uiCanvas.SetActive(false);
        ShowTab(false);
        copyButtonText.SetActive(false);

        colorPicker.OnColorPicked += OnColorPicked;
    }

    void Start()
    {
        relayManager = FindFirstObjectByType<RelayManager>();

        if (relayManager != null)
        {
            roomCode = relayManager.JoinCode;
            roomCodeText.text = roomCode;
        }
    }

    void Update()
    {
        startGameButtonObject.SetActive(IsServer && IsOwner);
    }

    public void OpenCloseCanvas(GameObject newMovement = null)
    {
        if (newMovement.TryGetComponent(out PlayerMovement movement))
        {
            playerMovement = movement;
        }
        
        OpenCloseUiCanvas();
    }

    public void OpenCloseUiCanvas()
    {
        isOpen = !isOpen;

        if (isOpen)
        {
            // The color picker only works once its page has been active
            ShowTab(false);
        }

        uiCanvas.SetActive(isOpen);

        if (isOpen)
        {
            colorPicker.SetColor(playerMovement.GetComponent<PlayerData>().GetPlayerColor().Value);
        }

        playerMovement.SetCanMove(!isOpen);
    }

    public void OnLobbyTabClicked() { ShowTab(false); }
    public void OnSettingsTabClicked() { ShowTab(true); }

    void ShowTab(bool showSettings)
    {
        lobbyPage.SetActive(!showSettings);
        settingsPage.SetActive(showSettings);

        lobbyTab.color = showSettings ? inactiveTabColor : activeTabColor;
        settingsTab.color = showSettings ? activeTabColor : inactiveTabColor;
        lobbyTabText.color = showSettings ? inactiveTabTextColor : activeTabTextColor;
        settingsTabText.color = showSettings ? activeTabTextColor : inactiveTabTextColor;
    }

    void OnColorPicked(Color32 newColor)
    {
        if (playerMovement == null) { return; }

        playerMovement.GetComponent<PlayerData>().RequestPlayerColor(newColor);
    }

    public void OnCopyRoomCodeClicked()
    {
        if (string.IsNullOrEmpty(roomCode)) { return; }

        GUIUtility.systemCopyBuffer = roomCode;
        StartCoroutine(ShowCopiedText());
    }

    IEnumerator ShowCopiedText()
    {
        copyButtonText.SetActive(true);
        yield return new WaitForSeconds(1.5f);
        copyButtonText.SetActive(false);
    }

    public void OnStartGame()
    {
        if (!IsOwner || !IsServer) { return; }
        if (GameManager.Instance.GetGameStarted()) { return; }

        if (GameSettings.Instance.GetPlayersChooseTeam())
        {
            TeamSelectManager.Instance.OpenSelection();
            return;
        }

        Debug.Log("[LobbyUIManager] Game Started");

        CloseCanvasRpc();
        GameManager.Instance.StartGame();
    }

    [Rpc(SendTo.Everyone)]
    void CloseCanvasRpc()
    {
        if (!isOpen) { return; }
        OpenCloseUiCanvas();
    }

    public bool GetIsOpen()
    {
        return isOpen;
    }

    public bool GetIsTyping()
    {
        if (!isOpen || EventSystem.current == null) { return false; }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        return selected != null && selected.TryGetComponent(out TMP_InputField inputField) && inputField.isFocused;
    }

    public override void OnDestroy()
    {
        if (colorPicker != null)
        {
            colorPicker.OnColorPicked -= OnColorPicked;
        }

        base.OnDestroy();
    }
}
