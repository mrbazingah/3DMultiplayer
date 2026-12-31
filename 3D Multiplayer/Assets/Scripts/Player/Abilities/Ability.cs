using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Ability : NetworkBehaviour
{
    [SerializeField] protected string abilityName;
    [SerializeField] protected float cooldown;
    [SerializeField] protected float duration;
    [SerializeField] protected GameManager.Team requiredTeam;

    protected bool abilityActive;

    Coroutine endRoutine;

    protected PlayerData myData;
    protected PlayerModelManager myModelManager;
    protected PlayerMovement myMovement;

    NetworkVariable<double> activeUntil = new NetworkVariable<double>();
    NetworkVariable<double> cooldownUntil = new NetworkVariable<double>();

    double ServerTime => NetworkManager.ServerTime.Time;

    protected virtual void Awake()
    {
        myData = GetComponent<PlayerData>();
        myModelManager = GetComponent<PlayerModelManager>();
        myMovement = GetComponent<PlayerMovement>();
    }

    public void TryActivate()
    {
        if (!IsOwner) { return; }

        if (IsDisabled() || IsActive() || IsOnCooldown()) { return; }

        ActivateServerRpc();
    }

    [Rpc(SendTo.Server)]
    void ActivateServerRpc()
    {
        if (IsDisabled() || IsActive() || IsOnCooldown()) { return; }
        if (myData.GetPlayerTeam().Value != requiredTeam) { return; }
        if (!CanActivate()) { return; }

        float currentDuration = GetDuration();
        float currentCooldown = GetCooldown();

        activeUntil.Value = ServerTime + currentDuration;
        cooldownUntil.Value = ServerTime + currentDuration + currentCooldown;

        OnActivateServer();
        ActivateOwnerRpc();

        if (currentDuration > 0)
        {
            endRoutine = StartCoroutine(EndAfterDuration(currentDuration));
        }
    }

    IEnumerator EndAfterDuration(float activeTime)
    {
        yield return new WaitForSeconds(activeTime);

        endRoutine = null;
        OnEndServer();
        EndOwnerRpc();
    }

    public void ResetForNewRound()
    {
        if (!IsServer) { return; }

        if (endRoutine != null)
        {
            StopCoroutine(endRoutine);
            endRoutine = null;

            OnEndServer();
            EndOwnerRpc();
        }

        activeUntil.Value = 0;
        cooldownUntil.Value = 0;
    }

    [Rpc(SendTo.Owner)]
    void ActivateOwnerRpc()
    {
        OnActivateOwner();
    }

    [Rpc(SendTo.Owner)]
    void EndOwnerRpc()
    {
        OnEndOwner();
    }

    protected virtual bool CanActivate() { return true; }
    protected virtual void OnActivateServer() { }
    protected virtual void OnEndServer() { }
    protected virtual void OnActivateOwner() { }
    protected virtual void OnEndOwner() { }

    public bool IsActive()
    {
        return ServerTime < activeUntil.Value;
    }

    public bool IsOnCooldown()
    {
        return ServerTime < cooldownUntil.Value;
    }

    public float GetCooldownRemaining()
    {
        return Mathf.Max(0f, (float)(cooldownUntil.Value - ServerTime));
    }

    public float GetCooldown()
    {
        if (GameSettings.Instance == null) { return cooldown; }

        return GameSettings.Instance.GetValue(GetCooldownSettingId());
    }

    public float GetDurationRemaining()
    {
        return Mathf.Max(0f, (float)(activeUntil.Value - ServerTime));
    }

    public float GetDuration()
    {
        if (!HasDuration()) { return 0f; }
        if (GameSettings.Instance == null) { return duration; }

        return GameSettings.Instance.GetValue(GetDurationSettingId());
    }

    // An ability that normally lasts a while is turned off by setting its duration to 0
    public bool IsDisabled()
    {
        return HasDuration() && GetDuration() <= 0f;
    }

    public bool HasDuration()
    {
        return duration > 0f;
    }

    public string GetAbilityName()
    {
        return abilityName;
    }

    // The values on the prefab, used as defaults by GameSettings
    public float GetDefaultDuration()
    {
        return duration;
    }

    public float GetDefaultCooldown()
    {
        return cooldown;
    }

    // Also used as save keys, so renaming an ability class loses its saved settings
    public string GetDurationSettingId()
    {
        return GetType().Name + ".Duration";
    }

    public string GetCooldownSettingId()
    {
        return GetType().Name + ".Cooldown";
    }

    public bool GetAbilityActive()
    {
        return abilityActive;
    }
}