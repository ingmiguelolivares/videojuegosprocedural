using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class TopDown2DProceduralGenerator : MonoBehaviour
{
    private enum TopDownTileKind
    {
        DeepWater,
        Water,
        Sand,
        Grass,
        Forest,
        DirtPath,
        Rock,
        Flower
    }

    [Header("Tilemap")]
    [SerializeField] private Tilemap targetTilemap;
    [SerializeField] private bool generateOnStart = true;

    [Header("Map")]
    [SerializeField, Min(8)] private int mapWidth = 48;
    [SerializeField, Min(8)] private int mapHeight = 28;
    [SerializeField] private int seed = 2026;
    [SerializeField, Range(0.02f, 0.2f)] private float terrainScale = 0.07f;
    [SerializeField, Range(0.05f, 0.45f)] private float waterLevel = 0.28f;
    [SerializeField, Range(0.1f, 0.65f)] private float sandLevel = 0.42f;
    [SerializeField, Range(0f, 0.55f)] private float forestChance = 0.22f;
    [SerializeField, Range(0f, 0.25f)] private float rockChance = 0.06f;
    [SerializeField, Range(0f, 0.25f)] private float flowerChance = 0.08f;
    [SerializeField, Range(1, 4)] private int pathThickness = 2;

    [Header("Tiles")]
    [SerializeField, Range(16, 128)] private int tilePixelSize = 64;
    [SerializeField, Min(1f)] private float pixelsPerUnit = 64f;

    private readonly Dictionary<TopDownTileKind, Tile> runtimeTiles = new Dictionary<TopDownTileKind, Tile>();

    public void SetTargetTilemap(Tilemap tilemap)
    {
        targetTilemap = tilemap;
    }

    private void Start()
    {
        if (generateOnStart)
        {
            Generate();
        }
    }

    private void OnDestroy()
    {
        ClearRuntimeTiles();
    }

    [ContextMenu("Generate Top Down Map")]
    public void Generate()
    {
        targetTilemap = EnsureTilemap();
        CreateRuntimeTiles();

        targetTilemap.ClearAllTiles();

        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                TopDownTileKind tileKind = PickTileKind(x, y);
                targetTilemap.SetTile(new Vector3Int(x, y, 0), runtimeTiles[tileKind]);
            }
        }

        targetTilemap.RefreshAllTiles();
        CenterGeneratedMap();
        ResetPlayerSpawn();
    }

    public void Generate(TopDownScenarioDefinition scenario)
    {
        if (scenario != null)
        {
            ApplyScenario(scenario);
        }

        Generate();
    }

    private void ApplyScenario(TopDownScenarioDefinition scenario)
    {
        seed = scenario.seed;
        mapWidth = Mathf.Max(8, scenario.mapWidth);
        mapHeight = Mathf.Max(8, scenario.mapHeight);
        terrainScale = Mathf.Clamp(scenario.terrainScale, 0.02f, 0.2f);
        waterLevel = Mathf.Clamp(scenario.waterLevel, 0.05f, 0.45f);
        sandLevel = Mathf.Clamp(scenario.sandLevel, Mathf.Max(0.1f, waterLevel + 0.02f), 0.65f);
        forestChance = Mathf.Clamp(scenario.forestChance, 0f, 0.55f);
        rockChance = Mathf.Clamp(scenario.rockChance, 0f, 0.25f);
        flowerChance = Mathf.Clamp(scenario.flowerChance, 0f, 0.25f);
        pathThickness = Mathf.Clamp(scenario.pathThickness, 1, 4);
        tilePixelSize = Mathf.Clamp(scenario.tilePixelSize, 16, 128);
        pixelsPerUnit = Mathf.Max(1f, scenario.pixelsPerUnit);
    }

    private Tilemap EnsureTilemap()
    {
        if (targetTilemap != null)
        {
            EnsureTilemapRenderer(targetTilemap.gameObject);
            return targetTilemap;
        }

        Tilemap existingTilemap = FindExisting<Tilemap>();
        if (existingTilemap != null)
        {
            EnsureTilemapRenderer(existingTilemap.gameObject);
            return existingTilemap;
        }

        GameObject gridObject = new GameObject("Top-Down Grid");
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        GameObject tilemapObject = new GameObject("Top-Down Tilemap");
        tilemapObject.transform.SetParent(gridObject.transform, false);

        Tilemap tilemap = tilemapObject.AddComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
        EnsureTilemapRenderer(tilemapObject);

        return tilemap;
    }

    private static void EnsureTilemapRenderer(GameObject tilemapObject)
    {
        TilemapRenderer renderer = tilemapObject.GetComponent<TilemapRenderer>();
        if (renderer == null)
        {
            renderer = tilemapObject.AddComponent<TilemapRenderer>();
        }

        renderer.sortOrder = TilemapRenderer.SortOrder.BottomLeft;
    }

    private void CreateRuntimeTiles()
    {
        ClearRuntimeTiles();

        foreach (TopDownTileKind kind in System.Enum.GetValues(typeof(TopDownTileKind)))
        {
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = kind + " Runtime Tile";
            tile.sprite = CreateSprite(kind);
            tile.colliderType = kind == TopDownTileKind.DirtPath ? Tile.ColliderType.None : Tile.ColliderType.Grid;
            runtimeTiles.Add(kind, tile);
        }
    }

    private Sprite CreateSprite(TopDownTileKind kind)
    {
        int size = Mathf.Max(16, tilePixelSize);
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = kind + " 64px Texture";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                texture.SetPixel(x, y, SampleBaseColor(kind, x, y, size));
            }
        }

        ApplyTileDetails(texture, kind);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sprite.name = kind + " 64px Sprite";
        return sprite;
    }

    private Color SampleBaseColor(TopDownTileKind kind, int x, int y, int size)
    {
        float grain = Hash01(x, y, (int)kind * 113) - 0.5f;
        float softNoise = Mathf.PerlinNoise((x + seed * 0.19f) * 0.08f, (y - seed * 0.13f) * 0.08f);
        float ripple = Mathf.Sin((x + y * 0.6f + seed) * 0.28f) * 0.5f + 0.5f;

        switch (kind)
        {
            case TopDownTileKind.DeepWater:
                return Mix(new Color32(17, 54, 95, 255), new Color32(33, 91, 142, 255), softNoise * 0.8f + ripple * 0.2f);
            case TopDownTileKind.Water:
                return Mix(new Color32(45, 128, 185, 255), new Color32(98, 185, 219, 255), softNoise * 0.65f + ripple * 0.35f);
            case TopDownTileKind.Sand:
                return Mix(new Color32(190, 158, 91, 255), new Color32(232, 207, 142, 255), Mathf.Clamp01(softNoise + grain * 0.35f));
            case TopDownTileKind.Forest:
            case TopDownTileKind.Grass:
            case TopDownTileKind.Flower:
                return Mix(new Color32(47, 118, 67, 255), new Color32(112, 181, 84, 255), Mathf.Clamp01(softNoise + grain * 0.28f));
            case TopDownTileKind.DirtPath:
                return Mix(new Color32(105, 72, 40, 255), new Color32(165, 114, 66, 255), Mathf.Clamp01(softNoise + grain * 0.4f));
            case TopDownTileKind.Rock:
                return Mix(new Color32(61, 123, 69, 255), new Color32(94, 159, 75, 255), Mathf.Clamp01(softNoise + grain * 0.2f));
            default:
                return Color.magenta;
        }
    }

    private void ApplyTileDetails(Texture2D texture, TopDownTileKind kind)
    {
        switch (kind)
        {
            case TopDownTileKind.DeepWater:
            case TopDownTileKind.Water:
                DrawWaterHighlights(texture, kind == TopDownTileKind.DeepWater);
                break;
            case TopDownTileKind.Sand:
                DrawSandPebbles(texture);
                break;
            case TopDownTileKind.Forest:
                DrawForestCanopy(texture);
                break;
            case TopDownTileKind.DirtPath:
                DrawPathGrain(texture);
                break;
            case TopDownTileKind.Rock:
                DrawRocks(texture);
                break;
            case TopDownTileKind.Flower:
                DrawFlowers(texture);
                break;
        }
    }

    private TopDownTileKind PickTileKind(int x, int y)
    {
        float terrain = GetTerrainNoise(x, y);

        if (terrain < waterLevel * 0.62f)
        {
            return TopDownTileKind.DeepWater;
        }

        if (terrain < waterLevel)
        {
            return TopDownTileKind.Water;
        }

        bool isPath = IsPathCell(x, y);
        if (isPath)
        {
            return TopDownTileKind.DirtPath;
        }

        if (terrain < sandLevel)
        {
            return TopDownTileKind.Sand;
        }

        float rockRoll = Hash01(x, y, 17);
        if (rockRoll < rockChance)
        {
            return TopDownTileKind.Rock;
        }

        float forestNoise = Mathf.PerlinNoise((x + seed * 0.31f) * 0.14f, (y - seed * 0.17f) * 0.14f);
        if (forestNoise > 1f - forestChance)
        {
            return TopDownTileKind.Forest;
        }

        float flowerRoll = Hash01(x, y, 53);
        if (flowerRoll < flowerChance)
        {
            return TopDownTileKind.Flower;
        }

        return TopDownTileKind.Grass;
    }

    private float GetTerrainNoise(int x, int y)
    {
        float nx = (x + seed * 0.17f) * terrainScale;
        float ny = (y - seed * 0.11f) * terrainScale;
        float largeShape = Mathf.PerlinNoise(nx, ny);
        float detailShape = Mathf.PerlinNoise(nx * 2.35f + 19.3f, ny * 2.35f - 41.7f);

        return Mathf.Clamp01(largeShape * 0.78f + detailShape * 0.22f);
    }

    private bool IsPathCell(int x, int y)
    {
        float curve = Mathf.PerlinNoise((x + seed * 0.23f) * 0.08f, seed * 0.017f);
        float wave = Mathf.Sin((x + seed) * 0.18f) * mapHeight * 0.08f;
        float centerY = mapHeight * 0.5f + (curve - 0.5f) * mapHeight * 0.42f + wave;

        return Mathf.Abs(y - centerY) <= pathThickness;
    }

    private void CenterGeneratedMap()
    {
        Transform mapTransform = targetTilemap.transform.parent != null ? targetTilemap.transform.parent : targetTilemap.transform;
        mapTransform.position = new Vector3(-mapWidth * 0.5f, -mapHeight * 0.5f, 0f);
    }

    private void ResetPlayerSpawn()
    {
        TopDown2DCharacterController player = FindExisting<TopDown2DCharacterController>();
        if (player != null)
        {
            player.ResetToPath(targetTilemap);
        }
    }

    private void DrawWaterHighlights(Texture2D texture, bool deep)
    {
        Color highlight = deep ? new Color32(69, 127, 178, 255) : new Color32(146, 217, 231, 255);
        int size = texture.width;

        for (int y = 8; y < size; y += 14)
        {
            for (int x = 4; x < size - 4; x++)
            {
                int waveY = y + Mathf.RoundToInt(Mathf.Sin((x + seed) * 0.28f) * 2f);
                if ((x + y + seed) % 5 != 0)
                {
                    BlendPixel(texture, x, waveY, highlight, 0.38f);
                }
            }
        }
    }

    private void DrawSandPebbles(Texture2D texture)
    {
        int size = texture.width;

        for (int i = 0; i < 28; i++)
        {
            int x = Mathf.FloorToInt(Hash01(i, seed, 211) * size);
            int y = Mathf.FloorToInt(Hash01(i, seed, 307) * size);
            Color pebble = Mix(new Color32(130, 116, 94, 255), new Color32(93, 91, 82, 255), Hash01(i, seed, 401));
            DrawCircle(texture, x, y, Hash01(i, seed, 503) > 0.72f ? 2 : 1, pebble, 0.55f);
        }
    }

    private void DrawForestCanopy(Texture2D texture)
    {
        int size = texture.width;

        for (int i = 0; i < 7; i++)
        {
            int x = Mathf.FloorToInt((0.18f + Hash01(i, seed, 613) * 0.64f) * size);
            int y = Mathf.FloorToInt((0.18f + Hash01(i, seed, 719) * 0.64f) * size);
            int radius = 7 + Mathf.FloorToInt(Hash01(i, seed, 811) * 6f);
            Color canopy = Mix(new Color32(25, 86, 50, 255), new Color32(57, 135, 56, 255), Hash01(i, seed, 907));

            DrawCircle(texture, x, y, radius, canopy, 0.92f);
            DrawCircle(texture, x - radius / 3, y + radius / 4, Mathf.Max(3, radius / 2), new Color32(91, 166, 72, 255), 0.28f);
        }

        DrawCircle(texture, size / 2, size / 2, 3, new Color32(103, 75, 42, 255), 0.78f);
    }

    private void DrawPathGrain(Texture2D texture)
    {
        int size = texture.width;

        for (int i = 0; i < 34; i++)
        {
            int x = Mathf.FloorToInt(Hash01(i, seed, 1013) * size);
            int y = Mathf.FloorToInt(Hash01(i, seed, 1109) * size);
            Color grain = Mix(new Color32(69, 48, 32, 255), new Color32(214, 157, 89, 255), Hash01(i, seed, 1201));
            BlendPixel(texture, x, y, grain, 0.52f);
            BlendPixel(texture, x + 1, y, grain, 0.25f);
        }
    }

    private void DrawRocks(Texture2D texture)
    {
        int size = texture.width;

        for (int i = 0; i < 4; i++)
        {
            int x = Mathf.FloorToInt((0.18f + Hash01(i, seed, 1301) * 0.64f) * size);
            int y = Mathf.FloorToInt((0.18f + Hash01(i, seed, 1409) * 0.64f) * size);
            int radius = 5 + Mathf.FloorToInt(Hash01(i, seed, 1511) * 7f);
            Color rock = Mix(new Color32(82, 87, 86, 255), new Color32(153, 154, 144, 255), Hash01(i, seed, 1601));

            DrawCircle(texture, x, y, radius, rock, 0.88f);
            DrawCircle(texture, x - radius / 3, y + radius / 4, Mathf.Max(2, radius / 3), new Color32(203, 201, 187, 255), 0.35f);
            DrawCircle(texture, x + radius / 3, y - radius / 3, Mathf.Max(2, radius / 3), new Color32(50, 54, 55, 255), 0.22f);
        }
    }

    private void DrawFlowers(Texture2D texture)
    {
        int size = texture.width;
        Color[] flowerColors =
        {
            new Color32(240, 78, 92, 255),
            new Color32(255, 213, 87, 255),
            new Color32(139, 104, 219, 255),
            new Color32(245, 142, 201, 255)
        };

        for (int i = 0; i < 16; i++)
        {
            int x = Mathf.FloorToInt(Hash01(i, seed, 1709) * size);
            int y = Mathf.FloorToInt(Hash01(i, seed, 1801) * size);
            Color flower = flowerColors[Mathf.FloorToInt(Hash01(i, seed, 1901) * flowerColors.Length) % flowerColors.Length];

            BlendPixel(texture, x, y, flower, 0.95f);
            BlendPixel(texture, x - 1, y, flower, 0.75f);
            BlendPixel(texture, x + 1, y, flower, 0.75f);
            BlendPixel(texture, x, y - 1, flower, 0.75f);
            BlendPixel(texture, x, y + 1, flower, 0.75f);
        }
    }

    private static void DrawCircle(Texture2D texture, int centerX, int centerY, int radius, Color color, float alpha)
    {
        int radiusSquared = radius * radius;

        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y <= radiusSquared)
                {
                    BlendPixel(texture, centerX + x, centerY + y, color, alpha);
                }
            }
        }
    }

    private static void BlendPixel(Texture2D texture, int x, int y, Color color, float alpha)
    {
        if (x < 0 || y < 0 || x >= texture.width || y >= texture.height)
        {
            return;
        }

        Color current = texture.GetPixel(x, y);
        texture.SetPixel(x, y, Color.Lerp(current, color, Mathf.Clamp01(alpha)));
    }

    private float Hash01(int x, int y, int salt)
    {
        unchecked
        {
            uint hash = (uint)(x * 374761393 + y * 668265263 + salt * 1442695041 + seed * 1597334677);
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            hash ^= hash >> 16;
            return (hash & 0x00FFFFFF) / 16777216f;
        }
    }

    private static Color Mix(Color left, Color right, float value)
    {
        return Color.Lerp(left, right, Mathf.Clamp01(value));
    }

    private void ClearRuntimeTiles()
    {
        foreach (Tile tile in runtimeTiles.Values)
        {
            if (tile == null)
            {
                continue;
            }

            Sprite sprite = tile.sprite;
            Texture2D texture = sprite != null ? sprite.texture : null;

            DestroyRuntimeObject(tile);
            DestroyRuntimeObject(sprite);
            DestroyRuntimeObject(texture);
        }

        runtimeTiles.Clear();
    }

    private static void DestroyRuntimeObject(Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }

    private static T FindExisting<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }
}
