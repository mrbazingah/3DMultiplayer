using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : NetworkBehaviour
{
    [SerializeField] LayerMask interactLayer;
    [SerializeField] LayerMask blockingLayer;
    [SerializeField] Transform camPivot;
    [SerializeField] float detectionRange;
    [SerializeField] InputIndicator interactInd;

    PlayerModelManager myModelManager;
    PlayerData myData;
    PlayerMovement myMovement;

    void Awake()
    {
        myModelManager = GetComponent<PlayerModelManager>();
        myData = GetComponent<PlayerData>();
        myMovement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (!IsOwner) { return; }

        if (myData.IsSpectating())
        {
            interactInd.SetIndicator(false, "");
            return;
        }

        GameObject detectedObject = GetDetectedObject();
        if (detectedObject == null) 
        {
            interactInd.SetIndicator(false, "");
            return; 
        }

        if (detectedObject.layer == LayerMask.NameToLayer("Door") && detectedObject.TryGetComponent(out Door door))
        {
            bool isOpen = door.GetIsOpen();
            string action = isOpen ? "Close" : "Open";
            interactInd.SetIndicator(true, action);
        }
        else if (detectedObject.layer == LayerMask.NameToLayer("Prop") && myData.GetPlayerTeam().Value == GameManager.Team.Props)
        {
            interactInd.SetIndicator(true, "Swap");
        }
        else if (detectedObject.layer == LayerMask.NameToLayer("LobbyUI"))
        {
            interactInd.SetIndicator(true, "Interact");
        }
        else
        {
            interactInd.SetIndicator(false, "");
        }
    }

    public void OnInteract(InputValue value)
    {
        if (!IsOwner || TeamSelectManager.Instance.GetIsOpen()) { return; }

        GameObject detectedObject = GetDetectedObject();
        if (detectedObject != null && detectedObject.TryGetComponent(out Door door))
        {
            door.OpenCloseDoorServerRpc(transform.position);
        }
        else if (detectedObject != null && detectedObject.TryGetComponent(out Prop prop))
        {
            myModelManager.SwapModel(prop);
        }
        else if (detectedObject != null && detectedObject.TryGetComponent(out LobbyUIManager lobbyUi))
        {
            // The interact key can also be a hex digit
            if (lobbyUi.GetIsTyping()) { return; }

            // Closing the panel would unlock input behind the pause menu or win screen
            if (myMovement.IsInputBlocked() && !lobbyUi.GetIsOpen()) { return; }

            lobbyUi.OpenCloseCanvas(gameObject);
        }
    }

    GameObject GetDetectedObject()
    {
        LayerMask rayMask = interactLayer | blockingLayer;

        if (Physics.Raycast(camPivot.position, camPivot.forward, out RaycastHit hit, detectionRange, rayMask))
        {
            bool isInteractable = (interactLayer.value & (1 << hit.collider.gameObject.layer)) != 0;
            return isInteractable ? hit.collider.gameObject : null;
        }

        return null;
    }
}
