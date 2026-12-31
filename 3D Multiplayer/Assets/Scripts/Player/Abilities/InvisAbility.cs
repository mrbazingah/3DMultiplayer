using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

public class InvisAbility : Ability
{
    [SerializeField] Material outlineMat;
    [SerializeField] Material depthMask;

    readonly Dictionary<Renderer, Material[]> savedMats = new Dictionary<Renderer, Material[]>();
    readonly List<Renderer> hiddenRenderers = new List<Renderer>();

    protected override void OnActivateServer()
    {
        HandleInvisRpc(true);
        PlayInvisSfxRpc();
    }

    [Rpc(SendTo.Everyone)]
    void PlayInvisSfxRpc()
    {
        AudioManager.Instance.PlaySfx(AudioManager.Instance.propInvisSfx, transform);
    }

    protected override void OnEndServer()
    {
        HandleInvisRpc(false);
    }

    [Rpc(SendTo.Everyone)]
    public void HandleInvisRpc(bool isActive)
    {
        ApplyInvis(isActive);
    }

    public void ApplyInvis(bool isActive)
    {
        abilityActive = isActive;

        if (!abilityActive)
        {
            RestoreRenderers();
            return;
        }

        bool seesOutline = IsOwner || myModelManager.IsOnLocalPlayersTeam();
        GameObject model = myModelManager.GetCurrentModel();
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (!seesOutline)
            {
                if (!r.enabled) { continue; }
                hiddenRenderers.Add(r);
                r.enabled = false;
                continue;
            }

            if (savedMats.ContainsKey(r)) { continue; }
            savedMats[r] = r.sharedMaterials;
            r.sharedMaterials = new Material[] { depthMask, outlineMat };
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // Restores everything that was changed, because the model or team can be different when the ability ends
    void RestoreRenderers()
    {
        foreach (Renderer r in hiddenRenderers)
        {
            if (r != null) { r.enabled = true; }
        }

        foreach (KeyValuePair<Renderer, Material[]> saved in savedMats)
        {
            if (saved.Key == null) { continue; }

            saved.Key.sharedMaterials = saved.Value;
            saved.Key.shadowCastingMode = ShadowCastingMode.On;
        }

        hiddenRenderers.Clear();
        savedMats.Clear();
    }
}
