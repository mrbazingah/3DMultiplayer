using UnityEngine;

public class LocalGun : MonoBehaviour
{
    [SerializeField] ParticleSystem muzzleFlash;
    [SerializeField] GameObject wallImpactEffect;

    public void SpawnSmokeEffect(Vector3 hitPos, Quaternion hitRot)
    {
        GameObject spawnedImpactEffect = Instantiate(wallImpactEffect, hitPos, hitRot);
    }

    public void PlayMuzzleFlash()
    {
        muzzleFlash.Play();
    }
}
