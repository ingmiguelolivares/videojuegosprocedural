using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Procedural3DWorldGenerator : MonoBehaviour
{
    private enum BlockKind
    {
        Grass,
        Dirt,
        Sand,
        Stone,
        Wood,
        Leaves,
        Wall,
        Roof,
        Door,
        Rock
    }

    [Header("Scenario")]
    [SerializeField] private string scenarioJsonResourcePath = "Procedural3DScenarios";
    [SerializeField] private bool generateFirstScenarioOnStart = false;

    [Header("Player")]
    [SerializeField] private GameObject starterAssetsPlayerPrefab;
    [SerializeField] private float playerSpawnPadding = 2.5f;

    [Header("World")]
    [SerializeField] private Transform worldRoot;
    [SerializeField] private Material defaultMaterial;

    private readonly Dictionary<BlockKind, Material> materials = new Dictionary<BlockKind, Material>();
    private readonly List<Texture2D> runtimeTextures = new List<Texture2D>();
    private int[,] terrainHeights;
    private BlockKind[,] terrainSurface;
    private GameObject currentPlayer;

    private void Start()
    {
        EnsureWorldRoot();
        EnsureMaterials();

        if (generateFirstScenarioOnStart)
        {
            Procedural3DScenarioDefinition[] scenarios = LoadScenarios();
            if (scenarios.Length > 0)
            {
                Generate(scenarios[0]);
            }
        }
    }

    private void OnDestroy()
    {
        foreach (Texture2D texture in runtimeTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }

    public Procedural3DScenarioDefinition[] LoadScenarios()
    {
        TextAsset json = Resources.Load<TextAsset>(scenarioJsonResourcePath);
        if (json == null)
        {
            Debug.LogWarning($"No se encontro Resources/{scenarioJsonResourcePath}.json para escenarios 3D.");
            return new Procedural3DScenarioDefinition[0];
        }

        Procedural3DScenarioCollection collection = JsonUtility.FromJson<Procedural3DScenarioCollection>(json.text);
        return collection != null && collection.scenarios != null ? collection.scenarios : new Procedural3DScenarioDefinition[0];
    }

    public void Generate(Procedural3DScenarioDefinition scenario)
    {
        if (scenario == null)
        {
            return;
        }

        EnsureWorldRoot();
        EnsureMaterials();
        ClearWorld();

        int width = Mathf.Clamp(scenario.mapWidth, 8, 48);
        int depth = Mathf.Clamp(scenario.mapDepth, 8, 48);
        int maxHeight = Mathf.Clamp(scenario.maxHeight, 1, 8);

        terrainHeights = new int[width, depth];
        terrainSurface = new BlockKind[width, depth];

        BuildTerrain(scenario, width, depth, maxHeight);
        BuildObjects(scenario, width, depth);
        EnsureLighting();
        SpawnPlayer(scenario, width, depth);
    }

    public void SetStarterAssetsPlayerPrefab(GameObject prefab)
    {
        starterAssetsPlayerPrefab = prefab;
    }

    private void BuildTerrain(Procedural3DScenarioDefinition scenario, int width, int depth, int maxHeight)
    {
        float offsetX = scenario.seed * 0.173f;
        float offsetZ = scenario.seed * 0.119f;
        float scale = Mathf.Max(2f, scenario.terrainScale);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                float noise = Mathf.PerlinNoise((x + offsetX) / scale, (z + offsetZ) / scale);
                float ridge = Mathf.PerlinNoise((x - offsetZ) / (scale * 0.55f), (z + offsetX) / (scale * 0.55f));
                int height = Mathf.Clamp(Mathf.RoundToInt(noise * maxHeight + ridge * 1.4f), 1, maxHeight + 1);
                BlockKind topKind = SelectSurfaceKind(noise, scenario);

                terrainHeights[x, z] = height;
                terrainSurface[x, z] = topKind;

                for (int y = 0; y < height; y++)
                {
                    BlockKind kind = y == height - 1 ? topKind : SelectSubsurfaceKind(y, height, topKind);
                    CreateBlock(GridToWorld(x, y, z, width, depth), kind, worldRoot, Vector3.one, $"Block {kind} {x},{y},{z}");
                }
            }
        }
    }

    private void BuildObjects(Procedural3DScenarioDefinition scenario, int width, int depth)
    {
        System.Random random = new System.Random(scenario.seed);
        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();

        int houses = Mathf.Clamp(scenario.houseCount, 0, 8);
        for (int i = 0; i < houses; i++)
        {
            Vector2Int point = FindBuildablePoint(random, width, depth, occupied, 4);
            if (point.x >= 0)
            {
                BuildHouse(point.x, point.y, width, depth, occupied);
            }
        }

        for (int x = 2; x < width - 2; x++)
        {
            for (int z = 2; z < depth - 2; z++)
            {
                if (occupied.Contains(new Vector2Int(x, z)))
                {
                    continue;
                }

                if (random.NextDouble() > scenario.objectChance)
                {
                    continue;
                }

                double roll = random.NextDouble();
                if (roll < scenario.treeChance)
                {
                    BuildTree(x, z, width, depth, occupied);
                }
                else if (roll < scenario.treeChance + scenario.rockChance)
                {
                    BuildRock(x, z, width, depth, occupied);
                }
                else
                {
                    BuildCrate(x, z, width, depth, occupied);
                }
            }
        }
    }

    private void BuildHouse(int startX, int startZ, int width, int depth, HashSet<Vector2Int> occupied)
    {
        int houseWidth = 4;
        int houseDepth = 4;
        int baseHeight = GetFlatBaseHeight(startX, startZ, houseWidth, houseDepth);

        for (int x = startX; x < startX + houseWidth; x++)
        {
            for (int z = startZ; z < startZ + houseDepth; z++)
            {
                occupied.Add(new Vector2Int(x, z));
                for (int y = terrainHeights[x, z]; y < baseHeight; y++)
                {
                    CreateBlock(GridToWorld(x, y, z, width, depth), BlockKind.Dirt, worldRoot, Vector3.one, $"House Foundation {x},{y},{z}");
                }
            }
        }

        for (int x = startX; x < startX + houseWidth; x++)
        {
            for (int z = startZ; z < startZ + houseDepth; z++)
            {
                bool border = x == startX || x == startX + houseWidth - 1 || z == startZ || z == startZ + houseDepth - 1;
                if (!border)
                {
                    continue;
                }

                for (int y = 0; y < 3; y++)
                {
                    BlockKind kind = z == startZ && x == startX + 1 && y == 0 ? BlockKind.Door : BlockKind.Wall;
                    CreateBlock(GridToWorld(x, baseHeight + y, z, width, depth), kind, worldRoot, Vector3.one, $"House {kind} {x},{z}");
                }
            }
        }

        for (int x = startX - 1; x <= startX + houseWidth; x++)
        {
            for (int z = startZ - 1; z <= startZ + houseDepth; z++)
            {
                if (IsInside(x, z, width, depth))
                {
                    CreateBlock(GridToWorld(x, baseHeight + 3, z, width, depth), BlockKind.Roof, worldRoot, Vector3.one, $"House Roof {x},{z}");
                }
            }
        }
    }

    private void BuildTree(int x, int z, int width, int depth, HashSet<Vector2Int> occupied)
    {
        occupied.Add(new Vector2Int(x, z));
        int baseY = terrainHeights[x, z];
        for (int y = 0; y < 3; y++)
        {
            CreateBlock(GridToWorld(x, baseY + y, z, width, depth), BlockKind.Wood, worldRoot, Vector3.one, $"Tree Trunk {x},{z}");
        }

        for (int lx = -1; lx <= 1; lx++)
        {
            for (int lz = -1; lz <= 1; lz++)
            {
                if (!IsInside(x + lx, z + lz, width, depth))
                {
                    continue;
                }

                Vector3 scale = lx == 0 && lz == 0 ? Vector3.one : Vector3.one * 0.9f;
                CreateBlock(GridToWorld(x + lx, baseY + 3, z + lz, width, depth), BlockKind.Leaves, worldRoot, scale, $"Tree Leaves {x},{z}");
            }
        }

        CreateBlock(GridToWorld(x, baseY + 4, z, width, depth), BlockKind.Leaves, worldRoot, Vector3.one * 0.95f, $"Tree Crown {x},{z}");
    }

    private void BuildRock(int x, int z, int width, int depth, HashSet<Vector2Int> occupied)
    {
        occupied.Add(new Vector2Int(x, z));
        Vector3 position = GridToWorld(x, terrainHeights[x, z], z, width, depth);
        Vector3 scale = new Vector3(0.85f, 0.65f, 0.85f);
        CreateBlock(position, BlockKind.Rock, worldRoot, scale, $"Rock {x},{z}");
    }

    private void BuildCrate(int x, int z, int width, int depth, HashSet<Vector2Int> occupied)
    {
        occupied.Add(new Vector2Int(x, z));
        CreateBlock(GridToWorld(x, terrainHeights[x, z], z, width, depth), BlockKind.Wood, worldRoot, Vector3.one, $"Wood Object {x},{z}");
    }

    private Vector2Int FindBuildablePoint(System.Random random, int width, int depth, HashSet<Vector2Int> occupied, int size)
    {
        for (int attempt = 0; attempt < 120; attempt++)
        {
            int maxX = Mathf.Max(3, width - size - 2);
            int maxZ = Mathf.Max(3, depth - size - 2);
            int x = random.Next(2, maxX);
            int z = random.Next(2, maxZ);
            if (IsAreaClearAndFlat(x, z, size, occupied))
            {
                return new Vector2Int(x, z);
            }
        }

        return new Vector2Int(-1, -1);
    }

    private bool IsAreaClearAndFlat(int startX, int startZ, int size, HashSet<Vector2Int> occupied)
    {
        int firstHeight = terrainHeights[startX, startZ];
        for (int x = startX; x < startX + size; x++)
        {
            for (int z = startZ; z < startZ + size; z++)
            {
                if (occupied.Contains(new Vector2Int(x, z)))
                {
                    return false;
                }

                if (Mathf.Abs(terrainHeights[x, z] - firstHeight) > 1)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private int GetFlatBaseHeight(int startX, int startZ, int width, int depth)
    {
        int height = 1;
        for (int x = startX; x < startX + width; x++)
        {
            for (int z = startZ; z < startZ + depth; z++)
            {
                height = Mathf.Max(height, terrainHeights[x, z]);
            }
        }

        return height;
    }

    private BlockKind SelectSurfaceKind(float noise, Procedural3DScenarioDefinition scenario)
    {
        if (scenario.theme == "desert" || noise < scenario.sandLevel)
        {
            return BlockKind.Sand;
        }

        if (noise < scenario.grassLevel)
        {
            return BlockKind.Grass;
        }

        return BlockKind.Stone;
    }

    private static BlockKind SelectSubsurfaceKind(int y, int height, BlockKind topKind)
    {
        if (topKind == BlockKind.Sand && y >= height - 2)
        {
            return BlockKind.Sand;
        }

        return y < height - 3 ? BlockKind.Stone : BlockKind.Dirt;
    }

    private GameObject CreateBlock(Vector3 position, BlockKind kind, Transform parent, Vector3 scale, string name)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.position = position;
        block.transform.localScale = scale;

        Renderer renderer = block.GetComponent<Renderer>();
        renderer.sharedMaterial = materials[kind];
        return block;
    }

    private void SpawnPlayer(Procedural3DScenarioDefinition scenario, int width, int depth)
    {
        Vector2Int spawnCell = FindSpawnCell(width, depth);
        Vector3 spawnPosition = GridToWorld(spawnCell.x, terrainHeights[spawnCell.x, spawnCell.y] + playerSpawnPadding, spawnCell.y, width, depth);

        if (currentPlayer == null)
        {
            currentPlayer = starterAssetsPlayerPrefab != null
                ? Instantiate(starterAssetsPlayerPrefab)
                : CreateFallbackPlayer();
            currentPlayer.name = "Procedural First Person Player";
        }

        CharacterController controller = currentPlayer.GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        currentPlayer.transform.position = spawnPosition;
        currentPlayer.transform.rotation = Quaternion.Euler(0f, scenario.seed % 360, 0f);

        if (controller != null)
        {
            controller.enabled = true;
        }

        Camera camera = EnsurePlayerCamera(currentPlayer);
#if ENABLE_INPUT_SYSTEM
        PlayerInput playerInput = currentPlayer.GetComponent<PlayerInput>();
        if (playerInput != null)
        {
            playerInput.camera = camera;
        }
#endif

        StarterAssetsInputs starterInputs = currentPlayer.GetComponent<StarterAssetsInputs>();
        if (starterInputs != null)
        {
            starterInputs.cursorLocked = false;
            starterInputs.cursorInputForLook = true;
        }

        Procedural3DFirstPersonController fallback = currentPlayer.GetComponent<Procedural3DFirstPersonController>();
        if (fallback != null)
        {
            fallback.SetCamera(camera);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private GameObject CreateFallbackPlayer()
    {
        GameObject player = new GameObject("Procedural First Person Player");
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.45f;
        controller.center = new Vector3(0f, 1f, 0f);
        player.AddComponent<Procedural3DFirstPersonController>();
        return player;
    }

    private Camera EnsurePlayerCamera(GameObject player)
    {
        Transform cameraTarget = player.transform.Find("PlayerCameraRoot") ?? player.transform;
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camera.transform.SetParent(cameraTarget, false);
        camera.transform.localPosition = Vector3.zero;
        camera.transform.localRotation = Quaternion.identity;
        camera.fieldOfView = 65f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 250f;
        camera.clearFlags = CameraClearFlags.Skybox;
        return camera;
    }

    private Vector2Int FindSpawnCell(int width, int depth)
    {
        int centerX = width / 2;
        int centerZ = depth / 2;
        int bestX = centerX;
        int bestZ = centerZ;
        int bestScore = int.MaxValue;

        for (int x = 1; x < width - 1; x++)
        {
            for (int z = 1; z < depth - 1; z++)
            {
                int distance = Mathf.Abs(x - centerX) + Mathf.Abs(z - centerZ);
                int heightPenalty = terrainSurface[x, z] == BlockKind.Stone ? 12 : 0;
                int score = distance + heightPenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestX = x;
                    bestZ = z;
                }
            }
        }

        return new Vector2Int(bestX, bestZ);
    }

    private Vector3 GridToWorld(int x, int y, int z, int width, int depth)
    {
        return new Vector3(x - width * 0.5f + 0.5f, y + 0.5f, z - depth * 0.5f + 0.5f);
    }

    private Vector3 GridToWorld(int x, float y, int z, int width, int depth)
    {
        return new Vector3(x - width * 0.5f + 0.5f, y, z - depth * 0.5f + 0.5f);
    }

    private static bool IsInside(int x, int z, int width, int depth)
    {
        return x >= 0 && z >= 0 && x < width && z < depth;
    }

    private void ClearWorld()
    {
        for (int i = worldRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(worldRoot.GetChild(i).gameObject);
        }
    }

    private void EnsureWorldRoot()
    {
        if (worldRoot != null)
        {
            return;
        }

        GameObject root = GameObject.Find("Procedural 3D World");
        if (root == null)
        {
            root = new GameObject("Procedural 3D World");
        }

        worldRoot = root.transform;
    }

    private void EnsureLighting()
    {
        Light light = FindFirstObjectByType<Light>();
        if (light == null)
        {
            GameObject lightObject = new GameObject("Directional Light");
            light = lightObject.AddComponent<Light>();
        }

        light.type = LightType.Directional;
        light.intensity = 1.4f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.58f, 0.62f, 0.68f);
    }

    private void EnsureMaterials()
    {
        if (materials.Count > 0)
        {
            return;
        }

        materials[BlockKind.Grass] = CreateTexturedMaterial("Generated Grass", new Color32(57, 132, 54, 255), new Color32(112, 177, 73, 255), 17);
        materials[BlockKind.Dirt] = CreateTexturedMaterial("Generated Dirt", new Color32(102, 72, 44, 255), new Color32(151, 104, 62, 255), 29);
        materials[BlockKind.Sand] = CreateTexturedMaterial("Generated Sand", new Color32(206, 181, 106, 255), new Color32(242, 220, 151, 255), 41);
        materials[BlockKind.Stone] = CreateTexturedMaterial("Generated Stone", new Color32(97, 103, 110, 255), new Color32(153, 159, 162, 255), 53);
        materials[BlockKind.Wood] = CreateTexturedMaterial("Generated Wood", new Color32(116, 75, 39, 255), new Color32(176, 116, 61, 255), 67);
        materials[BlockKind.Leaves] = CreateTexturedMaterial("Generated Leaves", new Color32(36, 103, 66, 255), new Color32(74, 158, 84, 255), 79);
        materials[BlockKind.Wall] = CreateTexturedMaterial("Generated House Wall", new Color32(190, 177, 142, 255), new Color32(226, 211, 168, 255), 83);
        materials[BlockKind.Roof] = CreateTexturedMaterial("Generated Roof", new Color32(137, 42, 39, 255), new Color32(188, 76, 55, 255), 97);
        materials[BlockKind.Door] = CreateTexturedMaterial("Generated Door", new Color32(88, 49, 27, 255), new Color32(133, 77, 39, 255), 101);
        materials[BlockKind.Rock] = CreateTexturedMaterial("Generated Rock", new Color32(82, 87, 91, 255), new Color32(129, 135, 140, 255), 113);
    }

    private Material CreateTexturedMaterial(string materialName, Color32 dark, Color32 light, int seed)
    {
        Texture2D texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        texture.name = $"{materialName} Texture";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Repeat;
        runtimeTextures.Add(texture);

        for (int y = 0; y < texture.height; y++)
        {
            for (int x = 0; x < texture.width; x++)
            {
                float grain = Mathf.PerlinNoise((x + seed) * 0.18f, (y - seed) * 0.18f);
                float line = (x + y + seed) % 11 == 0 ? 0.22f : 0f;
                float t = Mathf.Clamp01(grain + line);
                texture.SetPixel(x, y, Color.Lerp(dark, light, t));
            }
        }

        texture.Apply();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = defaultMaterial != null ? new Material(defaultMaterial) : new Material(shader);
        material.name = materialName;
        material.mainTexture = texture;
        material.color = Color.white;
        return material;
    }
}
