// =============================================================================
// TimeManager.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   The game clock. Turns real seconds into game hours and raises events on
//   every game hour / game day so the rest of the game can react.
//   وظیفه: ساعت بازی. هر ثانیه واقعی = X ساعت بازی (پیش‌فرض ۱ ساعت).
//
// HOW IT WORKS
//   Update() adds: Time.unscaledDeltaTime * gameHoursPerRealSecond * speed
//   to totalHours. Whenever the whole-hour counter changes, OnHourPassed is
//   fired once per hour; every 24 hours OnDayPassed is fired.
//   Speed 0 means paused. The clock also stops while the app is in background.
//
// DEPENDENCIES
//   None. It lives on the "GameManagers" object in the Game scene
//   (the editor tool "Eastern Star > Build Map" creates it automatically).
//
// WHERE TO EDIT
//   - How fast time runs:      gameHoursPerRealSecond
//   - Speed buttons:           speedMultipliers (index 0 MUST stay 0 = pause)
//   - Start date of the game:  startYear / startMonth / startDay
//   - Default state on start:  startSpeedIndex / startPaused
//
// SAVE / LOAD
//   TotalHours + SpeedIndex describe the clock completely.
//   Saving: read TotalHours and SpeedIndex. Loading: call Restore().
// =============================================================================

using System;
using UnityEngine;

namespace EasternStar.Core
{
    public class TimeManager : MonoBehaviour
    {
        // ---------------------------------------------------------------------
        // Events (other systems subscribe; never edit those systems from here)
        // ---------------------------------------------------------------------

        /// <summary>Fired once for every game hour that passes.</summary>
        public event Action OnHourPassed;

        /// <summary>Fired once for every game day that passes (every 24 hours).</summary>
        public event Action OnDayPassed;

        /// <summary>Fired when the speed changes. Argument = index in speedMultipliers.</summary>
        public event Action<int> OnSpeedChanged;

        // ---------------------------------------------------------------------
        // Configuration (Inspector)
        // ---------------------------------------------------------------------

        [Header("Speed")]
        [Tooltip("How many game hours pass per real second at 1x. (پیش‌فرض: ۱ ساعت در هر ثانیه)")]
        [SerializeField, Min(0.01f)] private float gameHoursPerRealSecond = 1f;

        [Tooltip("Speed buttons. Index 0 must stay 0 (Pause), then 1x, 2x, 5x.")]
        [SerializeField] private float[] speedMultipliers = { 0f, 1f, 2f, 5f };

        [Tooltip("Speed used when the game starts (default 1 = 1x).")]
        [SerializeField] private int startSpeedIndex = 1;

        [Tooltip("Tick this to start the game paused.")]
        [SerializeField] private bool startPaused = true;

        [Header("Start Date")]
        [SerializeField] private int startYear = 2026;
        [SerializeField, Range(1, 12)] private int startMonth = 1;
        [SerializeField, Range(1, 31)] private int startDay = 1;

        [Header("Safety")]
        [Tooltip("A single frame can never advance the clock more than this many game hours " +
                 "(protects against long hitches / lag spikes).")]
        [SerializeField] private float maxHoursPerFrame = 24f;

        // ---------------------------------------------------------------------
        // Runtime state
        // ---------------------------------------------------------------------

        public static TimeManager Instance { get; private set; }

        private double totalHours;       // game hours since the start date
        private long lastWholeHour;      // last whole hour we already reported
        private DateTime startDate;
        private int speedIndex;
        private int lastRunningSpeedIndex; // last speed that was > 0, for TogglePause
        private bool appPaused;

        // ---------------------------------------------------------------------
        // Public read-only access
        // ---------------------------------------------------------------------

        /// <summary>Total game hours elapsed since the start date (save this).</summary>
        public double TotalHours => totalHours;

        /// <summary>Current speed index (0 = paused).</summary>
        public int SpeedIndex => speedIndex;

        /// <summary>Multiplier of the current speed (0 when paused).</summary>
        public float SpeedMultiplier => MultiplierAt(speedIndex);

        /// <summary>True when the game clock is not advancing.</summary>
        public bool IsPaused => SpeedMultiplier <= 0f;

        /// <summary>Full current date and hour (0..23).</summary>
        public DateTime CurrentDate => startDate.AddHours((long)totalHours);

        /// <summary>Whole days elapsed since the start date (0 on the first day).</summary>
        public long DayNumber => (long)totalHours / 24;

        /// <summary>True if the speed table is valid (used by the debug UI/tests).</summary>
        public bool HasSpeeds => speedMultipliers != null && speedMultipliers.Length > 1;

