using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative game manager. Handles scoring, spawning, and game state.
/// Uses connection approval to spawn players at correct spawn points.
/// </summary>
public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Prefabs")]
    public GameObject ProjectilePrefab;

    [Header("Spawn Points")]
    public Transform[] SpawnPoints;

    // Server-side score tracking
    private Dictionary<ulong, int> kills = new Dictionary<ulong, int>();
    private Dictionary<ulong, int> deaths = new Dictionary<ulong, int>();
    private int spawnIndex;

    // Synced scoreboard data for UI
    public NetworkList<ScoreEntry> Scoreboard;

    private void Awake()
    {
        Instance = this;
        Scoreboard = new NetworkList<ScoreEntry>();
    }

    private void Start()
    {
        // Enable connection approval so we can set spawn position
        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCallback;
    }

    private void ApprovalCallback(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = true;
        response.CreatePlayerObject = true;

        // Assign spawn position
        Vector3 spawnPos = GetSpawnPosition();
        response.Position = spawnPos;
        response.Rotation = Quaternion.identity;
    }

    public Vector3 GetSpawnPosition()
    {
        if (SpawnPoints != null && SpawnPoints.Length > 0)
        {
            var sp = SpawnPoints[spawnIndex % SpawnPoints.Length];
            spawnIndex++;
            return sp.position;
        }
        return new Vector3(Random.Range(-8f, 8f), 2f, Random.Range(-8f, 8f));
    }

    public void AddKill(ulong clientId)
    {
        if (!IsServer) return;
        if (!kills.ContainsKey(clientId)) kills[clientId] = 0;
        kills[clientId]++;
        UpdateScoreboard();
    }

    public void AddDeath(ulong clientId)
    {
        if (!IsServer) return;
        if (!deaths.ContainsKey(clientId)) deaths[clientId] = 0;
        deaths[clientId]++;
        UpdateScoreboard();
    }

    private void UpdateScoreboard()
    {
        Scoreboard.Clear();
        var allIds = new HashSet<ulong>(kills.Keys);
        foreach (var id in deaths.Keys) allIds.Add(id);

        foreach (var id in allIds)
        {
            kills.TryGetValue(id, out int k);
            deaths.TryGetValue(id, out int d);
            Scoreboard.Add(new ScoreEntry { ClientId = id, Kills = k, Deaths = d });
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!kills.ContainsKey(clientId)) kills[clientId] = 0;
        if (!deaths.ContainsKey(clientId)) deaths[clientId] = 0;
        UpdateScoreboard();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }
}

/// <summary>
/// Serializable score entry for NetworkList.
/// </summary>
public struct ScoreEntry : INetworkSerializable, System.IEquatable<ScoreEntry>
{
    public ulong ClientId;
    public int Kills;
    public int Deaths;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref Kills);
        serializer.SerializeValue(ref Deaths);
    }

    public bool Equals(ScoreEntry other)
    {
        return ClientId == other.ClientId && Kills == other.Kills && Deaths == other.Deaths;
    }
}
