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

        Vector3 pos = transform.position;
        foreach (Collider col in Physics.OverlapSphere(pos, explosionRadius, damageLayer))
        {
            if (decoyTag.Matches(col))
            {
                col.GetComponent<NetworkObject>().Despawn();

                PlayerHealth throwerHealth = thrower.GetComponent<PlayerHealth>();
                int selfdamage = thrower.GetComponent<PlayerShooting>().GetDecoySelfDamage();
                throwerHealth.TakeDamage(selfdamage);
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
        AudioManager.Instance.PlaySfx(AudioManager.Instance.explosionSfx, explosion.transform);
    }
}
