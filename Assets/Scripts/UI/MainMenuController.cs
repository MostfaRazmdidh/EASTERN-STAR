// =============================================================================
// MainMenuController.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Drives the main menu overlay: Continue / New Game / Settings / Exit.
//   وظیفه: منو اصلی بازی — ادامه، بازی جدید، تنظیمات، خروج.
//
// HOW IT WORKS
//   - The menu is a uGUI Canvas placed in the Game scene (outside WorldMap, so
//     re-running Build Map never deletes it).
//   - Buttons call the four public methods below. Each method raises a C#
//     event BEFORE doing its default action, so other systems can listen.
//   - "Continue" reads the save via SaveManager; when no save exists the
//     button is disabled and a hint text is shown.
//   - "New Game" resets the clock, saves a fresh state, then closes the menu.
//   - "Settings" simply toggles a panel; its content will grow in stage 8.
//
// DEPENDENCIES
//   - EasternStar.Core.TimeManager (on "GameManagers").
//   - EasternStar.Core.SaveManager (static, no scene object needed).
//   - RTLTMPro.RTLTextMeshPro for every Persian label.
//   - UnityEngine.UI.Button / Canvas / GraphicRaycaster.
//
// WHERE TO EDIT
//   - Button labels / hint text: in the scene (RTLTextMeshPro components).
//   - What "New Game" resets: NewGame() method (add budget, relations later).
//   - Extra settings rows: SettingsPanel object in the scene.
// =============================================================================

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RTLTMPro;
using EasternStar.Core;

namespace EasternStar.UI
{
    public class MainMenuController : MonoBehaviour
    {
        // ---------------------------------------------------------------------
        // Events (other systems subscribe; never edit this file for wiring)
        // ---------------------------------------------------------------------

        public event Action OnContinueGame;
        public event Action OnNewGame;
        public event Action OnSettingsOpened;
        public event Action OnSettingsClosed;
        public event Action OnExitGame;

        // ---------------------------------------------------------------------
        // Inspector references
        // ---------------------------------------------------------------------

        [Header("Menu")]
        [Tooltip("Root object of the menu (Canvas). Disabled when play begins.")]
        [SerializeField] private GameObject menuRoot;

        [Tooltip("Shown under the Continue button; updated in Refresh().")]
        [SerializeField] private RTLTextMeshPro saveInfoText;

        [Header("Buttons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        [Header("Settings panel")]
        [Tooltip("Panel inside the menu; hidden by default.")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button settingsBackButton;

        [Header("Behaviour")]
        [Tooltip("Temporary OnGUI clock panel; hidden while the menu is open.")]
        [SerializeField] private Behaviour debugPanel;

        [Tooltip("Pause the game clock while the menu is visible. (پیشنهاد: روشن بماند)")]
        [SerializeField] private bool pauseClockWhileOpen = true;

        [Tooltip("Speed index used when a NEW game starts (1 = 1x).")]
        [SerializeField] private int newGameSpeedIndex = 1;

        /// <summary>True while the menu overlay is visible.</summary>
        public bool IsOpen => menuRoot != null && menuRoot.activeSelf;

        // ---------------------------------------------------------------------
        // Unity lifecycle
        // ---------------------------------------------------------------------

        private void Awake()
        {
            if (menuRoot == null) menuRoot = gameObject;

            Wire(continueButton, ContinueGame);
            Wire(newGameButton, NewGame);
            Wire(settingsButton, OpenSettings);
            Wire(exitButton, ExitGame);
            Wire(settingsBackButton, CloseSettings);

            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void Start()
        {
            // Game opens on the main menu; the clock is paused by TimeManager
            // (startPaused) and we also pause here in case that flag changed.
            Open();
        }

        private void OnDestroy()
        {
            Unwire(continueButton, ContinueGame);
            Unwire(newGameButton, NewGame);
            Unwire(settingsButton, OpenSettings);
            Unwire(exitButton, ExitGame);
            Unwire(settingsBackButton, CloseSettings);
        }

        // ---------------------------------------------------------------------
        // Public API (called by buttons and by other systems)
        // ---------------------------------------------------------------------

        /// <summary>Show the menu and refresh the save label.</summary>
        public void Open()
        {
            menuRoot.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (debugPanel != null) debugPanel.enabled = false;
            Refresh();

            if (pauseClockWhileOpen && TimeManager.Instance != null)
                TimeManager.Instance.SetSpeed(0);
        }

        /// <summary>Hide the menu and let the game run.</summary>
        public void Close()
        {
            menuRoot.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (debugPanel != null) debugPanel.enabled = true;
        }

        /// <summary>Continue from the last save. Falls back to New Game if missing.</summary>
        public void ContinueGame()
        {
            OnContinueGame?.Invoke();

            bool loaded = SaveManager.LoadGame();
            if (!loaded)
            {
                if (saveInfoText != null) saveInfoText.text = "ذخیرهای یافت نشد — بازی جدید شروع کنید";
                Debug.LogWarning("MainMenu: Continue pressed but no valid save was found.");
                return;
            }

            // A paused save resumes at 1x so the player is not stuck.
            TimeManager time = TimeManager.Instance;
            if (time != null && time.IsPaused) time.SetSpeed(Mathf.Max(1, newGameSpeedIndex));
            Close();
        }

        /// <summary>Start a fresh game: clear the old save, reset the clock, save, close.</summary>
        public void NewGame()
        {
            OnNewGame?.Invoke();

            SaveManager.DeleteSave();
            TimeManager time = TimeManager.Instance;
            if (time != null)
            {
                time.Restore(0d, Mathf.Clamp(newGameSpeedIndex, 1, Mathf.Max(1, time.SpeedCount - 1)));
                time.SetSpeed(Mathf.Clamp(newGameSpeedIndex, 1, Mathf.Max(1, time.SpeedCount - 1)));
            }
            SaveManager.SaveGame();
            Close();
        }

        /// <summary>Show the settings panel.</summary>
        public void OpenSettings()
        {
            OnSettingsOpened?.Invoke();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        /// <summary>Hide the settings panel.</summary>
        public void CloseSettings()
        {
            OnSettingsClosed?.Invoke();
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        /// <summary>Quit the game (stops Play mode in the Editor).</summary>
        public void ExitGame()
        {
            OnExitGame?.Invoke();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Update the save label and Continue button state.</summary>
        public void Refresh()
        {
            bool hasSave = SaveManager.HasSave();
            if (continueButton != null) continueButton.interactable = hasSave;
            if (saveInfoText != null)
                saveInfoText.text = hasSave ? SaveManager.GetSaveLabel() : "ذخیرهای یافت نشد";
        }

        // ---------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------

        private static void Wire(Button button, Action action)
        {
            if (button == null) return;
            button.onClick.AddListener(() => action());
        }

        private static void Unwire(Button button, Action action)
        {
            // Buttons are destroyed with the menu, so no manual unwire needed.
            // Kept for symmetry if the menu is ever reused across scenes.
            _ = button;
            _ = action;
        }
    }
}
