using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class AbilityManager : NetworkBehaviour
{
    [SerializeField] GameObject[] abilitySlots;
    [SerializeField] Ability[] hunterAbilities;
    [SerializeField] Ability[] propAbilities;
    [SerializeField] int selectedAbilitySlot;
    [SerializeField] InputIndicator tauntInd;

    PlayerData myData;
    PlayerMovement myMovement;

    void Awake()
    {
        myData = GetComponent<PlayerData>();
        myMovement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (!IsOwner) { return; }

        bool canTaunt = myData.GetPlayerTeam().Value == GameManager.Team.Props && !myData.IsSpectating();
        tauntInd.SetIndicator(canTaunt, "Taunt");
    }

    public void OnAbility1(InputValue value) { UseAbility(value, 0); }
    public void OnAbility2(InputValue value) { UseAbility(value, 1); }
    public void OnAbility3(InputValue value) { UseAbility(value, 2); }

    void UseAbility(InputValue value, int index)
    {
        if (!IsOwner || !value.isPressed || myMovement.IsInputBlocked()) { return; }
        if (myData.GetPlayerTeam().Value == GameManager.Team.None) { return; }

        Ability[] abilities = myData.GetPlayerTeam().Value == GameManager.Team.Hunters ? hunterAbilities : propAbilities;
        if (index >= abilities.Length || abilities[index] == null) { return; }

        abilities[index].TryActivate();
    }

    public void OnTaunt(InputValue value)
    {
        if (!IsOwner || !value.isPressed || myData.GetPlayerTeam().Value != GameManager.Team.Props) { return; }

        PlayPropTauntSfxRpc();
    }

    [Rpc(SendTo.Everyone)]
    public void PlayPropTauntSfxRpc()
    {
        AudioManager.Instance.PlaySfx(AudioManager.Instance.propTauntSfx, transform);
    }

    public Ability[] GetTeamAbilities()
    {
        if (myData.GetPlayerTeam().Value == GameManager.Team.None) { return null; }

        return myData.GetPlayerTeam().Value == GameManager.Team.Hunters ? hunterAbilities : propAbilities;
    }

    public Ability[] GetHunterAbilities()
    {
        return hunterAbilities;
    }

    public Ability[] GetPropAbilities()
    {
        return propAbilities;
    }

    public void ResetAbilities()
    {
        if (!IsServer) { return; }

        foreach (Ability ability in hunterAbilities)
        {
            if (ability != null) { ability.ResetForNewRound(); }
        }

        foreach (Ability ability in propAbilities)
        {
            if (ability != null) { ability.ResetForNewRound(); }
        }
    }
}
