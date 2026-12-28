using System.Collections;
using UnityEngine;

public class LocalGun : MonoBehaviour
{
    [SerializeField] ParticleSystem muzzleFlash;
    [SerializeField] TrailRenderer bulletTrail;
    [SerializeField] float bulletTrailSpeed = 300f;
    [SerializeField] Transform bulletSpawnPoint;
    [SerializeField] GameObject wallImpactEffect;
    [SerializeField] float destroyDelay;

    public IEnumerator SpawnBulletTrail(bool didHit, Vector3 endPos, Quaternion hitRot)
    {
        TrailRenderer trail = Instantiate(bulletTrail, bulletSpawnPoint.position, Quaternion.identity);

        while (trail.transform.position != endPos)
        {
            yield return null;

            trail.transform.position = Vector3.MoveTowards(trail.transform.position, endPos, bulletTrailSpeed * Time.deltaTime);
        }

        trail.transform.position = endPos;
        Destroy(trail.gameObject, trail.time);

        if (didHit)
        {
            GameObject spawnedImpactEffect = Instantiate(wallImpactEffect, endPos, hitRot);
            Destroy(spawnedImpactEffect, destroyDelay);
        }
    }

    public void PlayMuzzleFlash()
    {
        muzzleFlash.Play();
    }
}
