using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class TopDown2DSceneBootstrapper : MonoBehaviour
{
    [SerializeField] private TopDown2DProceduralGenerator generator;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Color cameraBackground = new Color32(18, 34, 42, 255);

    public void SetReferences(TopDown2DProceduralGenerator proceduralGenerator, Camera cameraReference)
    {
        generator = proceduralGenerator;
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
            EnsureRenderer(tilemap.gameObject);
            EnsureTilemapCollider(tilemap);
            return tilemap;
        }

        GameObject gridObject = new GameObject("Top-Down Grid");
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        GameObject tilemapObject = new GameObject("Top-Down Tilemap");
        tilemapObject.transform.SetParent(gridObject.transform, false);

        tilemap = tilemapObject.AddComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
        EnsureRenderer(tilemapObject);
        EnsureTilemapCollider(tilemap);

        return tilemap;
    }

    private void EnsureGenerator(Tilemap tilemap)
    {
        if (generator == null)
        {
            generator = FindExisting<TopDown2DProceduralGenerator>();
        }

        if (generator == null)
        {
            GameObject controllerObject = new GameObject("TopDown2DProceduralController");
            generator = controllerObject.AddComponent<TopDown2DProceduralGenerator>();
        }

        generator.SetTargetTilemap(tilemap);
    }

    private void EnsurePlayer(Tilemap tilemap)
    {
        TopDown2DCharacterController player = FindExisting<TopDown2DCharacterController>();
        if (player == null)
        {
            GameObject playerObject = new GameObject("Top-Down 2D Player");
            playerObject.AddComponent<SpriteRenderer>();
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>();
            player = playerObject.AddComponent<TopDown2DCharacterController>();
        }

        player.ResetToPath(tilemap);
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
            cameraObject.AddComponent<AudioListener>();
        }

        sceneCamera.clearFlags = CameraClearFlags.SolidColor;
        sceneCamera.orthographic = true;
        sceneCamera.orthographicSize = 12.5f;
        sceneCamera.backgroundColor = cameraBackground;
        sceneCamera.transform.position = new Vector3(0f, 0f, -10f);
        sceneCamera.transform.rotation = Quaternion.identity;
    }

    private static void EnsureRenderer(GameObject tilemapObject)
    {
        TilemapRenderer renderer = tilemapObject.GetComponent<TilemapRenderer>();
        if (renderer == null)
        {
            renderer = tilemapObject.AddComponent<TilemapRenderer>();
        }

        renderer.sortOrder = TilemapRenderer.SortOrder.BottomLeft;
    }

    private static void EnsureTilemapCollider(Tilemap tilemap)
    {
        if (tilemap == null)
        {
            return;
        }

        if (tilemap.GetComponent<TilemapCollider2D>() == null)
        {
            tilemap.gameObject.AddComponent<TilemapCollider2D>();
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