        /// <summary>Number of speed buttons (Pause, 1x, 2x, 5x -> 4).</summary>
        public int SpeedCount => speedMultipliers != null ? speedMultipliers.Length : 0;

        /// <summary>Multiplier for a speed index (safe for out-of-range values).</summary>
        public float MultiplierAt(int index)
        {
            if (speedMultipliers == null || speedMultipliers.Length == 0) return 0f;
            return speedMultipliers[Mathf.Clamp(index, 0, speedMultipliers.Length - 1)];
        }

        // ---------------------------------------------------------------------
        // Unity lifecycle
        // ---------------------------------------------------------------------

        private void Awake()
        {
            Instance = this;
            startDate = BuildStartDate();
            speedIndex = startPaused ? 0 : Mathf.Clamp(startSpeedIndex, 1, SpeedCount - 1);
            lastRunningSpeedIndex = Mathf.Clamp(startSpeedIndex, 1, Mathf.Max(1, SpeedCount - 1));
            totalHours = 0d;
            lastWholeHour = 0;
        }

        private void Update()
        {
            if (appPaused) return;

            float multiplier = SpeedMultiplier;
            if (multiplier <= 0f) return;

            // Advance the clock (never more than maxHoursPerFrame per frame).
            double delta = Time.unscaledDeltaTime * gameHoursPerRealSecond * multiplier;
            if (delta > maxHoursPerFrame) delta = maxHoursPerFrame;
            totalHours += delta;

            FireHourEvents();
        }

        private void OnApplicationPause(bool paused)
        {
            // Time stops in background; no offline progress yet.
            appPaused = paused;
        }

        // ---------------------------------------------------------------------
        // Controls
        // ---------------------------------------------------------------------

        /// <summary>Set the speed by index (0 = pause). Fires OnSpeedChanged if it changed.</summary>
        public void SetSpeed(int index)
        {
            if (!HasSpeeds) return;
            index = Mathf.Clamp(index, 0, SpeedCount - 1);
            if (index == speedIndex) return;

            speedIndex = index;
            if (index > 0) lastRunningSpeedIndex = index;
            OnSpeedChanged?.Invoke(speedIndex);
        }

        /// <summary>Pause if running, resume the previous speed if paused.</summary>
        public void TogglePause()
        {
            if (IsPaused)
            {
                SetSpeed(Mathf.Clamp(lastRunningSpeedIndex, 1, SpeedCount - 1));
            }
            else
            {
                SetSpeed(0);
            }
        }

        /// <summary>Jump to a specific date/hour (used by save/load and events).</summary>
        public void SetTime(int year, int month, int day, int hour)
        {
            DateTime target;
            try
            {
                target = new DateTime(year, month, day, Mathf.Clamp(hour, 0, 23), 0, 0);
            }
            catch (ArgumentOutOfRangeException)
            {
                Debug.LogError("TimeManager: invalid date " + year + "-" + month + "-" + day);
                return;
            }

            double hours = (target - startDate).TotalHours;
            if (hours < 0d) hours = 0d;
            totalHours = hours;
            lastWholeHour = (long)totalHours;
        }

        /// <summary>
        /// Restore the clock from a save file. Does not re-fire past events.
        /// </summary>
        public void Restore(double savedTotalHours, int savedSpeedIndex)
        {
            totalHours = savedTotalHours < 0d ? 0d : savedTotalHours;
            lastWholeHour = (long)totalHours;
            speedIndex = Mathf.Clamp(savedSpeedIndex, 0, SpeedCount - 1);
            if (speedIndex > 0) lastRunningSpeedIndex = speedIndex;
            OnSpeedChanged?.Invoke(speedIndex);
        }

        // ---------------------------------------------------------------------
        // Internals
        // ---------------------------------------------------------------------

        private void FireHourEvents()
        {
            long hourNow = (long)totalHours;
            int guard = 0;
            while (lastWholeHour < hourNow && guard++ < 200)
            {
                lastWholeHour++;
                OnHourPassed?.Invoke();
                if (lastWholeHour % 24 == 0) OnDayPassed?.Invoke();
            }
        }

        private DateTime BuildStartDate()
        {
            try
            {
                return new DateTime(startYear, startMonth, startDay);
            }
            catch (ArgumentOutOfRangeException)
            {
                Debug.LogError("TimeManager: invalid start date, falling back to 2026-01-01.");
                return new DateTime(2026, 1, 1);
            }
        }
    }
}
