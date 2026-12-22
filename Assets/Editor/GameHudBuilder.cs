// =============================================================================
// GameHudBuilder.cs   (EDITOR ONLY - lives in Assets/Editor)
// -----------------------------------------------------------------------------
// PURPOSE
//   One-click tool that builds the Persian in-game HUD (date / clock / speed)
//   and the Persian province info panel into the open scene.
//   Menu: Eastern Star > Build Persian HUD
//   وظیفه: ساخت نوار بالای فارسی و پنل اطلاعات استان در صحنه.
//
// WHAT IT CREATES
//   GameObject "GameHud" (Canvas overlay, sorting order 50)
//   ├── TopBar      date (Solar Hijri) + clock + day + 4 speed buttons
//   ├── ProvincePanel  Persian province name (hidden until selection)
//   └── Logic       GameHud + ProvinceInfoPanel components, wired
//   Also disables the temporary TimeDebugUI OnGUI panel.
//
// SAFE TO RE-RUN
//   Deletes only the old "GameHud" root. Never touches WorldMap or MainMenu.
//
// AUTO BUILD
//   Runs once on script reload if the HUD is missing, so it is added to the
//   game with no manual step. Use the menu item to rebuild later.
//
// WHERE TO EDIT
//   - Colors / anchors: Style section and BuildTopBar() / BuildProvincePanel().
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
using EasternStar.Map;
using EasternStar.UI;

public static class GameHudBuilder
{
    private const string RootName = "GameHud";
    private const string FontPath = "Assets/Art/Fonts/Vazirmatn-Regular SDF.asset";
    private const string AutoKey = "EasternStar.GameHud.AutoBuilt.v1";

    private static readonly Color BarColor = new Color(0.04f, 0.08f, 0.12f, 0.88f);
    private static readonly Color CardColor = new Color(0.06f, 0.13f, 0.17f, 0.92f);
    private static readonly Color ActiveColor = new Color(0.14f, 0.45f, 0.39f, 1f);
    private static readonly Color InactiveColor = new Color(0.12f, 0.19f, 0.24f, 1f);
    private static readonly Color TextMain = new Color(0.91f, 0.95f, 0.96f, 1f);
    private static readonly Color TextMuted = new Color(0.62f, 0.74f, 0.77f, 1f);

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
        if (GameObject.Find(RootName) != null) { SessionState.SetBool(AutoKey, true); return; }

        Build();
        SessionState.SetBool(AutoKey, true);
    }

    // ------------------------------ Entry point ------------------------------
    [MenuItem("Eastern Star/Build Persian HUD")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogError("GameHudBuilder: font asset not found at " + FontPath);
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // ---- Top bar (RTL: date on the right, speed buttons on the left)
        RectTransform bar = Rect("TopBar", root.transform,
            new Vector2(0.01f, 0.88f), new Vector2(0.99f, 0.99f), Vector2.zero, Vector2.zero);
        Image barImage = bar.gameObject.AddComponent<Image>();
        barImage.color = BarColor;
        barImage.raycastTarget = true;

        RTLTextMeshPro dateText = Text("DateText", bar, "۱۴۰۴/۱۰/۱۱", 34, TextMain,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.62f, 0.48f), new Vector2(0.90f, 0.95f), Vector2.zero, Vector2.zero, font);
        RTLTextMeshPro clockText = Text("ClockText", bar, "۰۰:۰۰", 40, TextMain,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.62f, 0.02f), new Vector2(0.90f, 0.50f), Vector2.zero, Vector2.zero, font);
        RTLTextMeshPro dayText = Text("DayText", bar, "روز ۰", 26, TextMuted,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.90f, 0.02f), new Vector2(0.99f, 0.95f), Vector2.zero, Vector2.zero, font);

        string[] labels = { "توقف", "۱×", "۲×", "۵×" };
        Button[] speedButtons = new Button[4];
        float[] xs = { 0.24f, 0.17f, 0.10f, 0.03f }; // RTL: first button on the right
        for (int i = 0; i < 4; i++)
        {
            speedButtons[i] = Button("Speed" + i, bar, labels[i], i == 0 ? InactiveColor : InactiveColor,
                TextMain, font, new Vector2(xs[i], 0.15f), new Vector2(xs[i] + 0.065f, 0.85f), 26);
        }

        // ---- Province info panel (hidden until a province is selected)
        RectTransform panel = Rect("ProvincePanel", root.transform,
            new Vector2(0.01f, 0.60f), new Vector2(0.28f, 0.87f), Vector2.zero, Vector2.zero);
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = CardColor;
        panelImage.raycastTarget = true;

        RTLTextMeshPro nameText = Text("ProvinceName", panel, "استان", 36, TextMain,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.95f), Vector2.zero, new Vector2(-16f, 0f), font);
        RTLTextMeshPro indexText = Text("ProvinceIndex", panel, "شمارهٔ استان: ۱", 22, TextMuted,
            TextAlignmentOptions.MidlineRight,
            new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.45f), Vector2.zero, new Vector2(-16f, 0f), font);
        panel.gameObject.SetActive(false);

        // ---- Components + wiring
        GameHud hud = root.AddComponent<GameHud>();
        SerializedObject hudSo = new SerializedObject(hud);
        hudSo.FindProperty("dateText").objectReferenceValue = dateText;
        hudSo.FindProperty("clockText").objectReferenceValue = clockText;
        hudSo.FindProperty("dayText").objectReferenceValue = dayText;
        hudSo.FindProperty("speedButtons").arraySize = speedButtons.Length;
        for (int i = 0; i < speedButtons.Length; i++)
            hudSo.FindProperty("speedButtons").GetArrayElementAtIndex(i).objectReferenceValue = speedButtons[i];
        hudSo.FindProperty("activeColor").colorValue = ActiveColor;
        hudSo.FindProperty("inactiveColor").colorValue = InactiveColor;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        ProvinceInfoPanel info = root.AddComponent<ProvinceInfoPanel>();
        SerializedObject infoSo = new SerializedObject(info);
        infoSo.FindProperty("panelRoot").objectReferenceValue = panel.gameObject;
        infoSo.FindProperty("nameText").objectReferenceValue = nameText;
        infoSo.FindProperty("indexText").objectReferenceValue = indexText;
        infoSo.ApplyModifiedPropertiesWithoutUndo();

        // Disable the temporary English OnGUI clock panel.
        TimeDebugUI debug = Object.FindAnyObjectByType<TimeDebugUI>();
        if (debug != null) debug.enabled = false;

        // Disable the temporary English OnGUI info panel on the map.
        WorldMapController map = Object.FindAnyObjectByType<WorldMapController>();
        if (map != null)
        {
            SerializedObject mapSo = new SerializedObject(map);
            SerializedProperty temp = mapSo.FindProperty("showTemporaryOnGUI");
            if (temp != null) { temp.boolValue = false; mapSo.ApplyModifiedPropertiesWithoutUndo(); }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("GameHudBuilder: Persian HUD + province panel built in " + scene.name + ".");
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
        text.ForceFix = true;
        text.text = value;
        return text;
    }

    private static Button Button(string name, Transform parent, string label, Color bg, Color textColor,
        TMP_FontAsset font, Vector2 anchorMin, Vector2 anchorMax, int size)
    {
        RectTransform rt = Rect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = bg;

        Button button = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        button.colors = colors;

        Text("Label", rt, label, size, textColor, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, font);
        return button;
    }
}
