// =============================================================================
// ProvinceView.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Attached to each of Iran's province objects on the map. Stores the
//   province's identity and handles its color (normal / selected).
//   وظیفه: نگه‌داشتن اسم و شماره استان و تغییر رنگ آن (عادی / انتخاب‌شده).
//
// CREATED BY
//   The editor tool "Eastern Star > Build Map" adds this component and fills
//   index, provinceName and baseColor automatically.
//
// HOW COLOR WORKS
//   Color is applied with a MaterialPropertyBlock, so all provinces share one
//   material (good for mobile performance). [ExecuteAlways] makes the color
//   visible in the Scene view even when the game is not playing.
//
// WHERE TO EDIT
//   - Colors: change baseColor / selectedColor in the Inspector on a province
//     (or change the palette in MapBuilder.cs for all provinces).
//     (رنگ‌ها از Inspector قابل تغییرند)
// =============================================================================

using UnityEngine;

namespace EasternStar.Map
{
    [ExecuteAlways]
    public class ProvinceView : MonoBehaviour
    {
        [Tooltip("Zero-based province index (0..30).")]
        public int index;

        [Tooltip("Province name from the GeoJSON data (English shapeName, stable key).")]
        public string provinceName;

        /// <summary>Persian name looked up from ProvinceCatalog by provinceName.</summary>
        public string PersianName => ProvinceCatalog.Get(provinceName);

        [Tooltip("Normal fill color.")]
        public Color baseColor = Color.gray;

        [Tooltip("Fill color while this province is selected.")]
        public Color selectedColor = new Color(1f, 0.75f, 0.2f);

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propertyBlock;
        private bool isSelected;

        private void OnEnable()
        {
            ApplyColor();
        }

        /// <summary>Switch between the selected and normal color.</summary>
        public void SetSelected(bool value)
        {
            isSelected = value;
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) return;

            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            propertyBlock.SetColor("_Color", isSelected ? selectedColor : baseColor);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}