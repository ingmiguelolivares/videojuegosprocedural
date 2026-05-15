using System.Collections.Generic;
using Match3;
using UnityEngine;
using UnityEngine.Tilemaps;

[DefaultExecutionOrder(-12000)]
[DisallowMultipleComponent]
public class GemHunterProceduralLevelBuilder : MonoBehaviour
{
    [SerializeField] private string levelJsonResourcePath = "GemHunterProceduralLevels";

    [Header("Scene References")]
    [SerializeField] private Board board;
    [SerializeField] private LevelData levelData;
    [SerializeField] private Tilemap boardTilemap;
    [SerializeField] private Tilemap logicTilemap;
    [SerializeField] private Tilemap frameTilemap;

    [Header("Gem Hunter Tiles")]
    [SerializeField] private TileBase boardTile;
    [SerializeField] private TileBase frameTile;
    [SerializeField] private TileBase randomGemTile;
    [SerializeField] private TileBase spawnerTile;
    [SerializeField] private TileBase crateTile;
    [SerializeField] private TileBase blockerTile;

    private void Awake()
    {
        EnsureGameManager();
        ResolveReferences();

        GemHunterProceduralLevelDefinition level = GemHunterProceduralLevelRuntime.SelectedLevel ?? LoadFirstLevel();
        if (level == null)
        {
            Debug.LogError("No GemHunter procedural level could be loaded.", this);
            return;
        }

        Generate(level);
    }

