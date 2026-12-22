// =============================================================================
// MapCameraController.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Camera control for the world map: drag/one-finger pan, pinch/mouse-wheel
//   zoom (kept centered under the fingers), and tap detection that fires
//   OnTap so WorldMapController can select a province.
//   وظیفه: پن/زوم نقشه با لمس و ماوس و تشخیص «تپ» (لمس کوتاه بدون کشیدن).
//
// HOW IT WORKS
//   Every frame it reads up to two pointers (touch or mouse):
//     - one pointer that moved  -> pan (camera moves opposite to the drag)
//     - two pointers / wheel    -> zoom around the pinch center
//   A tap = pointer released with < tapMaxMovePixels movement in < tapMaxSeconds.
//   Two fingers never count as a tap.
//   The camera position is clamped inside boundsMin/boundsMax.
//
// DEPENDENCIES
//   Requires a Camera on the same object. The editor tool "Eastern Star >
//   Build Map" adds this component and fills boundsMin/boundsMax.
//
// WHERE TO EDIT
//   - Zoom limits / tap tolerance: the serialized fields below (Inspector)
//   - Pan/zoom feel:               Pan() and ZoomAt()
//   - Input backend:               ReadPointers() handles both input systems
//     (#if ENABLE_INPUT_SYSTEM / ENABLE_LEGACY_INPUT_MANAGER).
// =============================================================================

using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EasternStar.Map
{
    [RequireComponent(typeof(Camera))]
    public class MapCameraController : MonoBehaviour
    {
        public event Action<Vector2> OnTap;

        [Header("Zoom")]
        [Tooltip("Closest zoom (smaller = closer).")]
        public float minSize = 3f;

        [Tooltip("Farthest zoom (bigger = more map visible).")]
        public float maxSize = 24f;

        [Header("Bounds (filled by Build Map)")]
        public Vector2 boundsMin = new Vector2(20, 5);
        public Vector2 boundsMax = new Vector2(70, 50);

        [Header("Tap detection")]
        [Tooltip("Maximum finger movement in pixels for a touch to count as a tap.")]
        public float tapMaxMovePixels = 25f;

        [Tooltip("Maximum duration (seconds) for a touch to count as a tap.")]
        public float tapMaxSeconds = 0.4f;

        private Camera cam;
        private int lastCount;
        private Vector2 lastP0, lastP1, downPos;
        private float downTime, maxMove;

        private void Awake() => cam = GetComponent<Camera>();

        private void Update()
        {
            ReadPointers(out int count, out Vector2 p0, out Vector2 p1, out float scroll);

            if (Mathf.Abs(scroll) > 0.01f)
                ZoomAt(p0, scroll > 0 ? 0.88f : 1.14f);

            if (count == 1)
            {
                if (lastCount == 0)
                {
                    downPos = p0; downTime = Time.unscaledTime; maxMove = 0;
                }
                else if (lastCount == 1)
                {
                    Pan(p0 - lastP0);
                    maxMove = Mathf.Max(maxMove, (p0 - downPos).magnitude);
                }
            }
            else if (count == 2)
            {
                maxMove = float.MaxValue; // دو انگشت = هیچ‌وقت tap نیست
                if (lastCount == 2)
                {
                    float d0 = (lastP0 - lastP1).magnitude;
                    float d1 = (p0 - p1).magnitude;
                    if (d0 > 1f && d1 > 1f) ZoomAt((p0 + p1) * 0.5f, d0 / d1);
                    Pan(((p0 + p1) - (lastP0 + lastP1)) * 0.5f);
                }
            }

            if (count == 0 && lastCount == 1 &&
                maxMove < tapMaxMovePixels &&
                Time.unscaledTime - downTime < tapMaxSeconds)
            {
                OnTap?.Invoke(lastP0);
            }

            lastCount = count; lastP0 = p0; lastP1 = p1;
            ClampPosition();
        }

        private void Pan(Vector2 deltaPixels)
        {
            float worldPerPixel = 2f * cam.orthographicSize / Screen.height;
            transform.position -= new Vector3(deltaPixels.x, deltaPixels.y, 0) * worldPerPixel;
        }

        private void ZoomAt(Vector2 screenPos, float factor)
        {
            Vector3 before = cam.ScreenToWorldPoint(screenPos);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * factor, minSize, maxSize);
            Vector3 after = cam.ScreenToWorldPoint(screenPos);
            transform.position += before - after;
        }

        private void ClampPosition()
        {
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, boundsMin.x, boundsMax.x);
            p.y = Mathf.Clamp(p.y, boundsMin.y, boundsMax.y);
            transform.position = p;
        }

        // count: تعداد انگشت‌های روی صفحه (یا 1 اگر دکمه چپ موس نگه داشته شده)
        // p0: موقعیت اولین اشاره‌گر (موس همیشه معتبر است)
        private static void ReadPointers(out int count, out Vector2 p0, out Vector2 p1, out float scroll)
        {
            count = 0; p0 = default; p1 = default; scroll = 0;
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    Vector2 pos = t.position.ReadValue();
                    if (count == 0) p0 = pos; else if (count == 1) p1 = pos;
                    count++;
                }
            }
            if (count == 0)
            {
                var m = Mouse.current;
                if (m != null)
                {
                    p0 = m.position.ReadValue();
                    if (m.leftButton.isPressed) count = 1;
                    scroll = m.scroll.ReadValue().y;
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                p0 = Input.GetTouch(0).position;
                if (Input.touchCount > 1) p1 = Input.GetTouch(1).position;
                count = Input.touchCount;
            }
            else
            {
                p0 = Input.mousePosition;
                if (Input.GetMouseButton(0)) count = 1;
                scroll = Input.mouseScrollDelta.y;
            }
#endif
            count = Mathf.Min(count, 2);
        }
    }
}