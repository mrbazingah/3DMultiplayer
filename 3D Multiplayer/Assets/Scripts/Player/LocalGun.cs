using System;
using UnityEngine;

public class LocalGun : MonoBehaviour
{
    [SerializeField] ParticleSystem muzzleFlash;
    [SerializeField] GameObject wallImpactEffect;
    [SerializeField] float destroyDelay;

    public void SpawnSmokeEffect(Vector3 hitPos, Quaternion hitRot)
    {
        GameObject spawnedImpactEffect = Instantiate(wallImpactEffect, hitPos, hitRot);
        Destroy(spawnedImpactEffect, destroyDelay);
    }

    public void PlayMuzzleFlash()
    {
        muzzleFlash.Play();
    }
}
