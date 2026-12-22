using Unity.Netcode;
using UnityEngine;

public class GrenadeAbility : Ability
{
    [SerializeField] NetworkObject grenadePrefab;
    [SerializeField] float throwForce;
    [SerializeField] float upwardForce;
    [SerializeField] float spawnDistance;

    protected override void OnActivateOwner()
    {
        Camera cam = myMovement.GetCurrentCam();
        if (cam == null) { return; }

        ThrowGrenadeServerRpc(cam.transform.position, cam.transform.forward);
    }

    [Rpc(SendTo.Server)]
    void ThrowGrenadeServerRpc(Vector3 camPos, Vector3 camForward)
    {
        if (myData.GetPlayerTeam().Value != requiredTeam) { return; }

        Vector3 spawnPos = camPos + camForward * spawnDistance;
        NetworkObject grenade = Instantiate(grenadePrefab, spawnPos, Quaternion.LookRotation(camForward));
        grenade.Spawn();

        grenade.GetComponent<Grenade>().AssignThrower(gameObject);

        Physics.IgnoreCollision(grenade.GetComponent<Collider>(), GetComponent<Collider>());

        Rigidbody rb = grenade.GetComponent<Rigidbody>();
        rb.AddForce(camForward * throwForce + Vector3.up * upwardForce, ForceMode.VelocityChange);
    }
}
