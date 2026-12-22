// =============================================================================
// MainMenuBuilder.cs   (EDITOR ONLY - lives in Assets/Editor)
// -----------------------------------------------------------------------------
// PURPOSE
//   One-click tool that builds the Persian main menu into the open scene.
//   Menu: Eastern Star > Build Main Menu
//   وظیفه: ساخت منو اصلی فارسی در صحنهٔ بازی با یک کلیک.
//
// WHAT IT CREATES
//   GameObject "MainMenu" (uGUI Canvas, overlay, sorting order 100)
//   ├── Background          full-screen dark fill
//   ├── Panel               right-side card (landscape, RTL friendly)
//   │   ├── Title / Subtitle / Divider
//   │   ├── ContinueButton + SaveInfo
//   │   ├── NewGameButton / SettingsButton / ExitButton
//   │   └── SettingsPanel   (hidden by default)
//   └── MenuLogic           MainMenuController with all references wired
//
// SAFE TO RE-RUN
//   Deletes the old "MainMenu" root and rebuilds it. It never touches WorldMap.
//
// AUTO BUILD
//   Runs once on script reload if the menu is missing, so the menu is added
//   to the game with no manual step. Use the menu item to rebuild later.
//
// WHERE TO EDIT
//   - Colors / spacing: the Style section below.
//   - Button labels: BuildPanel() text strings.
//   - Layout anchors: BuildPanel() calls.
// =============================================================================

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RTLTMPro;
using EasternStar.Core;
using EasternStar.UI;

public static class MainMenuBuilder
{
    private const string RootName = "MainMenu";
    private const string FontPath = "Assets/Art/Fonts/Vazirmatn-Regular SDF.asset";
    private const string LogoPath = "Assets/Art/Logo/ستاره شرق Space Logo.png";
    private const string BackgroundPath = "Assets/Art/UI/BG.png";
    private const string AutoKey = "EasternStar.MainMenu.AutoBuilt.v2";

    // ------------------------------ Style ------------------------------------
    private static readonly Color Sea = new Color(0.04f, 0.08f, 0.13f, 0.97f);
    private static readonly Color PanelColor = new Color(0.06f, 0.12f, 0.17f, 0.94f);
    private static readonly Color Primary = new Color(0.10f, 0.38f, 0.33f, 1f);
    private static readonly Color Secondary = new Color(0.13f, 0.21f, 0.27f, 1f);
    private static readonly Color Ghost = new Color(0.08f, 0.13f, 0.17f, 1f);
    private static readonly Color TextMain = new Color(0.91f, 0.95f, 0.96f, 1f);
    private static readonly Color TextMuted = new Color(0.58f, 0.70f, 0.73f, 1f);
    private static readonly Color Line = new Color(0.20f, 0.45f, 0.42f, 0.8f);

    // ------------------------------ Auto build --------------------------------
    [InitializeOnLoadMethod]
    private static void OnReload()
    {
        EditorApplication.delayCall += TryAutoBuild;
    }

