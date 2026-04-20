using UnityEngine;
using UnityEditor;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Netcode.Components;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor tool that sets up the entire FPS Multiplayer Shooter scene with one click.
/// Menu: Tools > FPS Shooter Setup > Setup Everything
/// </summary>
public class GameSetupTool : EditorWindow
{
    [MenuItem("Tools/FPS Shooter Setup/Setup Everything (One Click)")]
    public static void SetupEverything()
    {
        if (!EditorUtility.DisplayDialog("FPS Shooter Setup",
            "This will set up the entire game scene including:\n\n" +
            "- NetworkManager with UnityTransport\n" +
            "- Player Prefab (FPS controller + shooting + health)\n" +
            "- Projectile Prefab\n" +
            "- Game Arena (floor + walls + obstacles)\n" +
            "- Spawn Points\n" +
            "- Game Manager + Chat + UI\n" +
            "- Lighting\n\n" +
            "Proceed?", "Setup", "Cancel"))
            return;

        CreateScene();
        CreateProjectilePrefab();
        CreatePlayerPrefab();
        SetupNetworkManager();
        CreateArena();
        CreateSpawnPoints();
        CreateGameSystems();
        SetupLighting();

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Setup Complete",
            "FPS Shooter scene is ready!\n\n" +
            "How to test:\n" +
            "1. Build the project (File > Build Settings > Build)\n" +
            "2. Run the built exe and click 'Host Game'\n" +
            "3. Press Play in the Editor and click 'Join Game'\n" +
            "4. WASD to move, Mouse to look, Left-Click to shoot\n" +
            "5. T or Enter to chat, Tab for scoreboard",
            "OK");
    }

    [MenuItem("Tools/FPS Shooter Setup/Create Player Prefab Only")]
    public static void CreatePlayerPrefabMenu() { CreatePlayerPrefab(); }

    [MenuItem("Tools/FPS Shooter Setup/Create Projectile Prefab Only")]
    public static void CreateProjectilePrefabMenu() { CreateProjectilePrefab(); }

    [MenuItem("Tools/FPS Shooter Setup/Create Arena Only")]
    public static void CreateArenaMenu() { CreateArena(); }

    private static void CreateScene()
    {
        // Keep the Main Camera for the menu screen (before players connect).
        // It will be disabled automatically when a player spawns and creates its own camera.
        var existingCam = GameObject.Find("Main Camera");
        if (existingCam == null)
        {
            // Create a scene camera if none exists
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            cam.fieldOfView = 60f;
            camObj.transform.position = new Vector3(0f, 15f, -15f);
            camObj.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        }
        else
        {
            // Position existing camera to look at the arena
            existingCam.transform.position = new Vector3(0f, 15f, -15f);
            existingCam.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        }
    }

    private static void CreateProjectilePrefab()
    {
        // Create projectile GameObject
        var projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Projectile";
        projectile.transform.localScale = Vector3.one * 0.2f;

        // Make trigger collider
        var col = projectile.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f;

        // Add Rigidbody (kinematic - we move it manually)
        var rb = projectile.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Network components
        projectile.AddComponent<NetworkObject>();
        var nt = projectile.AddComponent<NetworkTransform>();
        nt.SyncScaleX = false;
        nt.SyncScaleY = false;
        nt.SyncScaleZ = false;

        // Projectile script
        projectile.AddComponent<Projectile>();

        // Set color to yellow — save material as asset
        EnsureDirectory("Assets/Materials");
        var renderer = projectile.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = Color.yellow;
        mat.SetColor("_EmissionColor", Color.yellow * 2f);
        mat.EnableKeyword("_EMISSION");
        AssetDatabase.CreateAsset(mat, "Assets/Materials/Projectile.mat");
        renderer.sharedMaterial = mat;

        // Save as prefab
        EnsureDirectory("Assets/Prefabs");
        var prefabPath = "Assets/Prefabs/Projectile.prefab";
        PrefabUtility.SaveAsPrefabAsset(projectile, prefabPath);
        Object.DestroyImmediate(projectile);

        Debug.Log($"Projectile prefab created at {prefabPath}");
    }

    private static void CreatePlayerPrefab()
    {
        // Create player capsule
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.layer = LayerMask.NameToLayer("Default");

        // Adjust collider for CharacterController (remove default)
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());

        // CharacterController
        var cc = player.AddComponent<CharacterController>();
        cc.center = new Vector3(0f, 0f, 0f);
        cc.height = 2f;
        cc.radius = 0.4f;

        // Network components
        player.AddComponent<NetworkObject>();
        var nt = player.AddComponent<ClientNetworkTransform>();
        nt.SyncScaleX = false;
        nt.SyncScaleY = false;
        nt.SyncScaleZ = false;

        // Game scripts
        player.AddComponent<PlayerController>();
        player.AddComponent<PlayerShooting>();
        player.AddComponent<PlayerHealth>();
        player.AddComponent<PlayerColor>();

        // Player body material — save as asset so shader reference persists at runtime
        EnsureDirectory("Assets/Materials");
        var renderer = player.GetComponent<Renderer>();
        var bodyMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bodyMat.color = Color.white; // Will be overridden by PlayerColor at runtime
        AssetDatabase.CreateAsset(bodyMat, "Assets/Materials/PlayerBody.mat");
        renderer.sharedMaterial = bodyMat;

        // Gun visual (a small cube as gun model)
        var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gun.name = "GunModel";
        gun.transform.SetParent(player.transform);
        gun.transform.localPosition = new Vector3(0.3f, 0.4f, 0.5f);
        gun.transform.localScale = new Vector3(0.1f, 0.1f, 0.4f);
        Object.DestroyImmediate(gun.GetComponent<BoxCollider>());
        var gunMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        gunMat.color = new Color(0.2f, 0.2f, 0.2f);
        AssetDatabase.CreateAsset(gunMat, "Assets/Materials/GunMetal.mat");
        gun.GetComponent<Renderer>().sharedMaterial = gunMat;

        // Save as prefab
        EnsureDirectory("Assets/Prefabs");
        var prefabPath = "Assets/Prefabs/Player.prefab";
        PrefabUtility.SaveAsPrefabAsset(player, prefabPath);
        Object.DestroyImmediate(player);

        Debug.Log($"Player prefab created at {prefabPath}");
    }

    private static void SetupNetworkManager()
    {
        // Check if NetworkManager already exists
        var existing = Object.FindFirstObjectByType<NetworkManager>();
        if (existing != null)
        {
            Debug.Log("NetworkManager already exists, skipping.");
            return;
        }

        var nmObj = new GameObject("NetworkManager");
        var nm = nmObj.AddComponent<NetworkManager>();

        // Add UnityTransport
        var transport = nmObj.AddComponent<UnityTransport>();
        nm.NetworkConfig.NetworkTransport = transport;

        // Set player prefab
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        if (playerPrefab != null)
        {
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
        }

        // Register projectile prefab in the network prefab list
        var projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectile.prefab");
        if (projectilePrefab != null)
        {
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = projectilePrefab });
        }

        // Also add player to prefab list
        if (playerPrefab != null)
        {
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = playerPrefab });
        }

        Debug.Log("NetworkManager set up.");
    }

    private static void CreateArena()
    {
        // Parent object
        var arena = new GameObject("Arena");

        // Floor
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(arena.transform);
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(30f, 0.5f, 30f);
        floor.isStatic = true;
        SetMaterial(floor, new Color(0.3f, 0.3f, 0.35f));

        // Walls
        CreateWall(arena.transform, "WallNorth", new Vector3(0, 2, 15), new Vector3(30, 4, 0.5f));
        CreateWall(arena.transform, "WallSouth", new Vector3(0, 2, -15), new Vector3(30, 4, 0.5f));
        CreateWall(arena.transform, "WallEast", new Vector3(15, 2, 0), new Vector3(0.5f, 4, 30));
        CreateWall(arena.transform, "WallWest", new Vector3(-15, 2, 0), new Vector3(0.5f, 4, 30));

        // Obstacles / cover
        CreateObstacle(arena.transform, "Crate1", new Vector3(5, 1, 5), new Vector3(2, 2, 2));
        CreateObstacle(arena.transform, "Crate2", new Vector3(-5, 1, -5), new Vector3(2, 2, 2));
        CreateObstacle(arena.transform, "Crate3", new Vector3(-7, 1, 6), new Vector3(3, 2, 1));
        CreateObstacle(arena.transform, "Crate4", new Vector3(7, 1, -3), new Vector3(1, 2, 3));
        CreateObstacle(arena.transform, "WallCover1", new Vector3(0, 1.5f, 8), new Vector3(6, 3, 0.5f));
        CreateObstacle(arena.transform, "WallCover2", new Vector3(0, 1.5f, -8), new Vector3(6, 3, 0.5f));
        CreateObstacle(arena.transform, "Pillar1", new Vector3(10, 2, 10), new Vector3(1, 4, 1));
        CreateObstacle(arena.transform, "Pillar2", new Vector3(-10, 2, -10), new Vector3(1, 4, 1));
        CreateObstacle(arena.transform, "Pillar3", new Vector3(-10, 2, 10), new Vector3(1, 4, 1));
        CreateObstacle(arena.transform, "Pillar4", new Vector3(10, 2, -10), new Vector3(1, 4, 1));

        // Center platform
        CreateObstacle(arena.transform, "CenterPlatform", new Vector3(0, 0.5f, 0), new Vector3(4, 1, 4));

        Debug.Log("Arena created.");
    }

    private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent);
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.isStatic = true;
        SetMaterial(wall, new Color(0.5f, 0.45f, 0.4f));
    }

    private static void CreateObstacle(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.transform.localScale = scale;
        obj.isStatic = true;
        SetMaterial(obj, new Color(0.6f, 0.4f, 0.25f));
    }

    private static void CreateSpawnPoints()
    {
        var spawnParent = new GameObject("SpawnPoints");

        Vector3[] positions = new Vector3[]
        {
            new Vector3(-12, 2f, -12),
            new Vector3(12, 2f, 12),
            new Vector3(-12, 2f, 12),
            new Vector3(12, 2f, -12),
            new Vector3(0, 2f, -12),
            new Vector3(0, 2f, 12),
        };

        var spawnTransforms = new Transform[positions.Length];

        for (int i = 0; i < positions.Length; i++)
        {
            var sp = new GameObject($"SpawnPoint_{i}");
            sp.transform.SetParent(spawnParent.transform);
            sp.transform.position = positions[i];
            spawnTransforms[i] = sp.transform;

            // Add a small gizmo icon for visibility in editor
            var icon = sp.AddComponent<SpawnPointGizmo>();
        }

        // Store spawn points reference (will be linked to GameManager)
        spawnParent.AddComponent<SpawnPointsHolder>().SpawnTransforms = spawnTransforms;

        Debug.Log($"Created {positions.Length} spawn points.");
    }

    private static void CreateGameSystems()
    {
        // GameManager
        var gmObj = new GameObject("GameManager");
        var gm = gmObj.AddComponent<GameManager>();

        // Link projectile prefab
        var projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectile.prefab");
        gm.ProjectilePrefab = projectilePrefab;

        // Link spawn points
        var spawnHolder = Object.FindFirstObjectByType<SpawnPointsHolder>();
        if (spawnHolder != null)
        {
            gm.SpawnPoints = spawnHolder.SpawnTransforms;
        }

        // NetworkObject for GameManager (needed for NetworkBehaviour)
        gmObj.AddComponent<NetworkObject>();

        // Chat system on GameManager
        gmObj.AddComponent<NetworkChat>();

        // Network UI (on a separate always-present object)
        var uiObj = new GameObject("NetworkUI");
        uiObj.AddComponent<NetworkUI>();

        Debug.Log("Game systems created.");
    }

    private static void SetupLighting()
    {
        // Find or create directional light
        var light = Object.FindFirstObjectByType<Light>();
        if (light == null)
        {
            var lightObj = new GameObject("Directional Light");
            light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
        }

        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        light.intensity = 1.2f;
        light.color = new Color(1f, 0.96f, 0.9f);
        light.shadows = LightShadows.Soft;

        Debug.Log("Lighting configured.");
    }

    private static int matCounter = 0;

    private static void SetMaterial(GameObject obj, Color color)
    {
        var renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            EnsureDirectory("Assets/Materials");
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            string safeName = obj.name.Replace(" ", "_");
            string path = $"Assets/Materials/Arena_{safeName}_{matCounter++}.mat";
            AssetDatabase.CreateAsset(mat, path);
            renderer.sharedMaterial = mat;
        }
    }

    private static void EnsureDirectory(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            var parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
