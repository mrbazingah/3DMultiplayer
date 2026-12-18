using System.Collections;
using UnityEngine;

public class LocalGun : MonoBehaviour
{
    [SerializeField] ParticleSystem muzzleFlash;
    [SerializeField] TrailRenderer bulletTrail;
    [SerializeField] Transform bulletSpawnPoint;
    [SerializeField] GameObject wallImpactEffect;
    [SerializeField] float destroyDelay;

    public IEnumerator SpawnBulletTrail(bool didHit, Vector3 endPos, Quaternion hitRot)
    {
        TrailRenderer trail = Instantiate(bulletTrail, bulletSpawnPoint.position, Quaternion.identity);
        Vector3 startPos = trail.transform.position;
        float time = 0f;

        while (time < 1f)
        {
            trail.transform.position = Vector3.Lerp(startPos, endPos, time);
            time += Time.deltaTime / trail.time;

            yield return null;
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
