using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class ProceduralTilemapGenerator : MonoBehaviour
{
    private enum TileKind
    {
        Sky = 0,
        Ground = 1,
        House = 2,
        Sand = 3,
        SandRocks = 4,
        BrickWall = 5
    }

    [Header("Tilemap")]
    [SerializeField] private Tilemap targetTilemap;
    [SerializeField] private bool generateOnStart = true;

    [Header("Map")]
    [SerializeField, Min(8)] private int mapWidth = 28;
    [SerializeField, Min(8)] private int mapHeight = 16;
    [SerializeField] private int seed = 42;
    [SerializeField, Range(0f, 1f)] private float houseChance = 0.18f;
    [SerializeField] private bool useSandGround = true;
    [SerializeField, Range(0f, 1f)] private float sandRockChance = 0.22f;
    [SerializeField, Range(0f, 1f)] private float brickWallChance = 0.12f;
    [SerializeField, Range(1, 4)] private int maxBrickWallHeight = 3;
    [SerializeField, Min(2)] private int minBrickWallSpacing = 5;

    [Header("Pixel Art")]
    [SerializeField] private Color[] palette = DefaultPalette;

    private static readonly Color[] DefaultPalette =
    {
        new Color32(36, 32, 28, 255),
        new Color32(245, 244, 225, 255),
        new Color32(194, 54, 49, 255),
        new Color32(70, 163, 72, 255),
        new Color32(61, 103, 185, 255),
        new Color32(236, 194, 85, 255),
        new Color32(93, 190, 224, 255),
        new Color32(132, 70, 51, 255),
        new Color32(221, 183, 104, 255),
        new Color32(189, 144, 78, 255),
        new Color32(242, 213, 142, 255),
        new Color32(112, 103, 92, 255),
        new Color32(148, 62, 46, 255),
        new Color32(94, 38, 35, 255),
        new Color32(201, 93, 62, 255),
        new Color32(92, 77, 66, 255)
    };

    private const int RequiredPaletteSize = 16;

    private readonly Dictionary<TileKind, Tile> tileCache = new Dictionary<TileKind, Tile>();

    public Tilemap TargetTilemap => targetTilemap;

    public void ApplyScenario(TiledScenarioDefinition scenario)
    {
        if (scenario == null)
        {
            Debug.LogWarning("Cannot apply a null tiled scenario.", this);
            return;
        }

        seed = scenario.seed;
        mapWidth = Mathf.Max(8, scenario.mapWidth);
        mapHeight = Mathf.Max(8, scenario.mapHeight);
        houseChance = Mathf.Clamp01(scenario.houseChance);
        useSandGround = scenario.useSandGround;
        sandRockChance = Mathf.Clamp01(scenario.sandRockChance);
        brickWallChance = Mathf.Clamp01(scenario.brickWallChance);
        maxBrickWallHeight = Mathf.Clamp(scenario.maxBrickWallHeight, 1, 4);
        minBrickWallSpacing = Mathf.Max(2, scenario.minBrickWallSpacing);
    }

    public void Generate(TiledScenarioDefinition scenario)
    {
        ApplyScenario(scenario);
        Generate();
    }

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

    [ContextMenu("Generate Tilemap")]
    public void Generate()
    {
        Tilemap tilemap = ResolveTilemap();
        if (tilemap == null)
        {
            Debug.LogError("ProceduralTilemapGenerator needs a Tilemap reference.", this);
            return;
        }

        tilemap.ClearAllTiles();
        tileCache.Clear();

        Dictionary<TileKind, Tile> tiles = CreateTiles();
        int[] surfaceHeights = BuildSurfaceHeights();
        System.Random random = new System.Random(seed);
        int lastHouseColumn = -4;
        int lastWallColumn = -minBrickWallSpacing;

        for (int x = 0; x < mapWidth; x++)
        {
            int surfaceY = surfaceHeights[x];
            int wallHeight = GetBrickWallHeight(x, surfaceY, random, lastWallColumn);
            bool placeWall = wallHeight > 0;
            bool canPlaceHouse = !placeWall && x > 1 && x < mapWidth - 2 && x - lastHouseColumn > 3;
            bool placeHouse = canPlaceHouse && random.NextDouble() < houseChance;

            if (placeWall)
            {
                lastWallColumn = x;
            }

            if (placeHouse)
            {
                lastHouseColumn = x;
            }

            for (int y = 0; y < mapHeight; y++)
            {
                TileKind kind = y <= surfaceY ? SelectGroundTile(x, y, surfaceY, random) : TileKind.Sky;

                if (placeWall && y > surfaceY && y <= surfaceY + wallHeight)
                {
                    kind = TileKind.BrickWall;
                }
                else if (placeHouse && y == surfaceY + 1)
                {
                    kind = TileKind.House;
                }

                tilemap.SetTile(new Vector3Int(x, y, 0), tiles[kind]);
            }
        }

        tilemap.CompressBounds();
        CenterTilemap(tilemap);
        ResetPlayerSpawn(tilemap);
    }

    private Tilemap ResolveTilemap()
    {
        if (targetTilemap != null)
        {
            return targetTilemap;
        }

        targetTilemap = GetComponent<Tilemap>();
        if (targetTilemap != null)
        {
            return targetTilemap;
        }

        targetTilemap = GetComponentInChildren<Tilemap>();
        return targetTilemap;
    }

    private Dictionary<TileKind, Tile> CreateTiles()
    {
        return new Dictionary<TileKind, Tile>
        {
            { TileKind.Sky, CreateTile(TileKind.Sky, "Sky Tile", SkyMatrix, Tile.ColliderType.None) },
            { TileKind.Ground, CreateTile(TileKind.Ground, "Ground Tile", GroundMatrix, Tile.ColliderType.Grid) },
            { TileKind.House, CreateTile(TileKind.House, "House Tile", HouseMatrix, Tile.ColliderType.Grid) },
            { TileKind.Sand, CreateTile(TileKind.Sand, "Sand Tile", SandMatrix, Tile.ColliderType.Grid) },
            { TileKind.SandRocks, CreateTile(TileKind.SandRocks, "Sand Rocks Tile", SandRocksMatrix, Tile.ColliderType.Grid) },
            { TileKind.BrickWall, CreateTile(TileKind.BrickWall, "Brick Wall Tile", BrickWallMatrix, Tile.ColliderType.Grid) }
        };
    }

    private Tile CreateTile(TileKind kind, string tileName, int[,] matrix, Tile.ColliderType colliderType)
    {
        if (tileCache.TryGetValue(kind, out Tile cachedTile))
        {
            return cachedTile;
        }

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = tileName;
        tile.sprite = MatrixSpriteFactory.CreateSprite(matrix, ResolvePalette(), tileName + " Sprite");
        tile.colliderType = colliderType;
        tileCache[kind] = tile;
        return tile;
    }

    private TileKind SelectGroundTile(int x, int y, int surfaceY, System.Random random)
    {
        if (!useSandGround)
        {
            return TileKind.Ground;
        }

        float depthFactor = y == surfaceY ? 1f : 0.35f;
        float noise = Mathf.PerlinNoise((x + seed) * 0.41f, (y + seed) * 0.29f);
        bool hasRocks = noise > 0.62f && random.NextDouble() < sandRockChance * depthFactor;

        return hasRocks ? TileKind.SandRocks : TileKind.Sand;
    }

    private int GetBrickWallHeight(int x, int surfaceY, System.Random random, int lastWallColumn)
    {
        bool canPlaceWall = x > 1
            && x < mapWidth - 2
            && x - lastWallColumn >= minBrickWallSpacing
            && surfaceY + 1 < mapHeight;

        if (!canPlaceWall)
        {
            return 0;
        }

        float wallNoise = Mathf.PerlinNoise((x + seed) * 0.23f, seed * 0.19f);
        if (wallNoise <= 0.54f || random.NextDouble() > brickWallChance)
        {
            return 0;
        }

        int availableHeight = Mathf.Max(1, mapHeight - surfaceY - 1);
        int clampedMaxHeight = Mathf.Min(maxBrickWallHeight, availableHeight);
        return random.Next(1, clampedMaxHeight + 1);
    }

    private Color[] ResolvePalette()
    {
        if (palette != null && palette.Length >= RequiredPaletteSize)
        {
            return palette;
        }

        return DefaultPalette;
    }

    private int[] BuildSurfaceHeights()
    {
        int[] heights = new int[mapWidth];
        int minGroundHeight = Mathf.Max(2, mapHeight / 4);
        int maxGroundHeight = Mathf.Max(minGroundHeight + 1, mapHeight / 2);

        for (int x = 0; x < mapWidth; x++)
        {
            float sample = Mathf.PerlinNoise((x + seed) * 0.18f, seed * 0.037f);
            heights[x] = Mathf.RoundToInt(Mathf.Lerp(minGroundHeight, maxGroundHeight, sample));
        }

        return heights;
    }

    private void CenterTilemap(Tilemap tilemap)
    {
        Transform gridTransform = tilemap.layoutGrid != null ? tilemap.layoutGrid.transform : tilemap.transform;
        gridTransform.position = new Vector3(-mapWidth * 0.5f, -mapHeight * 0.5f, 0f);
    }

    private static void ResetPlayerSpawn(Tilemap tilemap)
    {
        TiledProceduralCharacterController2D player = FindExisting<TiledProceduralCharacterController2D>();
        if (player != null)
        {
            player.ResetToSpawn(tilemap);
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

    private static readonly int[,] SkyMatrix = new int[16, 16]
    {
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,1,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,1,1,1,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,1,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,1,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,1,1,1,6,6},
        {6,6,6,6,6,6,1,6,6,6,6,6,1,6,6,6},
        {6,6,6,6,6,1,1,1,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,1,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6}
    };

    private static readonly int[,] GroundMatrix = new int[16, 16]
    {
        {0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0},
        {0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0},
        {3,0,0,3,0,0,3,3,0,0,3,3,3,0,0,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3},
        {3,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3}
    };

    private static readonly int[,] HouseMatrix = new int[16, 16]
    {
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,1,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,1,1,1,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,1,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,0,0,0,0,6,6,1,6,6,6},
        {6,6,6,6,6,0,2,2,2,2,0,1,1,1,6,6},
        {6,6,6,6,0,2,2,2,2,2,2,0,1,6,6,6},
        {6,6,6,0,2,2,2,2,2,2,2,2,0,6,6,6},
        {6,6,0,2,2,2,2,2,2,2,2,2,2,0,6,6},
        {6,6,0,0,5,5,5,5,5,5,5,5,0,0,6,6},
        {6,6,6,0,5,5,5,5,5,5,5,5,0,6,6,6},
        {6,6,6,0,5,5,5,7,7,5,5,5,0,6,6,6},
        {6,6,6,0,5,5,5,7,7,5,5,5,0,6,6,6},
        {6,6,6,0,5,5,5,7,7,5,5,5,0,6,6,6}
    };

    private static readonly int[,] SandMatrix = new int[16, 16]
    {
        {8,8,8,8,8,8,8,8,8,8,8,8,8,8,8,8},
        {8,8,8,10,8,8,8,8,9,8,8,8,8,8,10,8},
        {8,9,8,8,8,8,10,8,8,8,8,9,8,8,8,8},
        {8,8,8,8,9,8,8,8,8,10,8,8,8,8,8,8},
        {8,8,10,8,8,8,8,9,8,8,8,8,10,8,8,9},
        {8,8,8,8,8,10,8,8,8,8,9,8,8,8,8,8},
        {8,9,8,8,8,8,8,8,10,8,8,8,8,9,8,8},
        {8,8,8,10,8,8,9,8,8,8,8,10,8,8,8,8},
        {8,8,8,8,8,8,8,8,9,8,8,8,8,10,8,8},
        {8,10,8,8,9,8,8,8,8,8,10,8,8,8,8,8},
        {8,8,8,8,8,8,10,8,8,9,8,8,8,8,9,8},
        {8,8,9,8,8,8,8,8,8,8,8,10,8,8,8,8},
        {8,8,8,8,10,8,8,9,8,8,8,8,8,8,10,8},
        {8,9,8,8,8,8,8,8,10,8,8,8,9,8,8,8},
        {8,8,8,10,8,9,8,8,8,8,8,8,8,8,8,9},
        {8,8,8,8,8,8,8,10,8,8,9,8,8,10,8,8}
    };

    private static readonly int[,] SandRocksMatrix = new int[16, 16]
    {
        {8,8,8,8,8,8,8,8,8,8,8,8,8,8,8,8},
        {8,8,10,8,8,8,9,8,8,8,10,8,8,8,8,8},
        {8,8,8,8,8,8,8,8,8,9,8,8,8,11,11,8},
        {8,9,8,8,10,8,8,8,8,8,8,8,11,11,11,8},
        {8,8,8,8,8,8,8,9,8,8,10,8,8,11,8,8},
        {8,8,8,11,11,8,8,8,8,8,8,8,8,8,8,9},
        {8,10,11,11,11,8,8,8,9,8,8,8,8,10,8,8},
        {8,8,8,11,8,8,8,8,8,8,8,9,8,8,8,8},
        {8,9,8,8,8,8,10,8,8,8,8,8,8,8,8,8},
        {8,8,8,8,8,8,8,8,8,11,11,8,8,9,8,8},
        {8,8,10,8,9,8,8,8,11,11,11,8,8,8,8,10},
        {8,8,8,8,8,8,8,8,8,11,8,8,10,8,8,8},
        {8,11,11,8,8,10,8,8,8,8,8,8,8,8,9,8},
        {11,11,11,8,8,8,8,9,8,8,8,10,8,8,8,8},
        {8,11,8,8,9,8,8,8,8,10,8,8,8,8,8,8},
        {8,8,8,8,8,8,10,8,8,8,8,8,9,8,8,8}
    };

    private static readonly int[,] BrickWallMatrix = new int[16, 16]
    {
        {15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15},
        {15,14,14,12,12,12,13,15,14,14,12,12,12,13,13,15},
        {15,12,12,12,12,12,13,15,12,12,12,12,12,13,13,15},
        {15,12,12,12,12,13,13,15,12,12,12,12,13,13,13,15},
        {15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15},
        {15,14,12,13,15,14,14,12,12,12,13,15,14,12,13,15},
        {15,12,12,13,15,12,12,12,12,12,13,15,12,12,13,15},
        {15,12,13,13,15,12,12,12,12,13,13,15,12,13,13,15},
        {15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15},
        {15,14,14,12,12,12,13,15,14,14,12,12,12,13,13,15},
        {15,12,12,12,12,12,13,15,12,12,12,12,12,13,13,15},
        {15,12,12,12,12,13,13,15,12,12,12,12,13,13,13,15},
        {15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15},
        {15,14,12,13,15,14,14,12,12,12,13,15,14,12,13,15},
        {15,12,12,13,15,12,12,12,12,12,13,15,12,12,13,15},
        {15,13,13,13,15,13,13,13,13,13,13,15,13,13,13,15}
    };
}
