using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Connection UI: Host/Client buttons and IP input. Also shows HUD (health, scoreboard).
/// </summary>
public class NetworkUI : MonoBehaviour
{
    private string ipAddress = "127.0.0.1";
    private string port = "7777";
    private bool showScoreboard;

    private void Update()
    {
        var keyboard = Keyboard.current;
        showScoreboard = keyboard != null && keyboard.tabKey.isPressed;
    }

    private void OnGUI()
    {
        if (!NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsServer)
        {
            DrawConnectionUI();
        }
        else
        {
            DrawHUD();
            if (showScoreboard) DrawScoreboard();
        }
    }

    private void DrawConnectionUI()
    {
        float w = 280f, h = 200f;
        float x = (Screen.width - w) / 2f;
        float y = (Screen.height - h) / 2f;

        GUI.Box(new Rect(x, y, w, h), "FPS Shooter - Multiplayer");

        float ly = y + 30f;

        GUI.Label(new Rect(x + 10, ly, 60, 25), "IP:");
        ipAddress = GUI.TextField(new Rect(x + 50, ly, 150, 25), ipAddress);
        ly += 35f;

        GUI.Label(new Rect(x + 10, ly, 60, 25), "Port:");
        port = GUI.TextField(new Rect(x + 50, ly, 80, 25), port);
        ly += 40f;

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

        if (GUI.Button(new Rect(x + 10, ly, 120, 35), "Host Game"))
        {
            if (ushort.TryParse(port, out ushort p))
            {
                transport.SetConnectionData("0.0.0.0", p);
            }
            NetworkManager.Singleton.StartHost();
        }

        if (GUI.Button(new Rect(x + 145, ly, 120, 35), "Join Game"))
        {
            if (ushort.TryParse(port, out ushort p))
            {
                transport.SetConnectionData(ipAddress, p);
            }
            NetworkManager.Singleton.StartClient();
        }

        ly += 45f;
        if (GUI.Button(new Rect(x + 60, ly, 160, 30), "Start Server Only"))
        {
            if (ushort.TryParse(port, out ushort p))
            {
                transport.SetConnectionData("0.0.0.0", p);
            }
            NetworkManager.Singleton.StartServer();
        }
    }

    private void DrawHUD()
    {
        // Find local player health
        var localPlayer = NetworkManager.Singleton.SpawnManager?.GetLocalPlayerObject();
        if (localPlayer != null)
        {
            var health = localPlayer.GetComponent<PlayerHealth>();
            if (health != null)
            {
                float hp = health.CurrentHealth.Value;
                string hpText = health.IsDead.Value ? "DEAD - Respawning..." : $"HP: {hp:F0}/100";

                // Health bar
                GUI.Box(new Rect(Screen.width / 2 - 100, Screen.height - 50, 200, 30), "");
                GUI.color = health.IsDead.Value ? Color.red : Color.green;
                GUI.Box(new Rect(Screen.width / 2 - 98, Screen.height - 48, 196 * (hp / 100f), 26), "");
                GUI.color = Color.white;

                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(Screen.width / 2 - 100, Screen.height - 50, 200, 30), hpText, style);
            }
        }

        // Crosshair
        float cs = 2f;
        GUI.color = Color.white;
        GUI.Box(new Rect(Screen.width / 2 - 10, Screen.height / 2 - cs / 2, 20, cs), "");
        GUI.Box(new Rect(Screen.width / 2 - cs / 2, Screen.height / 2 - 10, cs, 20), "");

        // Connection info
        GUI.Label(new Rect(10, 10, 300, 25), $"Connected as {(NetworkManager.Singleton.IsHost ? "Host" : "Client")} | Press TAB for scoreboard");

        // Disconnect button
        if (GUI.Button(new Rect(Screen.width - 110, 10, 100, 30), "Disconnect"))
        {
            NetworkManager.Singleton.Shutdown();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void DrawScoreboard()
    {
        if (GameManager.Instance == null) return;

        float w = 350f;
        float lineH = 25f;
        int count = GameManager.Instance.Scoreboard.Count;
        float h = 40f + count * lineH + 10f;
        float x = (Screen.width - w) / 2f;
        float y = (Screen.height - h) / 2f;

        GUI.Box(new Rect(x, y, w, h), "Scoreboard");

        var headerStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(x + 10, y + 25, 120, lineH), "Player", headerStyle);
        GUI.Label(new Rect(x + 150, y + 25, 80, lineH), "Kills", headerStyle);
        GUI.Label(new Rect(x + 250, y + 25, 80, lineH), "Deaths", headerStyle);

        for (int i = 0; i < count; i++)
        {
            var entry = GameManager.Instance.Scoreboard[i];
            float ly = y + 50f + i * lineH;
            GUI.Label(new Rect(x + 10, ly, 120, lineH), $"Player {entry.ClientId}");
            GUI.Label(new Rect(x + 150, ly, 80, lineH), entry.Kills.ToString());
            GUI.Label(new Rect(x + 250, ly, 80, lineH), entry.Deaths.ToString());
        }
    }
}
