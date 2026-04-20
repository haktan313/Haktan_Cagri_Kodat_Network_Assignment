using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles shooting. Owner requests shots via ServerRpc, server spawns projectiles authoritatively.
/// </summary>
public class PlayerShooting : NetworkBehaviour
{
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private float projectileSpeed = 40f;
    [SerializeField] private float projectileDamage = 25f;

    private float nextFireTime;
    private Transform cameraTransform;
    private bool shootingEnabled = true;

    public void SetShootingEnabled(bool enabled)
    {
        shootingEnabled = enabled;
    }

    private void Update()
    {
        if (!IsOwner || !shootingEnabled) return;

        if (cameraTransform == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.isPressed && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            ShootServerRpc(cameraTransform.position, cameraTransform.forward);
        }
    }

    [ServerRpc]
    private void ShootServerRpc(Vector3 origin, Vector3 direction)
    {
        // Spawn projectile on server
        var prefab = GameManager.Instance.ProjectilePrefab;
        if (prefab == null) return;

        var go = Instantiate(prefab, origin + direction * 0.5f, Quaternion.LookRotation(direction));
        var no = go.GetComponent<NetworkObject>();
        no.Spawn();

        var proj = go.GetComponent<Projectile>();
        proj.Initialize(OwnerClientId, direction * projectileSpeed, projectileDamage);
    }
}
