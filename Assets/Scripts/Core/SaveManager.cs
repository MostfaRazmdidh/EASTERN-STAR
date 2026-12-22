// =============================================================================
// SaveManager.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Minimal versioned save used by the Main Menu "Continue" button.
//   Stores ONLY the game clock right now (stage 2 will expand GameState).
//   وظیفه: ذخیرهٔ حداقلی ساعت بازی برای دکمهٔ «ادامه بازی».
//
// HOW IT WORKS
//   - JSON file at Application.persistentDataPath/eastern-star-save.json.
//   - Atomic write: write to .tmp first, then replace the real file.
//   - saveVersion allows future migration (switch on load).
//   - HasSave() lets the menu disable "Continue" when no save exists.
//
// DEPENDENCIES
//   - EasternStar.Core.TimeManager (Restore()).
//   - No UI dependency. The menu calls this class, never the reverse.
//
// WHERE TO EDIT
//   - Save data fields: SaveData class (add budget, provinces, branches later).
//   - File name / version: FileName, CurrentVersion constants.
//   - Clock behavior on load: LoadGame() calling TimeManager.Restore().
// =============================================================================

using System;
using System.IO;
using UnityEngine;

namespace EasternStar.Core
{
    public static class SaveManager
    {
        private const string FileName = "eastern-star-save.json";
        private const int CurrentVersion = 1;

        [Serializable]
        private class SaveData
        {
            public int saveVersion;
            public double totalHours;
            public int speedIndex;
            public string savedAtUtc;
        }

        private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>True when a readable save file exists.</summary>
        public static bool HasSave()
        {
            if (!File.Exists(SavePath)) return false;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                return data != null && data.saveVersion > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Save the current clock. Called by New Game and by autosave points.</summary>
        public static void SaveGame()
        {
            try
            {
                TimeManager time = TimeManager.Instance;
                var data = new SaveData
                {
                    saveVersion = CurrentVersion,
                    totalHours = time != null ? time.TotalHours : 0d,
                    speedIndex = time != null ? time.SpeedIndex : 1,
                    savedAtUtc = DateTime.UtcNow.ToString("o")
                };

                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError("SaveManager: could not write save file. " + e.Message);
            }
        }

        /// <summary>Load the save into TimeManager. Returns false when nothing valid was found.</summary>
        public static bool LoadGame()
        {
            if (!HasSave()) return false;

            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (data.saveVersion != CurrentVersion)
                {
                    // Future migration goes here: switch (data.saveVersion) { ... }
                    Debug.LogWarning("SaveManager: unsupported save version " + data.saveVersion);
                    return false;
                }

                TimeManager time = TimeManager.Instance;
                if (time != null) time.Restore(data.totalHours, data.speedIndex);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("SaveManager: could not read save file. " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Short label for the menu, e.g. "آخرین ذخیره: روز 3".
        /// Keep it Persian-only: mixing a Latin date into an RTLTextMeshPro
        /// string makes the date render in the wrong order.
        /// </summary>
        public static string GetSaveLabel()
        {
            if (!HasSave()) return "ذخیرهای یافت نشد";

            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                long day = (long)data.totalHours / 24;
                return "آخرین ذخیره: روز " + day;
            }
            catch (Exception)
            {
                return "ذخیرهٔ نامعتبر";
            }
        }

        /// <summary>Delete the save file (used by New Game).</summary>
        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError("SaveManager: could not delete save file. " + e.Message);
            }
        }
    }
}
