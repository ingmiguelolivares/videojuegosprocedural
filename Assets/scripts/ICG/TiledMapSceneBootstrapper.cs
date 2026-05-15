using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class TiledMapSceneBootstrapper : MonoBehaviour
{
    [SerializeField] private ProceduralTilemapGenerator generator;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Color cameraBackground = new Color32(93, 190, 224, 255);

    public void SetReferences(ProceduralTilemapGenerator tilemapGenerator, Camera cameraReference)
    {
        generator = tilemapGenerator;
        sceneCamera = cameraReference;
    }

    private void Awake()
    {
        Tilemap tilemap = EnsureTilemap();
        EnsureTilemapCollider(tilemap);
        EnsureGenerator(tilemap);
        EnsurePlayer(tilemap);
        ConfigureCamera();
    }

    private Tilemap EnsureTilemap()
    {
        Tilemap tilemap = FindExisting<Tilemap>();
        if (tilemap != null)
        {
            EnsureTilemapCollider(tilemap);
            return tilemap;
        }

        GameObject gridObject = new GameObject("Grid");
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        GameObject tilemapObject = new GameObject("Procedural Tilemap");
        tilemapObject.transform.SetParent(gridObject.transform, false);

        tilemap = tilemapObject.AddComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        renderer.sortOrder = TilemapRenderer.SortOrder.BottomLeft;
        EnsureTilemapCollider(tilemap);

        return tilemap;
    }

    private void EnsureTilemapCollider(Tilemap tilemap)
    {
        if (tilemap == null)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = tilemap.GetComponent<TilemapCollider2D>();
        if (tilemapCollider == null)
        {
            tilemapCollider = tilemap.gameObject.AddComponent<TilemapCollider2D>();
        }

    }

    private void EnsureGenerator(Tilemap tilemap)
    {
        if (generator == null)
        {
            generator = FindExisting<ProceduralTilemapGenerator>();
        }

        if (generator == null)
        {
            GameObject controllerObject = new GameObject("TiledProceduralController");
            generator = controllerObject.AddComponent<ProceduralTilemapGenerator>();
        }

        generator.SetTargetTilemap(tilemap);
    }

    private void EnsurePlayer(Tilemap tilemap)
    {
        TiledProceduralCharacterController2D player = FindExisting<TiledProceduralCharacterController2D>();
        if (player == null)
        {
            GameObject playerObject = new GameObject("Procedural 2D Player");
            playerObject.AddComponent<SpriteRenderer>();
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>();
            player = playerObject.AddComponent<TiledProceduralCharacterController2D>();
        }

        player.ResetToSpawn(tilemap);
    }

    private void ConfigureCamera()
    {
        if (sceneCamera == null)
        {
            sceneCamera = Camera.main;
        }

        if (sceneCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            sceneCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }

        sceneCamera.orthographic = true;
        sceneCamera.orthographicSize = 8.5f;
        sceneCamera.backgroundColor = cameraBackground;
        sceneCamera.transform.position = new Vector3(0f, 0f, -10f);
        sceneCamera.transform.rotation = Quaternion.identity;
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
