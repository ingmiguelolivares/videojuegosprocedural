using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string tiledSceneName = "Tiledprocedural";
    [SerializeField] private string twoDSceneName = "2Dprocedural";
    [SerializeField] private string twoDStandardSceneName = "2DproceduralStandard";
    [SerializeField] private string threeDSceneName = "3DProcedural";
    [SerializeField] private string topDownSceneName = "TopDown2DProcedural";
    [SerializeField] private Font menuFont;

    private void Start()
    {
        ConfigureCamera();
        EnsureEventSystem();
        CreateMenu();
    }

    private void ConfigureCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(27, 32, 39, 255);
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

    private void CreateMenu()
    {
        if (GameObject.Find("Generated Main Menu Canvas") != null)
        {
            return;
        }

        Font resolvedFont = ResolveFont();

        GameObject canvasObject = new GameObject("Generated Main Menu Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform background = CreatePanel(canvasObject.transform, "Background", new Color32(27, 32, 39, 255));
        StretchToFill(background);

        RectTransform menuPanel = CreatePanel(canvasObject.transform, "Menu Panel", new Color32(38, 45, 54, 230));
        menuPanel.anchorMin = new Vector2(0.5f, 0.5f);
        menuPanel.anchorMax = new Vector2(0.5f, 0.5f);
        menuPanel.pivot = new Vector2(0.5f, 0.5f);
        menuPanel.sizeDelta = new Vector2(620f, 720f);
        menuPanel.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup layout = menuPanel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 40, 42);
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        Text title = CreateText(menuPanel, "Title", "Videojuegos Procedural", resolvedFont, 42, FontStyle.Bold);
        title.color = new Color32(245, 244, 225, 255);
        AddLayoutElement(title.gameObject, 86f);

        CreateSceneButton(menuPanel, "Tiled Maps", tiledSceneName, resolvedFont);
        CreateSceneButton(menuPanel, "2D Procedural", twoDSceneName, resolvedFont);
        CreateSceneButton(menuPanel, "2D Standard", twoDStandardSceneName, resolvedFont);
        CreateSceneButton(menuPanel, "3D Procedural", threeDSceneName, resolvedFont);
        CreateSceneButton(menuPanel, "Top-Down 2D", topDownSceneName, resolvedFont);
    }

    private RectTransform CreatePanel(Transform parent, string panelName, Color color)
    {
        GameObject panelObject = new GameObject(panelName);
        panelObject.transform.SetParent(parent, false);

        Image image = panelObject.AddComponent<Image>();
        image.color = color;

        return panelObject.GetComponent<RectTransform>();
    }

    private void CreateSceneButton(RectTransform parent, string label, string sceneName, Font font)
    {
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

        string targetScene = sceneName;
        button.onClick.AddListener(() => SceneManager.LoadScene(targetScene));

        RectTransform rectTransform = buttonObject.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(0f, 82f);
        AddLayoutElement(buttonObject, 82f);

        Text text = CreateText(rectTransform, "Label", label, font, 28, FontStyle.Bold);
        text.color = Color.white;
        StretchToFill(text.rectTransform);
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
        if (menuFont != null)
        {
            return menuFont;
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return font;
    }

    private static void AddLayoutElement(GameObject target, float preferredHeight)
    {
        LayoutElement layoutElement = target.AddComponent<LayoutElement>();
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
