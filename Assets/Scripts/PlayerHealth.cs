using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative health system. Handles damage, death, and respawning.
/// On death: disables movement, shooting, hides mesh, disables collider.
/// On respawn: re-enables everything and teleports to a spawn point.
/// </summary>
public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private float maxHealth = 100f;

    public NetworkVariable<float> CurrentHealth = new NetworkVariable<float>(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public NetworkVariable<bool> IsDead = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            CurrentHealth.Value = maxHealth;
            IsDead.Value = false;
        }

        // Listen for death state changes on all clients
        IsDead.OnValueChanged += OnDeadStateChanged;
    }

    public override void OnNetworkDespawn()
    {
        IsDead.OnValueChanged -= OnDeadStateChanged;
    }

    private void OnDeadStateChanged(bool wasDead, bool isDead)
    {
        if (isDead)
            DisablePlayer();
        else
            EnablePlayer();
    }

    private void DisablePlayer()
    {
        // Hide all renderers
        foreach (var r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        // Disable CharacterController so player can't collide or move
        var cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // Disable movement and shooting for the owner
        var controller = GetComponent<PlayerController>();
        if (controller != null) controller.SetInputEnabled(false);

        var shooting = GetComponent<PlayerShooting>();
        if (shooting != null) shooting.SetShootingEnabled(false);
    }

    private void EnablePlayer()
    {
        // Show all renderers
        foreach (var r in GetComponentsInChildren<Renderer>())
            r.enabled = true;

        // Re-enable CharacterController
        var cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = true;

        // Re-enable movement and shooting for the owner
        var controller = GetComponent<PlayerController>();
        if (controller != null) controller.SetInputEnabled(true);

        var shooting = GetComponent<PlayerShooting>();
        if (shooting != null) shooting.SetShootingEnabled(true);
    }

    public void TakeDamage(float damage, ulong attackerClientId)
    {
        if (!IsServer || IsDead.Value) return;

        CurrentHealth.Value -= damage;

        if (CurrentHealth.Value <= 0f)
        {
            CurrentHealth.Value = 0f;
            IsDead.Value = true;

            // Award kill to attacker
            GameManager.Instance.AddKill(attackerClientId);
            GameManager.Instance.AddDeath(OwnerClientId);

            // Respawn after delay
            Invoke(nameof(Respawn), 3f);
        }
    }

    private void Respawn()
    {
        if (!IsServer) return;

        // Teleport to random spawn point
        var spawnPos = GameManager.Instance.GetSpawnPosition();
        transform.position = spawnPos;

        // Tell clients to teleport (CharacterController needs disable/enable)
        RespawnClientRpc(spawnPos);

        // Restore health and alive state
        CurrentHealth.Value = maxHealth;
        IsDead.Value = false;
    }

    [ClientRpc]
    private void RespawnClientRpc(Vector3 position)
    {
        var cc = GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
        }
    }
}
