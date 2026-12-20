using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class Grenade : NetworkBehaviour
{
    [SerializeField] float detonationTime;
    [SerializeField] float explosionRadius;
    [SerializeField] int explosionDamage;
    [SerializeField] LayerMask damageLayer;
    [SerializeField] LayerMask obstacleLayer;
    [SerializeField] GameObject explosionParticles;
    [SerializeField] float particleDestroyDelay;
    [SerializeField] TagReference decoyTag;

    GameManager.Team throwerTeam = GameManager.Team.Hunters;

    GameObject thrower;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            StartCoroutine(DetonationDelay());
        }
    }

    public void AssignThrower(GameObject newThrower)
    {
        thrower = newThrower;
    }

    IEnumerator DetonationDelay()
    {
        yield return new WaitForSeconds(detonationTime);

        Explode();
    }

    void Explode()
    {
        HashSet<PlayerHealth> damaged = new HashSet<PlayerHealth>();
        HashSet<NetworkObject> destroyedDecoys = new HashSet<NetworkObject>();

        Vector3 pos = transform.position;
        Vector3 origin = pos + Vector3.up * 0.2f;

        foreach (Collider col in Physics.OverlapSphere(pos, explosionRadius, damageLayer))
        {
            if (IsBehindWall(origin, col)) { continue; }

            Prop prop = col.GetComponentInParent<Prop>();
            if (prop != null && decoyTag.Matches(prop))
            {
                NetworkObject decoy = prop.GetComponent<NetworkObject>();
                if (decoy != null && decoy.IsSpawned && destroyedDecoys.Add(decoy))
                {
                    decoy.Despawn();

                    if (thrower != null)
                    {
                        int selfDamage = thrower.GetComponent<PlayerShooting>().GetDecoySelfDamage();
                        thrower.GetComponent<PlayerHealth>().TakeDamage(selfDamage);
                    }
                }

                continue;
            }

            PlayerHealth health = col.GetComponentInParent<PlayerHealth>();
            PlayerData data = col.GetComponentInParent<PlayerData>();

            if (health == null || data == null || !damaged.Add(health)) { continue; }

            GameManager.Team team = data.GetPlayerTeam().Value;
            if (team == GameManager.Team.None || team == throwerTeam) { continue; }

            health.TakeDamage(explosionDamage);
        }

        ExplosionEffectsRpc(pos);
        NetworkObject.Despawn();
    }

    [Rpc(SendTo.Everyone)]
    void ExplosionEffectsRpc(Vector3 pos)
    {
        GameObject explosion = Instantiate(explosionParticles, pos, Quaternion.identity);
        Destroy(explosion, particleDestroyDelay);

        AudioManager.Instance.PlaySfx(AudioManager.Instance.explosionSfx, explosion.transform);
    }

    bool IsBehindWall(Vector3 origin, Collider target)
    {
        return Physics.Linecast(origin, target.bounds.center, obstacleLayer, QueryTriggerInteraction.Ignore);
    }
}
