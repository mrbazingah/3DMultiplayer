using TMPro;
using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class LobbyUIManager : NetworkBehaviour
{
    [SerializeField] GameObject uiCanvas;
    [SerializeField] TextMeshProUGUI roomCodeText;
    [SerializeField] GameObject startGameButtonObject;
    [SerializeField] GameObject copyButtonText;

    string roomCode;
    bool isOpen;

    RelayManager relayManager;
    PlayerMovement playerMovement;

    void Awake()
    {
        uiCanvas.SetActive(false);
        copyButtonText.SetActive(false);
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
        uiCanvas.SetActive(isOpen);

        playerMovement.SetCanMove(!isOpen);
    }

    public void OnColorButtonClicked(int colorIndex)
    {
        if (!IsOwner) { return; }

        Color selectedColor = GameManager.Instance.GetPlayerColors()[colorIndex];
        playerMovement.GetComponent<PlayerData>().SetPlayerColor(selectedColor);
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
}
