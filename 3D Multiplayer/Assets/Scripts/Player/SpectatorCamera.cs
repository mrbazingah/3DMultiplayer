using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpectatorCamera : NetworkBehaviour
{
    [SerializeField] TextMeshProUGUI spectatingText;

    bool isSpectating;

    PlayerData currentTarget;
    PlayerData myData;
    PlayerMovement myMovement;

    void Awake()
    {
        myData = GetComponent<PlayerData>();
        myMovement = GetComponent<PlayerMovement>();

        spectatingText.gameObject.SetActive(false);
    }

    public void SetSpectating(bool spectating)
    {
        if (!IsOwner) { return; }

        isSpectating = spectating;
        spectatingText.gameObject.SetActive(spectating);

        currentTarget = null;
        if (spectating)
        {
            SwitchTarget(1);
        }
    }

    void Update()
    {
        if (!IsOwner || !isSpectating) { return; }

        if (!IsValidTarget(currentTarget))
        {
            SwitchTarget(1);
        }
    }

    bool IsValidTarget(PlayerData target)
    {
        if (target == null || target == myData || target.IsSpectating()) { return false; }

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
        spectatingText.text = $"Spectating: Player {currentTarget.OwnerClientId} ({currentTarget.GetPlayerTeam().Value})";
    }

    public PlayerData GetCurrentTarget()
    {
        return currentTarget;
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