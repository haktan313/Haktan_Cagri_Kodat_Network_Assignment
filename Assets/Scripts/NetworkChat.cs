using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// In-game chat system using RPCs. Clients send messages via ServerRpc,
/// server broadcasts to all via ClientRpc.
/// </summary>
public class NetworkChat : NetworkBehaviour
{
    public static NetworkChat Instance { get; private set; }

    public struct ChatMessage
    {
        public string SenderName;
        public string Message;
    }

    public List<ChatMessage> Messages { get; private set; } = new List<ChatMessage>();
    public event System.Action OnMessageReceived;

    // UI state
    private bool showChat;
    private string inputText = "";
    private Vector2 scrollPos;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.tKey.wasPressedThisFrame)
        {
            if (!showChat)
            {
                showChat = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        if (keyboard.escapeKey.wasPressedThisFrame && showChat)
        {
            showChat = false;
            inputText = "";
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnGUI()
    {
        // Always show recent messages
        float boxWidth = 350f;
        float boxHeight = 180f;
        float x = 10f;
        float y = Screen.height - boxHeight - 50f;

        GUI.Box(new Rect(x, y, boxWidth, boxHeight), "");

        GUILayout.BeginArea(new Rect(x + 5, y + 5, boxWidth - 10, boxHeight - 10));
        scrollPos = GUILayout.BeginScrollView(scrollPos);

        int startIdx = Mathf.Max(0, Messages.Count - 20);
        for (int i = startIdx; i < Messages.Count; i++)
        {
            var msg = Messages[i];
            GUILayout.Label($"<b>{msg.SenderName}:</b> {msg.Message}");
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (showChat)
        {
            GUI.SetNextControlName("ChatInput");
            inputText = GUI.TextField(new Rect(x, y + boxHeight + 5, boxWidth - 60, 25), inputText);
            GUI.FocusControl("ChatInput");

            if (GUI.Button(new Rect(x + boxWidth - 55, y + boxHeight + 5, 55, 25), "Send") ||
                (Event.current.isKey && Event.current.keyCode == KeyCode.Return && showChat && inputText.Length > 0))
            {
                if (!string.IsNullOrWhiteSpace(inputText))
                {
                    SendChatMessageServerRpc(inputText);
                    inputText = "";
                    showChat = false;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
        else
        {
            GUI.Label(new Rect(x, y + boxHeight + 5, boxWidth, 25), "Press T or Enter to chat");
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void SendChatMessageServerRpc(string message, ServerRpcParams rpcParams = default)
    {
        ulong senderId = rpcParams.Receive.SenderClientId;
        string senderName = $"Player {senderId}";
        BroadcastMessageClientRpc(senderName, message);
    }

    [ClientRpc]
    private void BroadcastMessageClientRpc(string senderName, string message)
    {
        Messages.Add(new ChatMessage { SenderName = senderName, Message = message });
        scrollPos.y = float.MaxValue;
        OnMessageReceived?.Invoke();
    }
}
