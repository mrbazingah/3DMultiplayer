using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpectatorCamera : NetworkBehaviour
{
    [SerializeField] GameObject spectatorRig;
    [SerializeField] TextMeshProUGUI spectatingText;
    [SerializeField] Vector3 targetOffset = new Vector3(0, 1.5f, 0);
    [SerializeField] float lookSpeed = 0.1f;
    [SerializeField] float minPitch = -30f;
    [SerializeField] float maxPitch = 70f;

    bool isSpectating;
    float yaw;
    float pitch;
    Vector2 lookInput;

    PlayerData currentTarget;
    PlayerData myData;
    PlayerMovement myMovement;

    void Awake()
    {
        myData = GetComponent<PlayerData>();
        myMovement = GetComponent<PlayerMovement>();
    }
    public void SetSpectating(bool spectating)
    {
        if (!IsOwner) { return; }

        isSpectating = spectating;
        spectatorRig.SetActive(spectating);
        spectatingText.gameObject.SetActive(spectating);

        currentTarget = null;
        if (spectating)
        {
            SwitchTarget(1);
        }
    }

    void LateUpdate()
    {
        if (!IsOwner || !isSpectating) { return; }

        // The target died or left, move on to the next one
        if (!IsValidTarget(currentTarget))
        {
            SwitchTarget(1);
            if (currentTarget == null) { return; }
        }

        yaw += lookInput.x * lookSpeed;
        pitch = Mathf.Clamp(pitch - lookInput.y * lookSpeed, minPitch, maxPitch);
        lookInput = Vector2.zero;

        Vector3 targetPos = currentTarget.transform.position + targetOffset;
        spectatorRig.transform.SetPositionAndRotation(targetPos, Quaternion.Euler(pitch, yaw, 0));
    }

    bool IsValidTarget(PlayerData target)
    {
        if (target == null || target == myData || target.IsSpectating()) { return false; }

        // Late joiners have no team, so they can watch anyone
        GameManager.Team myTeam = myData.GetPlayerTeam().Value;
        return myTeam == GameManager.Team.None || target.GetPlayerTeam().Value == myTeam;
    }

    void SwitchTarget(int direction)
    {
        List<PlayerData> targets = new List<PlayerData>();
        foreach (PlayerMovement player in GameManager.Instance.GetPlayerList())
        {
            if (player == null) { continue; }

            PlayerData data = player.GetComponent<PlayerData>();
            if (IsValidTarget(data))
            {
                targets.Add(data);
            }
        }

        if (targets.Count == 0)
        {
            currentTarget = null;
            spectatingText.text = "No one to spectate";
            return;
        }

        int index = targets.IndexOf(currentTarget);
        index = index < 0 ? 0 : (index + direction + targets.Count) % targets.Count;

        currentTarget = targets[index];
        UpdateSpectatingText();
    }

    void UpdateSpectatingText()
    {
        // Swap in the player's name once players have names
        spectatingText.text = $"Spectating: Player {currentTarget.OwnerClientId} ({currentTarget.GetPlayerTeam().Value})";
    }

    public void OnSpectateLook(InputValue value)
    {
        if (myMovement.IsInputBlocked()) { return; }
        lookInput = value.Get<Vector2>();
    }

    public void OnNextTarget(InputValue value)
    {
        if (!value.isPressed || myMovement.IsInputBlocked()) { return; }
        SwitchTarget(1);
    }

    public void OnPreviousTarget(InputValue value)
    {
        if (!value.isPressed || myMovement.IsInputBlocked()) { return; }
        SwitchTarget(-1);
    }
}