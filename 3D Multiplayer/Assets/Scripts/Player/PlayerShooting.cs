using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : NetworkBehaviour
{
    [Header("Shooting Settings")]
    [SerializeField] float shootRange;
    [SerializeField] float shootDelay;
    [SerializeField] LayerMask targetLayer;
    [Header("Reload")]
    [SerializeField] int maxAmmo;
    [SerializeField] float reloadDelay;
    [Header("Damage")]
    [SerializeField] int bulletDamage;
    [SerializeField] int propSelfDamage;
    [SerializeField] int decoySelfDamage;
    [Space]
    [SerializeField] TagReference decoyTag;

    NetworkVariable<int> ammo = new NetworkVariable<int>();
    NetworkVariable<bool> isReloading = new NetworkVariable<bool>();

    bool isShooting;
    bool canShoot;

    PlayerMovement myMovement;
    PlayerUIManager myUiManager;
    PlayerModelManager myModelManager;
    Animator myAnimator;
    PlayerData myData;
    PlayerHealth myHealth;
    LocalGun localGun;

    void Awake()
    {
        myMovement = GetComponent<PlayerMovement>();
        myUiManager = GetComponent<PlayerUIManager>();
        myModelManager = GetComponent<PlayerModelManager>();
        myAnimator = GetComponentInChildren<Animator>();
        myData = GetComponent<PlayerData>();
        myHealth = GetComponent<PlayerHealth>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            ammo.Value = maxAmmo;
        }

        ammo.OnValueChanged += OnAmmoChanged;
        isReloading.OnValueChanged += OnReloadingChanged;
        OnAmmoChanged(0, ammo.Value);

        localGun = myModelManager.GetLocalGunModel().GetComponent<LocalGun>();
    }

    void Start()
    {
        NetworkVariable<GameManager.Team> team = myData.GetPlayerTeam();
        team.OnValueChanged += OnTeamChanged;
        SetCanShoot(team.Value == GameManager.Team.Hunters);
    }

    void OnTeamChanged(GameManager.Team previousTeam, GameManager.Team newTeam)
    {
        SetCanShoot(newTeam == GameManager.Team.Hunters);
    }

    void SetCanShoot(bool newCanShoot)
    {
        canShoot = newCanShoot;

        myModelManager.SetGunModelsActive(IsOwner && canShoot, !IsOwner && canShoot);
        myUiManager.SetAmmoTextActive(IsOwner && canShoot);
        myAnimator.SetBool("gunEquipped", canShoot);
    }

    public void OnShoot(InputValue value)
    {
        if (!IsOwner || !canShoot || myMovement.IsInputBlocked()) { return; }
        if (isShooting || isReloading.Value) { return; }

        if (ammo.Value <= 0)
        {
            ReloadServerRpc();
            return;
        }

        StartCoroutine(ShootingDelay());
    }

    IEnumerator ShootingDelay()
    {
        Camera cam = myMovement.GetCurrentCam();
        if (cam == null)
        {
            Debug.LogWarning("No camera to shoot from", this);
            yield break;
        }

        isShooting = true;
        ShootServerRpc(cam.transform.position, cam.transform.forward);

        yield return new WaitForSeconds(shootDelay);

        isShooting = false;
    }

    [Rpc(SendTo.Server)]
    void ShootServerRpc(Vector3 origin, Vector3 direction)
    {
        if (myData.GetPlayerTeam().Value != GameManager.Team.Hunters) { return; }
        if (ammo.Value <= 0 || isReloading.Value) { return; }

        ammo.Value--;

        RaycastHit hit;
        if (Physics.Raycast(origin, direction, out hit, shootRange, targetLayer))
        {
            Debug.Log("[PlayerShooting] Hit target");

            PlayerHealth targetHealth = hit.transform.GetComponentInParent<PlayerHealth>();
            PlayerData targetData = hit.transform.GetComponentInParent<PlayerData>();

            if (targetHealth != null && targetData != null)
            {
                if (targetData.GetPlayerTeam().Value != myData.GetPlayerTeam().Value)
                {
                    targetHealth.TakeDamage(bulletDamage);
                }
            }
            else if (hit.transform.TryGetComponent(out Prop _))
            {
                bool isDecoy = decoyTag.Matches(hit.transform);
                int dmg = isDecoy ? decoySelfDamage : propSelfDamage;
                myHealth.TakeDamage(dmg);

                if (isDecoy)
                {
                    hit.transform.GetComponent<NetworkObject>().Despawn();

                    Debug.Log("[PlayerShooting] Hit Decoy");
                }
                else
                {
                    Debug.Log("[PlayerShooting] Hit Prop");
                }
            }
        }
        else
        {
            Debug.Log("[PlayerShooting] Missed target");
        }

        bool didHit = hit.collider != null;
        Vector3 endPos = didHit ? hit.point : origin + direction * shootRange;
        Quaternion hitRot = didHit ? Quaternion.LookRotation(hit.normal) : Quaternion.identity;
        PlayShootEffectsRpc(didHit, endPos, hitRot);
    }

    [Rpc(SendTo.Everyone)]
    void PlayShootEffectsRpc(bool didHit, Vector3 endPos, Quaternion hitRot)
    {
        StartCoroutine(localGun.SpawnBulletTrail(didHit, endPos, hitRot));

        localGun.PlayMuzzleFlash();
        PlayShootSfx();
    }

    void PlayShootSfx()
    {
        AudioManager.Instance.PlaySfx(AudioManager.Instance.shootSfx, transform);
    }

    void OnAmmoChanged(int oldValue, int newValue)
    {
        myUiManager.UpdateAmmoText(newValue.ToString(), maxAmmo.ToString());
    }

    void OnReloadingChanged(bool previous, bool current)
    {
        string ammoDisplay = current ? "..." : ammo.Value.ToString();
        myUiManager.UpdateAmmoText(ammoDisplay, maxAmmo.ToString());
    }

    public void OnReload(InputValue value)
    {
        if (!IsOwner || !canShoot || myMovement.IsInputBlocked()) { return; }
        if (isReloading.Value || isShooting || ammo.Value == maxAmmo) { return; }

        ReloadServerRpc();

        Debug.Log("[PlayerShooting] Reloaded");
    }

    [Rpc(SendTo.Server)]
    void ReloadServerRpc()
    {
        if (myData.GetPlayerTeam().Value != GameManager.Team.Hunters) { return; }

        if (isReloading.Value || ammo.Value == maxAmmo) { return; }

        StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        isReloading.Value = true;

        PlayReloadSfxRpc();

        yield return new WaitForSeconds(reloadDelay);

        ammo.Value = maxAmmo;

        isReloading.Value = false;
    }

    [Rpc(SendTo.Everyone)]
    void PlayReloadSfxRpc()
    {
        AudioManager.Instance.PlaySfx(AudioManager.Instance.reloadSfx, transform);
    }

    public void ResetAmmo()
    {
        ammo.Value = maxAmmo;
        isReloading.Value = false;
    }

    public override void OnNetworkDespawn()
    {
        ammo.OnValueChanged -= OnAmmoChanged;
        isReloading.OnValueChanged -= OnReloadingChanged;
        myData.GetPlayerTeam().OnValueChanged -= OnTeamChanged;
    }

    public int GetDecoySelfDamage()
    {
        return decoySelfDamage;
    }
}