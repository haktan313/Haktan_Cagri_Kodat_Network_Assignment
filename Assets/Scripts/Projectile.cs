using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative projectile. Moves forward and deals damage on collision.
/// </summary>
public class Projectile : NetworkBehaviour
{
    [SerializeField] private float lifetime = 3f;

    private Vector3 velocity;
    private float damage;
    private ulong shooterClientId;
    private float spawnTime;

    public void Initialize(ulong shooterId, Vector3 vel, float dmg)
    {
        shooterClientId = shooterId;
        velocity = vel;
        damage = dmg;
        spawnTime = Time.time;
    }

    private void Update()
    {
        if (!IsServer) return;

        transform.position += velocity * Time.deltaTime;

        if (Time.time - spawnTime > lifetime)
        {
            GetComponent<NetworkObject>().Despawn();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        var health = other.GetComponent<PlayerHealth>();
        if (health != null && health.OwnerClientId != shooterClientId)
        {
            health.TakeDamage(damage, shooterClientId);
        }

        GetComponent<NetworkObject>().Despawn();
    }
}
