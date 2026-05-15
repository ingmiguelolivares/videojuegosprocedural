using Match3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public class GemHunterProceduralMenuController : MonoBehaviour
{
    [SerializeField] private string levelJsonResourcePath = "GemHunterProceduralLevels";
    [SerializeField] private string proceduralLevelSceneName = "GemHunterProceduralLevel";
    [SerializeField] private string menuTitle = "Gem Hunter Procedural";
    [SerializeField] private Font uiFont;

    private GemHunterProceduralLevelDefinition[] levels;

    public void Configure(string jsonResourcePath, string levelSceneName, string title)
    {
        levelJsonResourcePath = jsonResourcePath;
        proceduralLevelSceneName = levelSceneName;
        menuTitle = title;
    }

    private void Start()
    {
        EnsureGameManager();
        GameManager.Instance?.MainMenuOpened();
        ConfigureCamera();
        EnsureEventSystem();

        levels = LoadLevels();
        CreateCanvas();
    }

    private void ConfigureCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(16, 28, 39, 255);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.transform.rotation = Quaternion.identity;
    }

    private GemHunterProceduralLevelDefinition[] LoadLevels()
    {
        TextAsset jsonAsset = Resources.Load<TextAsset>(levelJsonResourcePath);
        if (jsonAsset == null)
        {
            Debug.LogError($"GemHunter procedural level JSON not found in Resources: {levelJsonResourcePath}", this);
            return new GemHunterProceduralLevelDefinition[0];
        }

        GemHunterProceduralLevelCollection collection = JsonUtility.FromJson<GemHunterProceduralLevelCollection>(jsonAsset.text);
        if (collection == null || collection.levels == null)
        {
            Debug.LogError($"GemHunter procedural level JSON has an invalid format: {levelJsonResourcePath}", this);
            return new GemHunterProceduralLevelDefinition[0];
        }

        return collection.levels;
    }

    private void CreateCanvas()
    {
        if (GameObject.Find("GemHunter Procedural Level Canvas") != null)
        {
            return;
        }

        Font resolvedFont = ResolveFont();

        GameObject canvasObject = new GameObject("GemHunter Procedural Level Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform background = CreatePanel(canvasObject.transform, "Background", new Color32(16, 28, 39, 255));
        StretchToFill(background);

        RectTransform panel = CreatePanel(canvasObject.transform, "Level Panel", new Color32(26, 43, 55, 236));
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(720f, 680f);
        panel.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 40, 46);
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        Text title = CreateText(panel, "Title", menuTitle, resolvedFont, 42, FontStyle.Bold);
        title.color = new Color32(245, 244, 225, 255);
        AddLayoutElement(title.gameObject, 0f, 84f);

        foreach (GemHunterProceduralLevelDefinition level in levels)
        {
            GemHunterProceduralLevelDefinition targetLevel = level;
            CreateLevelButton(panel, targetLevel, resolvedFont);
        }
    }

    private void CreateLevelButton(RectTransform parent, GemHunterProceduralLevelDefinition level, Font font)
    {
        string label = string.IsNullOrWhiteSpace(level.displayName) ? level.id : level.displayName;

        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color32(70, 163, 72, 255);

        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(70, 163, 72, 255);
        colors.highlightedColor = new Color32(85, 185, 88, 255);
        colors.pressedColor = new Color32(55, 130, 58, 255);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(() => LoadLevel(level));

        AddLayoutElement(buttonObject, 0f, 86f);

        Text text = CreateText(buttonObject.GetComponent<RectTransform>(), "Label", label, font, 28, FontStyle.Bold);
        text.color = Color.white;
        StretchToFill(text.rectTransform);
    }

    private void LoadLevel(GemHunterProceduralLevelDefinition level)
    {
        GemHunterProceduralLevelRuntime.Select(level, SceneManager.GetActiveScene().name);
        SceneManager.LoadScene(proceduralLevelSceneName, LoadSceneMode.Single);
    }

    private RectTransform CreatePanel(Transform parent, string panelName, Color color)
    {
        GameObject panelObject = new GameObject(panelName);
        panelObject.transform.SetParent(parent, false);

        Image image = panelObject.AddComponent<Image>();
        image.color = color;

        return panelObject.GetComponent<RectTransform>();
    }

    private Text CreateText(RectTransform parent, string objectName, string value, Font font, int fontSize, FontStyle style)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.text = value;
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }

    private Font ResolveFont()
    {
        if (uiFont != null)
        {
            return uiFont;
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return font;
    }

    private static void AddLayoutElement(GameObject target, float preferredWidth, float preferredHeight)
    {
        LayoutElement layoutElement = target.AddComponent<LayoutElement>();
        if (preferredWidth > 0f)
        {
            layoutElement.minWidth = preferredWidth;
            layoutElement.preferredWidth = preferredWidth;
        }

        layoutElement.minHeight = preferredHeight;
        layoutElement.preferredHeight = preferredHeight;
    }

    private static void StretchToFill(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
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

    private static void EnsureEventSystem()
    {
        if (FindExisting<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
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
