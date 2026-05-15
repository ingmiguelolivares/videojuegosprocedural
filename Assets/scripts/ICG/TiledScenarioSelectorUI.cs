using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public class TiledScenarioSelectorUI : MonoBehaviour
{
    [SerializeField] private ProceduralTilemapGenerator generator;
    [SerializeField] private string scenarioJsonResourcePath = "TiledScenarios";
    [SerializeField] private bool generateFirstScenarioOnStart;
    [SerializeField] private Font uiFont;

    private Text selectedScenarioText;
    private TiledScenarioDefinition[] scenarios;

    private void Start()
    {
        ResolveGenerator();
        scenarios = LoadScenarios();
        EnsureEventSystem();
        CreateCanvas();

        if (generateFirstScenarioOnStart && scenarios.Length > 0)
        {
            SelectScenario(scenarios[0]);
        }
    }

    private void ResolveGenerator()
    {
        if (generator != null)
        {
            return;
        }

        generator = GetComponent<ProceduralTilemapGenerator>();
        if (generator != null)
        {
            return;
        }

        generator = FindExisting<ProceduralTilemapGenerator>();
    }

    private TiledScenarioDefinition[] LoadScenarios()
    {
        TextAsset jsonAsset = Resources.Load<TextAsset>(scenarioJsonResourcePath);
        if (jsonAsset == null)
        {
            Debug.LogError($"Scenario JSON not found in Resources: {scenarioJsonResourcePath}", this);
            return new TiledScenarioDefinition[0];
        }

        TiledScenarioCollection collection = JsonUtility.FromJson<TiledScenarioCollection>(jsonAsset.text);
        if (collection == null || collection.scenarios == null)
        {
            Debug.LogError($"Scenario JSON has an invalid format: {scenarioJsonResourcePath}", this);
            return new TiledScenarioDefinition[0];
        }

        return collection.scenarios;
    }

    private void CreateCanvas()
    {
        if (GameObject.Find("Tiled Scenario Selector Canvas") != null)
        {
            return;
        }

        Font resolvedFont = ResolveFont();

        GameObject canvasObject = new GameObject("Tiled Scenario Selector Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform panel = CreatePanel(canvasObject.transform, "Scenario Panel", new Color32(27, 32, 39, 230));
        panel.anchorMin = new Vector2(0f, 1f);
        panel.anchorMax = new Vector2(1f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.offsetMin = new Vector2(0f, -132f);
        panel.offsetMax = Vector2.zero;

        HorizontalLayoutGroup layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 24, 24);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;

        selectedScenarioText = CreateText(panel, "Selected Scenario", "Selecciona escenario", resolvedFont, 25, FontStyle.Bold);
        selectedScenarioText.color = new Color32(245, 244, 225, 255);
        AddLayoutElement(selectedScenarioText.gameObject, 300f, 84f);

        foreach (TiledScenarioDefinition scenario in scenarios)
        {
            TiledScenarioDefinition targetScenario = scenario;
            CreateScenarioButton(panel, targetScenario, resolvedFont);
        }
    }

    private RectTransform CreatePanel(Transform parent, string panelName, Color color)
    {
        GameObject panelObject = new GameObject(panelName);
        panelObject.transform.SetParent(parent, false);

        Image image = panelObject.AddComponent<Image>();
        image.color = color;

        return panelObject.GetComponent<RectTransform>();
    }

    private void CreateScenarioButton(RectTransform parent, TiledScenarioDefinition scenario, Font font)
    {
        string label = string.IsNullOrWhiteSpace(scenario.displayName) ? scenario.id : scenario.displayName;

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
        button.onClick.AddListener(() => SelectScenario(scenario));

        AddLayoutElement(buttonObject, 250f, 84f);

        Text text = CreateText(buttonObject.GetComponent<RectTransform>(), "Label", label, font, 23, FontStyle.Bold);
        text.color = Color.white;
        StretchToFill(text.rectTransform);
    }

    private void SelectScenario(TiledScenarioDefinition scenario)
    {
        if (generator == null)
        {
            Debug.LogError("Cannot generate scenario because no ProceduralTilemapGenerator was found.", this);
            return;
        }

        generator.Generate(scenario);

        if (selectedScenarioText != null)
        {
            selectedScenarioText.text = string.IsNullOrWhiteSpace(scenario.displayName) ? scenario.id : scenario.displayName;
        }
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

    private void EnsureEventSystem()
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

    private static void AddLayoutElement(GameObject target, float preferredWidth, float preferredHeight)
    {
        LayoutElement layoutElement = target.AddComponent<LayoutElement>();
        layoutElement.minWidth = preferredWidth;
        layoutElement.preferredWidth = preferredWidth;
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

    private static T FindExisting<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }
}
