// =============================================================================
// TimeDebugUI.cs   (TEMPORARY debug UI - will be replaced by the real HUD)
// -----------------------------------------------------------------------------
// PURPOSE
//   Minimal OnGUI panel that shows the game date and gives Pause/1x/2x/5x
//   buttons, so the clock can be tested before the real Persian HUD exists.
//   وظیفه: پنل موقت برای تست ساعت بازی (Pause / 1x / 2x / 5x).
//
// WHY OnGUI
//   OnGUI cannot render Persian correctly, so all labels here are English.
//   The real HUD will use uGUI + RTLTextMeshPro and replace this file.
//   (پنل واقعی بعداً با uGUI و RTLTextMeshPro ساخته می‌شود)
//
// DEPENDENCIES
//   TimeManager on the same "GameManagers" object.
//
// WHERE TO EDIT
//   - Screen margin / width:  margin, width
//   - Button order:           must match TimeManager.speedMultipliers
// =============================================================================

using UnityEngine;

namespace EasternStar.Core
{
    public class TimeDebugUI : MonoBehaviour
    {
        [Header("Layout")]
        [Tooltip("Distance from the top-left corner in pixels.")]
        [SerializeField] private float margin = 10f;

        [Tooltip("Panel width in pixels.")]
        [SerializeField] private float width = 260f;

        [Header("Behaviour")]
        [Tooltip("Uncheck to hide this temporary panel.")]
        [SerializeField] private bool visible = true;

        private static readonly string[] Labels = { "Pause", "1x", "2x", "5x" };

        private void OnGUI()
        {
            if (!visible) return;

            TimeManager time = TimeManager.Instance;
            if (time == null) return;

            const float lineHeight = 24f;
            const float padding = 6f;

            Rect panel = new Rect(margin, margin, width, lineHeight * 3 + padding * 2);
            GUI.Box(panel, GUIContent.none);

            // Line 1: current date + hour.
            System.DateTime date = time.CurrentDate;
            GUI.Label(new Rect(panel.x + padding, panel.y + padding, width, lineHeight),
                string.Format("{0:0000}-{1:00}-{2:00}  {3:00}:00   (day {4})",
                    date.Year, date.Month, date.Day, date.Hour, time.DayNumber));

            // Line 2: speed buttons.
            float buttonWidth = (width - padding * 2) / 4f;
            float y = panel.y + padding + lineHeight;

            for (int i = 0; i < Labels.Length; i++)
            {
                Rect rect = new Rect(panel.x + padding + buttonWidth * i, y, buttonWidth, lineHeight);
                bool active = time.SpeedIndex == i;

                // Highlight the active speed without allocating a GUIStyle per frame.
                Color old = GUI.color;
                GUI.color = active ? new Color(0.6f, 1f, 0.6f) : Color.white;
                if (GUI.Button(rect, Labels[i])) time.SetSpeed(i);
                GUI.color = old;
            }

            // Line 3: hint.
            GUI.Label(new Rect(panel.x + padding, y + lineHeight, width, lineHeight),
                "(temporary clock panel)");
        }
    }
}