    private void ResolveReferences()
    {
        if (board == null)
        {
            board = FindExisting<Board>();
        }

        if (levelData == null)
        {
            levelData = FindExisting<LevelData>();
        }

        if (board == null)
        {
            return;
        }

        Tilemap[] tilemaps = board.GetComponentsInChildren<Tilemap>(true);
        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap.name == "Tilemap" && boardTilemap == null)
            {
                boardTilemap = tilemap;
            }
            else if (tilemap.name == "Logic" && logicTilemap == null)
            {
                logicTilemap = tilemap;
            }
            else if (tilemap.name == "Tilemap_Frame" && frameTilemap == null)
            {
                frameTilemap = tilemap;
            }
        }
    }

    private GemHunterProceduralLevelDefinition LoadFirstLevel()
    {
        TextAsset jsonAsset = Resources.Load<TextAsset>(levelJsonResourcePath);
        if (jsonAsset == null)
        {
            Debug.LogError($"GemHunter procedural level JSON not found in Resources: {levelJsonResourcePath}", this);
            return null;
        }

        GemHunterProceduralLevelCollection collection = JsonUtility.FromJson<GemHunterProceduralLevelCollection>(jsonAsset.text);
        if (collection == null || collection.levels == null || collection.levels.Length == 0)
        {
            Debug.LogError($"GemHunter procedural level JSON has no levels: {levelJsonResourcePath}", this);
            return null;
        }

        return collection.levels[0];
    }

    private void Generate(GemHunterProceduralLevelDefinition level)
    {
        if (board == null || levelData == null || boardTilemap == null || logicTilemap == null)
        {
            Debug.LogError("GemHunter procedural generation is missing scene references.", this);
            return;
        }

        ClearBoardState();

        bool fixedMatrix = HasFixedMatrix(level);
        if (!fixedMatrix)
        {
            Random.InitState(level.seed);
        }

        int width = fixedMatrix ? GetMatrixWidth(level.boardRows) : Mathf.Clamp(level.width, 5, 12);
        int height = fixedMatrix ? Mathf.Clamp(level.boardRows.Length, 5, 12) : Mathf.Clamp(level.height, 5, 12);
        int xMin = -width / 2;
        int yMin = -height / 2;

        HashSet<Vector3Int> playableCells = BuildPlayableCells(level, width, height, xMin, yMin);
        PaintPlayableCells(playableCells, level, xMin, yMin, width, height);
        PaintSpawners(playableCells);
        PaintFrame(playableCells);
        ApplyLevelData(level);

        boardTilemap.RefreshAllTiles();
        logicTilemap.RefreshAllTiles();
        frameTilemap?.RefreshAllTiles();
    }

    private void ClearBoardState()
    {
        foreach (BoardCell content in board.CellContent.Values)
        {
            if (content.ContainingGem != null)
            {
                DestroyRuntimeObject(content.ContainingGem.gameObject);
            }

            if (content.IncomingGem != null)
            {
                DestroyRuntimeObject(content.IncomingGem.gameObject);
            }

            if (content.Obstacle != null)
            {
                DestroyRuntimeObject(content.Obstacle.gameObject);
            }
        }

        board.CellContent.Clear();
        board.SpawnerPosition.Clear();

        boardTilemap.ClearAllTiles();
        logicTilemap.ClearAllTiles();
        frameTilemap?.ClearAllTiles();
    }

    private HashSet<Vector3Int> BuildPlayableCells(GemHunterProceduralLevelDefinition level, int width, int height, int xMin, int yMin)
    {
        HashSet<Vector3Int> cells = new HashSet<Vector3Int>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector3Int cell = new Vector3Int(xMin + x, yMin + y, 0);
                bool playable = HasFixedMatrix(level)
                    ? IsMatrixPlayable(level.boardRows, x, y, height)
                    : IsPlayable(level, x, y, width, height);

                if (playable)
                {
                    cells.Add(cell);
                }
            }
        }

        if (!HasFixedMatrix(level) && cells.Count < width * height * 0.55f)
        {
            cells.Clear();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    cells.Add(new Vector3Int(xMin + x, yMin + y, 0));
                }
            }
        }

        return cells;
    }

    private bool IsPlayable(GemHunterProceduralLevelDefinition level, int x, int y, int width, int height)
    {
        string shape = string.IsNullOrWhiteSpace(level.shape) ? "rectangle" : level.shape.ToLowerInvariant();
        float centeredX = Mathf.Abs(x - (width - 1) * 0.5f);
        float centeredY = Mathf.Abs(y - (height - 1) * 0.5f);
        float normalizedX = centeredX / Mathf.Max(1f, width * 0.5f);
        float normalizedY = centeredY / Mathf.Max(1f, height * 0.5f);

        bool playable = true;
        if (shape == "diamond")
        {
            playable = normalizedX + normalizedY < 1.35f;
        }
        else if (shape == "cavern")
        {
            playable = Mathf.PerlinNoise((x + level.seed) * 0.21f, (y - level.seed) * 0.21f) > 0.18f;
        }
        else if (shape == "hourglass")
        {
            playable = centeredX < width * (0.22f + normalizedY * 0.42f);
        }
        else if (shape == "islands")
        {
            float islandNoise = Mathf.PerlinNoise((x + level.seed) * 0.28f, (y + level.seed) * 0.28f);
            playable = islandNoise > 0.25f || centeredX + centeredY < Mathf.Min(width, height) * 0.35f;
        }

        if (!playable)
        {
            return false;
        }

        bool isOuterColumn = x == 0 || x == width - 1;
        bool isOuterRow = y == 0 || y == height - 1;
        if (!isOuterColumn && !isOuterRow && level.holeChance > 0f)
        {
            float holeNoise = Hash01(x, y, level.seed + 71);
            if (holeNoise < level.holeChance)
            {
                return false;
            }
        }

        return true;
    }

    private void PaintPlayableCells(HashSet<Vector3Int> playableCells, GemHunterProceduralLevelDefinition level, int xMin, int yMin, int width, int height)
    {
        bool fixedMatrix = HasFixedMatrix(level);

        foreach (Vector3Int cell in playableCells)
        {
            boardTilemap.SetTile(cell, boardTile);
            Board.RegisterCell(cell);

            TileBase logicTile = randomGemTile;
            if (fixedMatrix)
            {
                int localX = cell.x - xMin;
                int localY = cell.y - yMin;
                char marker = GetMatrixChar(level.logicRows, localX, localY, height, '\0');
                if (marker == '\0' || marker == '.' || marker == ' ' || marker == '0')
                {
                    marker = GetMatrixChar(level.boardRows, localX, localY, height, 'G');
                }

                logicTile = ResolveMatrixLogicTile(marker);
            }
            else
            {
                float roll = Hash01(cell.x, cell.y, level.seed + 149);
                if (crateTile != null && roll < level.crateChance)
                {
                    logicTile = crateTile;
                }
                else if (blockerTile != null && roll < level.crateChance + level.blockerChance)
                {
                    logicTile = blockerTile;
                }
            }

            logicTilemap.SetTile(cell, logicTile);
        }
    }

    private TileBase ResolveMatrixLogicTile(char marker)
    {
        char normalized = char.ToUpperInvariant(marker);
        if (normalized == 'C' && crateTile != null)
        {
            return crateTile;
        }

        if ((normalized == 'B' || normalized == 'X') && blockerTile != null)
        {
            return blockerTile;
        }

        return randomGemTile;
    }

    private void PaintSpawners(HashSet<Vector3Int> playableCells)
    {
        if (spawnerTile == null)
        {
            return;
        }

        Dictionary<int, int> topByColumn = new Dictionary<int, int>();
        foreach (Vector3Int cell in playableCells)
        {
            if (!topByColumn.TryGetValue(cell.x, out int topY) || cell.y > topY)
            {
                topByColumn[cell.x] = cell.y;
            }
        }

        foreach (KeyValuePair<int, int> column in topByColumn)
        {
            Vector3Int spawnerCell = new Vector3Int(column.Key, column.Value + 1, 0);
            logicTilemap.SetTile(spawnerCell, spawnerTile);
            Board.RegisterSpawner(spawnerCell);
        }
    }

    private void PaintFrame(HashSet<Vector3Int> playableCells)
    {
        if (frameTilemap == null || frameTile == null)
        {
            return;
        }

        Vector3Int[] offsets =
        {
            new Vector3Int(-1, -1, 0),
            new Vector3Int(0, -1, 0),
            new Vector3Int(1, -1, 0),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(1, 0, 0),
            new Vector3Int(-1, 1, 0),
            new Vector3Int(0, 1, 0),
            new Vector3Int(1, 1, 0)
        };

        foreach (Vector3Int cell in playableCells)
        {
            foreach (Vector3Int offset in offsets)
            {
                Vector3Int frameCell = cell + offset;
                if (!playableCells.Contains(frameCell))
                {
                    frameTilemap.SetTile(frameCell, frameTile);
                }
            }
        }
    }

    private void ApplyLevelData(GemHunterProceduralLevelDefinition level)
    {
        levelData.LevelName = string.IsNullOrWhiteSpace(level.displayName) ? level.id : level.displayName;
        levelData.MaxMove = Mathf.Max(1, level.maxMove);
        levelData.LowMoveTrigger = Mathf.Clamp(level.lowMoveTrigger, 1, levelData.MaxMove);

        int goalCount = Mathf.Min(level.goalGemIndices != null ? level.goalGemIndices.Length : 0, level.goalCounts != null ? level.goalCounts.Length : 0);
        if (goalCount == 0)
        {
            goalCount = Mathf.Min(3, board.ExistingGems.Length);
            levelData.Goals = new LevelData.GemGoal[goalCount];
            for (int i = 0; i < goalCount; i++)
            {
                levelData.Goals[i] = new LevelData.GemGoal
                {
                    Gem = board.ExistingGems[i],
                    Count = 8
                };
            }

            return;
        }

        levelData.Goals = new LevelData.GemGoal[goalCount];
        for (int i = 0; i < goalCount; i++)
        {
            int gemIndex = Mathf.Clamp(level.goalGemIndices[i], 0, board.ExistingGems.Length - 1);
            levelData.Goals[i] = new LevelData.GemGoal
            {
                Gem = board.ExistingGems[gemIndex],
                Count = Mathf.Max(1, level.goalCounts[i])
            };
        }
    }

    private static float Hash01(int x, int y, int salt)
    {
        unchecked
        {
            uint hash = (uint)(x * 374761393 + y * 668265263 + salt * 1442695041);
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            hash ^= hash >> 16;
            return (hash & 0x00FFFFFF) / 16777216f;
        }
    }

    private static bool HasFixedMatrix(GemHunterProceduralLevelDefinition level)
    {
        return level.boardRows != null && level.boardRows.Length > 0;
    }

    private static int GetMatrixWidth(string[] rows)
    {
        int width = 0;
        foreach (string row in rows)
        {
            if (!string.IsNullOrEmpty(row))
            {
                width = Mathf.Max(width, row.Length);
            }
        }

        return Mathf.Clamp(width, 5, 12);
    }

    private static bool IsMatrixPlayable(string[] rows, int x, int y, int height)
    {
        char marker = GetMatrixChar(rows, x, y, height, '.');
        return marker != '.' && marker != ' ' && marker != '0' && marker != '-';
    }

    private static char GetMatrixChar(string[] rows, int x, int y, int height, char fallback)
    {
        if (rows == null || rows.Length == 0)
        {
            return fallback;
        }

        int rowIndex = height - 1 - y;
        if (rowIndex < 0 || rowIndex >= rows.Length)
        {
            return fallback;
        }

        string row = rows[rowIndex];
        if (string.IsNullOrEmpty(row) || x < 0 || x >= row.Length)
        {
            return fallback;
        }

        return row[x];
    }

    private static void EnsureGameManager()
    {
        if (GameManager.Instance != null)
        {
            return;
        }

        GameManager prefab = Resources.Load<GameManager>("GameManager");
        if (prefab != null)
        {
            Object.Instantiate(prefab);
        }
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
