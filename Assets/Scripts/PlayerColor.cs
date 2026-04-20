using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Assigns a random color to the player on spawn. The server picks the color
/// and it syncs to all clients via a NetworkVariable.
/// Uses the existing material on the renderer (no Shader.Find at runtime).
/// </summary>
public class PlayerColor : NetworkBehaviour
{
    private NetworkVariable<Color> playerColor = new NetworkVariable<Color>(
        Color.white,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private static readonly Color[] PossibleColors = new Color[]
    {
        new Color(0.9f, 0.2f, 0.2f),   // Red
        new Color(0.2f, 0.5f, 0.9f),   // Blue
        new Color(0.2f, 0.9f, 0.3f),   // Green
        new Color(0.9f, 0.9f, 0.1f),   // Yellow
        new Color(0.9f, 0.5f, 0.1f),   // Orange
        new Color(0.1f, 0.9f, 0.9f),   // Cyan
        new Color(0.9f, 0.2f, 0.9f),   // Magenta
        new Color(1.0f, 1.0f, 1.0f),   // White
    };

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            playerColor.Value = PossibleColors[Random.Range(0, PossibleColors.Length)];
        }

        // Apply color now and whenever it changes
        ApplyColor(playerColor.Value);
        playerColor.OnValueChanged += OnColorChanged;
    }

    public override void OnNetworkDespawn()
    {
        playerColor.OnValueChanged -= OnColorChanged;
    }

    private void OnColorChanged(Color oldColor, Color newColor)
    {
        ApplyColor(newColor);
    }

    private void ApplyColor(Color color)
    {
        // Apply to the body renderer (the capsule) — not the gun
        var bodyRenderer = GetComponent<Renderer>();
        if (bodyRenderer != null)
        {
            // Use materialPropertyBlock to avoid creating new material instances
            // This works with any shader and avoids the purple shader issue
            var block = new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            bodyRenderer.SetPropertyBlock(block);
        }
    }
}
