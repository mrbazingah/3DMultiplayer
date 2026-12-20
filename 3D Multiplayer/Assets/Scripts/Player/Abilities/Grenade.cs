using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Grenade : NetworkBehaviour
{
    [SerializeField] float detonationTime;
    [SerializeField] GameObject explosionParticles;

    AudioManager audioManager;

    void Start()
    {
        audioManager = FindFirstObjectByType<AudioManager>();

        StartCoroutine(DetonationDelay());
    }

    IEnumerator DetonationDelay()
    {
        yield return new WaitForSeconds(detonationTime);

        ExplodeRpc();

        gameObject.GetComponent<NetworkObject>().Despawn();
    }

    [Rpc(SendTo.Everyone)]
    void ExplodeRpc()
    {
        Instantiate(explosionParticles, transform.position, Quaternion.identity);
        audioManager.PlaySfx(audioManager.explosionSfx, transform);
    }
}
