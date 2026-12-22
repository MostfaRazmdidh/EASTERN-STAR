// =============================================================================
// WorldMapController.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Handles province selection on the world map and shows a temporary info
//   panel for the selected province.
//   وظیفه: انتخاب استان با لمس/کلیک و نمایش پنل اطلاعات موقت.
//
// HOW IT WORKS
//   1. Listens to MapCameraController.OnTap (a tap/click that was not a drag).
//   2. Converts the tap to a world position and asks Physics2D which
//      collider is there. Each province has a PolygonCollider2D + ProvinceView.
//   3. Marks that province as selected (highlight color) and fires
//      OnProvinceSelected so other systems (military UI, events) can react.
//
// DEPENDENCIES
//   - MapCameraController on the main camera (provides OnTap).
//   - ProvinceView + PolygonCollider2D on each province object
//     (created by the editor tool: Eastern Star > Build Map).
//
// WHERE TO EDIT
//   - Panel look / text:  OnGUI() at the bottom. This is TEMPORARY; it will be
//     replaced by a real uGUI/UI Toolkit panel in a later stage.
//     (پنل فعلاً موقته و بعداً با UI واقعی جایگزین می‌شه)
//   - Selection behavior: HandleTap() and Select().
//   - Other scripts should subscribe to OnProvinceSelected instead of
//     modifying this file.
// =============================================================================

using System;
using UnityEngine;
using EasternStar.UI;

namespace EasternStar.Map
{
    public class WorldMapController : MonoBehaviour
    {
        /// <summary>Single instance for easy access from other scripts.</summary>
        public static WorldMapController Instance { get; private set; }

        /// <summary>
        /// Fired whenever the selection changes.
        /// The argument is the new province, or null when selection is cleared.
        /// </summary>
        public event Action<ProvinceView> OnProvinceSelected;

        /// <summary>Currently selected province, or null if none.</summary>
        public ProvinceView Selected { get; private set; }

        [Header("Temporary Info Panel (OnGUI)")]
        [Tooltip("Panel width as a fraction of screen width.")]
        [SerializeField, Range(0.15f, 0.6f)] private float panelWidthFraction = 0.32f;

        [Tooltip("Panel height as a fraction of screen height.")]
        [SerializeField, Range(0.1f, 0.6f)] private float panelHeightFraction = 0.28f;

        [Tooltip("Text size = screen height / this value. Smaller value = bigger text.")]
        [SerializeField] private int fontDivisor = 30;

        private Camera cam;
        private MapCameraController camCtrl;

        // Panel rectangle in GUI coordinates (origin top-left).
        // Used so a tap on the panel does not select the province behind it.
        private Rect panelRect;
        private GUIStyle boxStyle, titleStyle, textStyle;

        // ---------------------------------------------------------------------
        // Unity lifecycle
        // ---------------------------------------------------------------------

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("WorldMapController: no camera tagged MainCamera found.");
                return;
            }

            camCtrl = cam.GetComponent<MapCameraController>();
            if (camCtrl == null)
            {
                Debug.LogError("WorldMapController: MapCameraController missing on the main camera.");
                return;
            }

            camCtrl.OnTap += HandleTap;
        }

        private void OnDestroy()
        {
            if (camCtrl != null) camCtrl.OnTap -= HandleTap;
        }

        // ---------------------------------------------------------------------
        // Selection
        // ---------------------------------------------------------------------

        /// <param name="screenPos">Tap position in screen pixels (origin bottom-left).</param>
        private void HandleTap(Vector2 screenPos)
        {
            // Ignore taps that land on the real uGUI info panel (or the old temp panel).
            if (ProvinceInfoPanel.IsPointerOver) return;
            Vector2 guiPos = new Vector2(screenPos.x, Screen.height - screenPos.y);
            if (Selected != null && panelRect.Contains(guiPos)) return;

            Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);
            Collider2D hit = Physics2D.OverlapPoint(worldPos);

            // Tapping empty map (sea, other countries) clears the selection.
            ProvinceView province = hit != null ? hit.GetComponent<ProvinceView>() : null;
            Select(province);
        }

        /// <summary>Select a province, or pass null to clear the selection.</summary>
        public void Select(ProvinceView province)
        {
            if (Selected != null) Selected.SetSelected(false);
            Selected = province;
            if (province != null)
            {
                province.SetSelected(true);
                Debug.Log("Selected province: " + province.PersianName + " (" + province.provinceName + ")");
            }
            OnProvinceSelected?.Invoke(province);
        }

        // ---------------------------------------------------------------------
        // Temporary UI (replace in a later stage)
        // ---------------------------------------------------------------------

        [Tooltip("Temporary English OnGUI panel. OFF: the Persian uGUI panel is used.")]
        [SerializeField] private bool showTemporaryOnGUI = false;

        private void OnGUI()
        {
            if (!showTemporaryOnGUI) return;

            if (Selected == null)
            {
                panelRect = default; // no panel, so nothing blocks taps
                return;
            }

            int fontSize = Mathf.Max(14, Screen.height / fontDivisor);
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box);
                titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                textStyle = new GUIStyle(GUI.skin.label);
            }
            titleStyle.fontSize = fontSize + 4;
            textStyle.fontSize = fontSize;

            panelRect = new Rect(20, 20, Screen.width * panelWidthFraction, Screen.height * panelHeightFraction);
            GUI.Box(panelRect, GUIContent.none, boxStyle);

            // Inner area with 16px padding.
            GUILayout.BeginArea(new Rect(panelRect.x + 16, panelRect.y + 12, panelRect.width - 32, panelRect.height - 24));
            GUILayout.Label(Selected.provinceName, titleStyle);
            GUILayout.Label("Province #" + (Selected.index + 1), textStyle);
            GUILayout.Label("(military info arrives in stage 3)", textStyle);
            GUILayout.EndArea();
        }
    }
}