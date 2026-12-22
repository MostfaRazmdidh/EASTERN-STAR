// =============================================================================
// ProvinceCatalog.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Static English → Persian name table for Iran's 31 provinces.
//   وظیفه: جدول نام انگلیسی → فارسی استانهای ایران (۳۱ استان).
//
// HOW IT WORKS
//   - Key = the `shapeName` from iran_provinces.geojson (English, stable).
//   - `shapeISO` is NOT used because Tehran has null there (see MapBuilder).
//   - ProvinceView asks this table at runtime for its PersianName, so
//     re-running "Eastern Star > Build Map" never loses the translation.
//   - Validate() logs any missing or extra names after a map rebuild.
//
// DEPENDENCIES
//   None. Pure C# data + UnityEngine.Debug for validation logs.
//
// WHERE TO EDIT
//   - Add / fix a translation: the PersianNames dictionary below.
//   - Later: move the table into a ScriptableObject if per-province data grows
//     (budget, damage, alert). Key must stay `shapeName`.
// =============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace EasternStar.Map
{
    public static class ProvinceCatalog
    {
        private static readonly Dictionary<string, string> PersianNames = new Dictionary<string, string>
        {
            { "Alborz", "البرز" },
            { "Ardabil", "اردبیل" },
            { "Bushehr", "بوشهر" },
            { "Chaharmahal and Bakhtiari", "چهارمحال و بختیاری" },
            { "East Azerbaijan", "آذربایجان شرقی" },
            { "Fars", "فارس" },
            { "Gilan", "گیلان" },
            { "Golestan", "گلستان" },
            { "Hamadan", "همدان" },
            { "Hormozgan", "هرمزگان" },
            { "Ilam", "ایلام" },
            { "Isfahan", "اصفهان" },
            { "Kerman", "کرمان" },
            { "Kermanshah", "کرمانشاه" },
            { "Khuzestan", "خوزستان" },
            { "Kohgiluyeh and Boyer-Ahmad", "کهگیلویه و بویراحمد" },
            { "Kurdistan", "کردستان" },
            { "Lorestan", "لرستان" },
            { "Markazi", "مرکزی" },
            { "Mazandaran", "مازندران" },
            { "North Khorasan", "خراسان شمالی" },
            { "Qazvin", "قزوین" },
            { "Qom", "قم" },
            { "Razavi Khorasan", "خراسان رضوی" },
            { "Semnan", "سمنان" },
            { "Sistan and Baluchestan", "سیستان و بلوچستان" },
            { "South Khorasan", "خراسان جنوبی" },
            { "Tehran", "تهران" },
            { "West Azerbaijan", "آذربایجان غربی" },
            { "Yazd", "یزد" },
            { "Zanjan", "زنجان" }
        };

        /// <summary>Persian name for a shapeName, or the English name if missing.</summary>
        public static string Get(string shapeName)
        {
            if (string.IsNullOrEmpty(shapeName)) return string.Empty;
            return PersianNames.TryGetValue(shapeName, out string persian) ? persian : shapeName;
        }

        /// <summary>
        /// Log any province names that are missing from the table (or extra).
        /// Called by MapBuilder after a rebuild so problems are visible in Console.
        /// </summary>
        public static void Validate(IEnumerable<string> shapeNames)
        {
            if (shapeNames == null) return;

            var found = new HashSet<string>();
            int count = 0;
            foreach (string name in shapeNames)
            {
                count++;
                found.Add(name);
                if (!PersianNames.ContainsKey(name))
                    Debug.LogWarning("ProvinceCatalog: no Persian name for '" + name + "'.");
            }

            foreach (string key in PersianNames.Keys)
                if (!found.Contains(key))
                    Debug.LogWarning("ProvinceCatalog: table has '" + key + "' but the map does not.");

            if (count != 31)
                Debug.LogWarning("ProvinceCatalog: expected 31 provinces, found " + count + ".");
            else
                Debug.Log("ProvinceCatalog: all 31 provinces have Persian names.");
        }
    }
}