    private static void TryAutoBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SessionState.GetBool(AutoKey, false)) return;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("SampleScene.unity")) return;

        Build();
        SessionState.SetBool(AutoKey, true);
    }

    // ------------------------------ Entry point ------------------------------
    [MenuItem("Eastern Star/Build Main Menu")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogError("MainMenuBuilder: font asset not found at " + FontPath);
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();
        TimeDebugUI debug = EnsureManagers();

        // ---- Full-screen background (blocks map clicks behind the menu)
        RectTransform bg = Rect("Background", root.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        Image bgImage = bg.gameObject.AddComponent<Image>();
        Sprite background = LoadSprite(BackgroundPath);
        if (background != null)
        {
            bgImage.sprite = background;
            bgImage.type = Image.Type.Simple;
            bgImage.preserveAspect = false; // fill the 16:9 landscape screen
            bgImage.color = Color.white;
        }
        else
        {
            bgImage.color = Sea; // fallback if BG.png is missing
        }
        bgImage.raycastTarget = true;

        // Dark overlay so the side panel and buttons stay readable over the photo.
        RectTransform shade = Rect("Shade", root.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        Image shadeImage = shade.gameObject.AddComponent<Image>();
        shadeImage.color = new Color(0.02f, 0.04f, 0.06f, 0.32f);
        shadeImage.raycastTarget = false;

        // ---- Right-hand card (RTL: most important content on the right)
        RectTransform panel = Rect("Panel", root.transform,
            new Vector2(0.60f, 0.07f), new Vector2(0.96f, 0.93f), Vector2.zero, Vector2.zero);
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = PanelColor;
        panelImage.raycastTarget = true;

        // Title: use the project's real logo when available, else fallback to text.
        Sprite logo = LoadLogoSprite();
        if (logo != null)
        {
            RectTransform logoRect = Rect("Logo", panel,
                new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);
            Image logoImage = logoRect.gameObject.AddComponent<Image>();
            logoImage.sprite = logo;
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
        }
        else
        {
            Text("Title", panel, "ستاره شرق", 72, TextMain, TextAlignmentOptions.MidlineRight,
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.98f), new Vector2(0f, 0f), new Vector2(-28f, 0f), font);
        }

        // Two separate objects: LTR English and RTL Persian must never share one
        // RTLTextMeshPro, otherwise the Persian letters are left unshaped.
        PlainText("SubtitleEn", panel, "EASTERN STAR", 24, TextMuted,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.05f, 0.73f), new Vector2(0.45f, 0.80f), new Vector2(28f, 0f), Vector2.zero, font);
        Text("SubtitleFa", panel, "استراتژی نظامی انتزاعی", 24, TextMuted,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.45f, 0.73f), new Vector2(0.95f, 0.80f), Vector2.zero, new Vector2(-28f, 0f), font);

        RectTransform divider = Rect("Divider", panel,
            new Vector2(0.05f, 0.715f), new Vector2(0.95f, 0.715f), Vector2.zero, new Vector2(0f, 2f));
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = Line;
        dividerImage.raycastTarget = false;

        Button continueButton = Button("ContinueButton", panel, "ادامه بازی", Primary, TextMain, font,
            new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.70f));
        Text("SaveInfo", panel, "ذخیرهای یافت نشد", 20, TextMuted, TextAlignmentOptions.MidlineRight,
            new Vector2(0.06f, 0.525f), new Vector2(0.94f, 0.58f), Vector2.zero, new Vector2(-28f, 0f), font);
        RTLTextMeshPro saveInfo = panel.Find("SaveInfo").GetComponent<RTLTextMeshPro>();

        Button newGameButton = Button("NewGameButton", panel, "شروع بازی جدید", Secondary, TextMain, font,
            new Vector2(0.06f, 0.41f), new Vector2(0.94f, 0.53f));
        Button settingsButton = Button("SettingsButton", panel, "تنظیمات", Secondary, TextMain, font,
            new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.36f));
        Button exitButton = Button("ExitButton", panel, "خروج", Ghost, TextMuted, font,
            new Vector2(0.06f, 0.07f), new Vector2(0.94f, 0.19f));

        Text("Footer", panel, "نسخه ۰٫۱ · فقط افقی", 18, TextMuted, TextAlignmentOptions.MidlineRight,
            new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.06f), Vector2.zero, new Vector2(-28f, 0f), font);

        // ---- Settings panel (hidden until Settings is pressed)
        RectTransform settings = Rect("SettingsPanel", root.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        Image dim = settings.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.04f, 0.06f, 0.88f);
        dim.raycastTarget = true;

        RectTransform card = Rect("Card", settings,
            new Vector2(0.34f, 0.25f), new Vector2(0.66f, 0.75f), Vector2.zero, Vector2.zero);
        Image cardImage = card.gameObject.AddComponent<Image>();
        cardImage.color = PanelColor;

        Text("SettingsTitle", card, "تنظیمات", 52, TextMain, TextAlignmentOptions.MidlineRight,
            new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f), Vector2.zero, new Vector2(-28f, 0f), font);
        Text("SettingsHint", card, "گزینهها در مرحلهٔ بعد اضافه میشود", 24, TextMuted,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.72f), Vector2.zero, new Vector2(-28f, 0f), font);
        Button backButton = Button("BackButton", card, "بازگشت", Secondary, TextMain, font,
            new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.30f));

        settings.gameObject.SetActive(false);

        // ---- Controller: wire references through SerializedObject
        MainMenuController controller = root.AddComponent<MainMenuController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("menuRoot").objectReferenceValue = root;
        so.FindProperty("saveInfoText").objectReferenceValue = saveInfo;
        so.FindProperty("continueButton").objectReferenceValue = continueButton;
        so.FindProperty("newGameButton").objectReferenceValue = newGameButton;
        so.FindProperty("settingsButton").objectReferenceValue = settingsButton;
        so.FindProperty("exitButton").objectReferenceValue = exitButton;
        so.FindProperty("settingsPanel").objectReferenceValue = settings.gameObject;
        so.FindProperty("settingsBackButton").objectReferenceValue = backButton;
        so.FindProperty("debugPanel").objectReferenceValue = debug;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MainMenuBuilder: menu built in " + scene.name + " (Persian / RTL / Vazirmatn).");
    }

    // ------------------------------ Helpers ----------------------------------

    private static RectTransform Rect(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return rt;
    }

    private static RTLTextMeshPro Text(string name, Transform parent, string value, int size, Color color,
        TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, TMP_FontAsset font)
    {
        RectTransform rt = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
        RTLTextMeshPro text = rt.gameObject.AddComponent<RTLTextMeshPro>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.Farsi = true;
        // ForceFix: RTLTMPro otherwise skips strings that start with Latin
        // (e.g. the subtitle) and leaves Persian letters disconnected.
        text.ForceFix = true;
        text.text = value;
        return text;
    }

    private static TextMeshProUGUI PlainText(string name, Transform parent, string value, int size, Color color,
        TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, TMP_FontAsset font)
    {
        RectTransform rt = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private static Button Button(string name, Transform parent, string label, Color bg, Color textColor,
        TMP_FontAsset font, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rt = Rect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = Color.white;

        Button button = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = bg;
        colors.highlightedColor = new Color(bg.r + 0.08f, bg.g + 0.08f, bg.b + 0.08f, 1f);
        colors.pressedColor = new Color(bg.r * 0.75f, bg.g * 0.75f, bg.b * 0.75f, 1f);
        colors.disabledColor = new Color(bg.r * 0.5f, bg.g * 0.5f, bg.b * 0.5f, 0.6f);
        button.colors = colors;

        Text("Label", rt, label, 38, textColor, TextAlignmentOptions.MidlineRight,
            Vector2.zero, Vector2.one, new Vector2(28f, 0f), new Vector2(-28f, 0f), font);
        return button;
    }

    private static Sprite LoadLogoSprite() => LoadSprite(LogoPath);

    private static Sprite LoadSprite(string path)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets == null) return null;
        foreach (Object asset in assets)
            if (asset is Sprite sprite) return sprite;
        return null;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    private static TimeDebugUI EnsureManagers()
    {
        GameObject managers = GameObject.Find("GameManagers");
        if (managers == null) managers = new GameObject("GameManagers");

        if (managers.GetComponent<TimeManager>() == null) managers.AddComponent<TimeManager>();
        TimeDebugUI debug = managers.GetComponent<TimeDebugUI>();
        if (debug == null) debug = managers.AddComponent<TimeDebugUI>();
        return debug;
    }
}
