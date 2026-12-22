// =============================================================================
// ProvinceInfoPanel.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Real uGUI panel that replaces the temporary OnGUI province info box.
//   Shows the Persian province name when a province is selected.
//   وظیفه: پنل اطلاعات استان با نام فارسی (جایگزین OnGUI موقت).
//
// HOW IT WORKS
//   - Subscribes to WorldMapController.OnProvinceSelected.
//   - Hides itself when selection is cleared (tap on sea).
//   - Implements IPointerEnter/Exit so WorldMapController can ignore taps that
//     land on the panel (no more "select province behind the panel").
//
// DEPENDENCIES
//   - EasternStar.Map.WorldMapController / ProvinceView.
//   - RTLTMPro.RTLTextMeshPro for the Persian name.
//   - EventSystem + GraphicRaycaster on the HUD canvas.
//
// WHERE TO EDIT
//   - Layout / colors: the "ProvincePanel" object in the scene.
// =============================================================================

using UnityEngine;
using UnityEngine.EventSystems;
using RTLTMPro;
using EasternStar.Map;

namespace EasternStar.UI
{
    public class ProvinceInfoPanel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>True while the pointer is over the panel; used by the map tap handler.</summary>
        public static bool IsPointerOver { get; private set; }

        [Header("UI")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RTLTextMeshPro nameText;
        [SerializeField] private RTLTextMeshPro indexText;

        private WorldMapController map;

        private void Start()
        {
            map = WorldMapController.Instance;
            if (map != null) map.OnProvinceSelected += OnProvinceSelected;
            Show(null);
        }

        private void OnDestroy()
        {
            if (map != null) map.OnProvinceSelected -= OnProvinceSelected;
            IsPointerOver = false;
        }

        private void OnProvinceSelected(ProvinceView province)
        {
            Show(province);
        }

        private void Show(ProvinceView province)
        {
            bool visible = province != null;
            if (panelRoot != null) panelRoot.SetActive(visible);
            if (!visible) return;

            if (nameText != null) nameText.text = province.PersianName;
            if (indexText != null)
                indexText.text = "شمارهٔ استان: " + EasternStar.Core.PersianCalendarUtil.ToPersianDigits((province.index + 1).ToString());
        }

        public void OnPointerEnter(PointerEventData eventData) => IsPointerOver = true;

        public void OnPointerExit(PointerEventData eventData) => IsPointerOver = false;
    }
}
