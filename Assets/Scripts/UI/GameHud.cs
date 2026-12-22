// =============================================================================
// GameHud.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Real Persian HUD that replaces the temporary English OnGUI clock panel.
//   Shows Solar Hijri date, clock, day number and speed buttons.
//   وظیفه: نوار بالای بازی — تاریخ شمسی، ساعت، روز و دکمههای سرعت.
//
// HOW IT WORKS
//   - Subscribes to TimeManager events (OnHourPassed / OnDayPassed /
//     OnSpeedChanged) and refreshes only when needed (no per-frame Find).
//   - All labels are RTLTextMeshPro with Vazirmatn font (built by editor tool).
//   - Speed buttons map to TimeManager.SetSpeed(0..3) = Pause/1x/2x/5x.
//
// DEPENDENCIES
//   - EasternStar.Core.TimeManager (on "GameManagers").
//   - EasternStar.Core.PersianCalendarUtil for date/digits.
//   - RTLTMPro.RTLTextMeshPro labels, UnityEngine.UI.Button.
//
// WHERE TO EDIT
//   - Label layout / colors: the "GameHud" object in the scene.
//   - Date format: PersianCalendarUtil.FormatDate() / FormatTime().
// =============================================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using EasternStar.Core;

namespace EasternStar.UI
{
    public class GameHud : MonoBehaviour
    {
        [Header("Texts")]
        [SerializeField] private RTLTextMeshPro dateText;
        [SerializeField] private RTLTextMeshPro clockText;
        [SerializeField] private RTLTextMeshPro dayText;

        [Header("Speed buttons (index 0=Pause, 1=1x, 2=2x, 3=5x)")]
        [SerializeField] private Button[] speedButtons;

        [Header("Style")]
        [SerializeField] private Color activeColor = new Color(0.14f, 0.45f, 0.39f, 1f);
        [SerializeField] private Color inactiveColor = new Color(0.12f, 0.19f, 0.24f, 1f);

        private TimeManager time;
        private Image[] buttonImages;

        private void Awake()
        {
            time = TimeManager.Instance;
            CacheButtonImages();
            WireButtons();
        }

        private void Start()
        {
            if (time == null) time = TimeManager.Instance;
            if (time != null)
            {
                time.OnHourPassed += Refresh;
                time.OnDayPassed += Refresh;
                time.OnSpeedChanged += OnSpeedChanged;
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (time == null) return;
            time.OnHourPassed -= Refresh;
            time.OnDayPassed -= Refresh;
            time.OnSpeedChanged -= OnSpeedChanged;
        }

        /// <summary>Refresh all labels and the speed button highlight.</summary>
        public void Refresh()
        {
            if (time == null) time = TimeManager.Instance;
            if (time == null) return;

            System.DateTime now = time.CurrentDate;
            if (dateText != null) dateText.text = PersianCalendarUtil.FormatDate(now);
            if (clockText != null) clockText.text = PersianCalendarUtil.FormatTime(now);
            if (dayText != null) dayText.text = PersianCalendarUtil.FormatDay(time.DayNumber);

            OnSpeedChanged(time.SpeedIndex);
        }

        private void OnSpeedChanged(int index)
        {
            if (buttonImages == null) return;
            for (int i = 0; i < buttonImages.Length; i++)
                if (buttonImages[i] != null)
                    buttonImages[i].color = i == index ? activeColor : inactiveColor;
        }

        private void CacheButtonImages()
        {
            if (speedButtons == null) return;
            buttonImages = new Image[speedButtons.Length];
            for (int i = 0; i < speedButtons.Length; i++)
                buttonImages[i] = speedButtons[i] != null ? speedButtons[i].GetComponent<Image>() : null;
        }

        private void WireButtons()
        {
            if (speedButtons == null) return;
            for (int i = 0; i < speedButtons.Length; i++)
            {
                if (speedButtons[i] == null) continue;
                int index = i;
                speedButtons[i].onClick.AddListener(() => SetSpeed(index));
            }
        }

        private void SetSpeed(int index)
        {
            if (time == null) time = TimeManager.Instance;
            if (time != null) time.SetSpeed(index);
        }
    }
}
