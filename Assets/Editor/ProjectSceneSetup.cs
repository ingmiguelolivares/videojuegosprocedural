using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class ProjectSceneSetup
{
    private const string MenuScenePath = "Assets/Scenes/menu.unity";
    private const string TiledScenePath = "Assets/Scenes/Tiledprocedural.unity";
    private const string TwoDScenePath = "Assets/Scenes/2Dprocedural.unity";
    private const string TwoDStandardScenePath = "Assets/Scenes/2DproceduralStandard.unity";
    private const string GemHunterProceduralLevelScenePath = "Assets/Scenes/GemHunterProceduralLevel.unity";
    private const string ThreeDScenePath = "Assets/Scenes/3DProcedural.unity";
    private const string TopDownScenePath = "Assets/Scenes/TopDown2DProcedural.unity";

    [MenuItem("Tools/Procedural Project/Configure Scenes")]
    public static void ConfigureScenes()
    {
        ConfigureBuildSettings();
        ConfigureMenuScene();
        ConfigureGemHunterProceduralMenuScene();
        ConfigureGemHunterStandardMenuScene();
        ConfigureTiledScene();
        Configure3DScene();
        ConfigureTopDownScene();
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(TiledScenePath, true),
            new EditorBuildSettingsScene(TwoDScenePath, true),
            new EditorBuildSettingsScene(TwoDStandardScenePath, true),
            new EditorBuildSettingsScene(GemHunterProceduralLevelScenePath, true),
            new EditorBuildSettingsScene(ThreeDScenePath, true),
            new EditorBuildSettingsScene(TopDownScenePath, true)
        };
    }

    private static void ConfigureMenuScene()
    {
        EditorSceneManager.OpenScene(MenuScenePath);

        Camera camera = FindOrCreateMainCamera();
        if (camera.GetComponent<MainMenuController>() == null)
        {
            camera.gameObject.AddComponent<MainMenuController>();
        }

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
    }

    private static void ConfigureGemHunterStandardMenuScene()
    {
        EditorSceneManager.OpenScene(TwoDStandardScenePath);

        Camera camera = FindOrCreateMainCamera();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.backgroundColor = new Color32(16, 28, 39, 255);
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.transform.rotation = Quaternion.identity;

        if (camera.GetComponent<GemHunterProceduralMenuController>() == null)
        {
            camera.gameObject.AddComponent<GemHunterProceduralMenuController>();
        }

        camera.GetComponent<GemHunterProceduralMenuController>()
            .Configure("GemHunterStandardLevels", "GemHunterProceduralLevel", "Gem Hunter Standard");

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
    }

    private static void ConfigureGemHunterProceduralMenuScene()
    {
        EditorSceneManager.OpenScene(TwoDScenePath);

        Camera camera = FindOrCreateMainCamera();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.backgroundColor = new Color32(16, 28, 39, 255);
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.transform.rotation = Quaternion.identity;

        if (camera.GetComponent<GemHunterProceduralMenuController>() == null)
        {
            camera.gameObject.AddComponent<GemHunterProceduralMenuController>();
        }

        camera.GetComponent<GemHunterProceduralMenuController>()
            .Configure("GemHunterProceduralLevels", "GemHunterProceduralLevel", "Gem Hunter Procedural");

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
    }

    private static void ConfigureTopDownScene()
    {
        EditorSceneManager.OpenScene(TopDownScenePath);

        Camera camera = FindOrCreateMainCamera();
        camera.orthographic = true;
        camera.orthographicSize = 12.5f;
        camera.backgroundColor = new Color32(18, 34, 42, 255);
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.transform.rotation = Quaternion.identity;

        Tilemap tilemap = FindOrCreateTopDownTilemap();
        TopDown2DProceduralGenerator generator = FindOrCreateTopDownController().GetComponent<TopDown2DProceduralGenerator>();
        generator.SetTargetTilemap(tilemap);

        TopDown2DSceneBootstrapper bootstrapper = generator.GetComponent<TopDown2DSceneBootstrapper>();
        bootstrapper.SetReferences(generator, camera);

        TopDownScenarioSelectorUI selector = generator.GetComponent<TopDownScenarioSelectorUI>();
        selector.SetGenerator(generator);

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
    }

    private static void ConfigureTiledScene()
    {
        EditorSceneManager.OpenScene(TiledScenePath);

        Camera camera = FindOrCreateMainCamera();
        camera.orthographic = true;
        camera.orthographicSize = 8.5f;
        camera.backgroundColor = new Color32(93, 190, 224, 255);
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.transform.rotation = Quaternion.identity;

        Tilemap tilemap = FindOrCreateTilemap();
        ProceduralTilemapGenerator generator = FindOrCreateController().GetComponent<ProceduralTilemapGenerator>();
        generator.SetTargetTilemap(tilemap);

        TiledMapSceneBootstrapper bootstrapper = generator.GetComponent<TiledMapSceneBootstrapper>();
        bootstrapper.SetReferences(generator, camera);

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
    }

    private static void Configure3DScene()
    {
        EditorSceneManager.OpenScene(ThreeDScenePath);

        Camera camera = FindOrCreateMainCamera();
        camera.orthographic = false;
        camera.fieldOfView = 65f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 250f;
        camera.transform.position = new Vector3(0f, 4f, -8f);
        camera.transform.rotation = Quaternion.Euler(18f, 0f, 0f);

        Light light = Object.FindFirstObjectByType<Light>();
        if (light == null)
        {
            GameObject lightObject = new GameObject("Directional Light");
            light = lightObject.AddComponent<Light>();
        }

        light.type = LightType.Directional;
        light.intensity = 1.4f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject controller = FindOrCreate3DController();
        Procedural3DWorldGenerator generator = controller.GetComponent<Procedural3DWorldGenerator>();
        Procedural3DScenarioSelectorUI selector = controller.GetComponent<Procedural3DScenarioSelectorUI>();
        selector.SetGenerator(generator);

        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/StarterAssets/FirstPersonController/Prefabs/PlayerCapsule.prefab");
        generator.SetStarterAssetsPlayerPrefab(playerPrefab);

        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        EditorSceneManager.SaveScene(camera.gameObject.scene);
    }

    private static GameObject FindOrCreateController()
    {
        GameObject controller = GameObject.Find("TiledProceduralController");
        if (controller == null)
        {
            controller = new GameObject("TiledProceduralController");
        }

        if (controller.GetComponent<ProceduralTilemapGenerator>() == null)
        {
            controller.AddComponent<ProceduralTilemapGenerator>();
        }

        if (controller.GetComponent<TiledMapSceneBootstrapper>() == null)
        {
            controller.AddComponent<TiledMapSceneBootstrapper>();
        }

        return controller;
    }

    private static GameObject FindOrCreateTopDownController()
    {
        GameObject controller = GameObject.Find("TopDown2DProceduralController");
        if (controller == null)
        {
            controller = new GameObject("TopDown2DProceduralController");
        }

        if (controller.GetComponent<TopDown2DProceduralGenerator>() == null)
        {
            controller.AddComponent<TopDown2DProceduralGenerator>();
        }

        if (controller.GetComponent<TopDown2DSceneBootstrapper>() == null)
        {
            controller.AddComponent<TopDown2DSceneBootstrapper>();
        }

        if (controller.GetComponent<TopDownScenarioSelectorUI>() == null)
        {
            controller.AddComponent<TopDownScenarioSelectorUI>();
        }

        return controller;
    }

    private static GameObject FindOrCreate3DController()
    {
        GameObject controller = GameObject.Find("Procedural3DController");
        if (controller == null)
        {
            controller = new GameObject("Procedural3DController");
        }

        if (controller.GetComponent<Procedural3DWorldGenerator>() == null)
        {
            controller.AddComponent<Procedural3DWorldGenerator>();
        }

        if (controller.GetComponent<Procedural3DScenarioSelectorUI>() == null)
        {
            controller.AddComponent<Procedural3DScenarioSelectorUI>();
        }

        return controller;
    }

    private static Tilemap FindOrCreateTilemap()
    {
        Tilemap tilemap = Object.FindFirstObjectByType<Tilemap>();
        if (tilemap != null)
        {
            return tilemap;
        }

        GameObject gridObject = GameObject.Find("Grid");
        if (gridObject == null)
        {
            gridObject = new GameObject("Grid");
        }

        if (gridObject.GetComponent<Grid>() == null)
        {
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
        }

        GameObject tilemapObject = new GameObject("Procedural Tilemap");
        tilemapObject.transform.SetParent(gridObject.transform, false);
        tilemap = tilemapObject.AddComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        renderer.sortOrder = TilemapRenderer.SortOrder.BottomLeft;

        return tilemap;
    }

    private static Tilemap FindOrCreateTopDownTilemap()
    {
        Tilemap tilemap = Object.FindFirstObjectByType<Tilemap>();
        if (tilemap != null)
        {
            return tilemap;
        }

        GameObject gridObject = GameObject.Find("Top-Down Grid");
        if (gridObject == null)
        {
            gridObject = new GameObject("Top-Down Grid");
        }

        if (gridObject.GetComponent<Grid>() == null)
        {
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
        }

        GameObject tilemapObject = new GameObject("Top-Down Tilemap");
        tilemapObject.transform.SetParent(gridObject.transform, false);
        tilemap = tilemapObject.AddComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        renderer.sortOrder = TilemapRenderer.SortOrder.BottomLeft;

        return tilemap;
    }

    private static Camera FindOrCreateMainCamera()
    {
        Camera camera = Camera.main;
        if (camera != null)
        {
            return camera;
        }

        GameObject cameraObject = GameObject.Find("Main Camera");
        if (cameraObject == null)
        {
            cameraObject = new GameObject("Main Camera");
        }

        if (!cameraObject.CompareTag("MainCamera"))
        {
            cameraObject.tag = "MainCamera";
        }

        camera = cameraObject.GetComponent<Camera>();
        if (camera == null)
        {
            camera = cameraObject.AddComponent<Camera>();
        }

        if (cameraObject.GetComponent<AudioListener>() == null)
        {
            cameraObject.AddComponent<AudioListener>();
        }

        return camera;
    }
}
