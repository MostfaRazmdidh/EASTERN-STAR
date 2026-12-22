// =============================================================================
// PersianCalendarUtil.cs
// -----------------------------------------------------------------------------
// PURPOSE
//   Convert Unity DateTime (Gregorian) to Solar Hijri (Persian calendar) and
//   format numbers with Persian digits for the UI.
//   وظیفه: تبدیل تاریخ میلادی به شمسی و اعداد فارسی برای رابط کاربری.
//
// HOW IT WORKS
//   - Uses a 33-year Solar Hijri cycle. A year is leap when (year % 33) is in
//     {1,5,9,13,17,21,26,30}. Verified against Nowruz 1399..1405.
//   - Anchor: 1400/01/01 = 2021-03-21 (Gregorian). We walk year by year from
//     the anchor, so no large lookup table is needed.
//   - Month lengths: 1-6 = 31, 7-11 = 30, 12 = 29 or 30 (leap).
//
// DEPENDENCIES
//   None. Pure C# + System.DateTime.
//
// WHERE TO EDIT
//   - Leap cycle: LeapCycle array (if a different calendar convention is wanted).
//   - Date format: FormatDate() / FormatTime().
// =============================================================================

using System;
using System.Text;

namespace EasternStar.Core
{
    public static class PersianCalendarUtil
    {
        private static readonly int[] LeapCycle = { 1, 5, 9, 13, 17, 21, 26, 30 };
        private static readonly DateTime Anchor = new DateTime(2021, 3, 21);
        private const int AnchorYear = 1400;

        public static bool IsLeapYear(int year)
        {
            int index = year % 33;
            if (index < 0) index += 33;
            return Array.IndexOf(LeapCycle, index) >= 0;
        }

        /// <summary>Convert a Gregorian DateTime to Solar Hijri (year, month, day).</summary>
        public static void ToSolarHijri(DateTime date, out int year, out int month, out int day)
        {
            int y = AnchorYear;
            DateTime start = Anchor;

            // Walk backwards for dates before the anchor.
            int guard = 0;
            while (date < start && guard++ < 40000)
            {
                y--;
                start = start.AddDays(-(IsLeapYear(y) ? 366 : 365));
            }

            // Walk forwards until the date falls inside the current Persian year.
            guard = 0;
            while (guard++ < 40000)
            {
                int length = IsLeapYear(y) ? 366 : 365;
                if (date < start.AddDays(length)) break;
                start = start.AddDays(length);
                y++;
            }

            int dayOfYear = (int)(date - start).TotalDays;
            int[] monthLengths = { 31, 31, 31, 31, 31, 31, 30, 30, 30, 30, 30, IsLeapYear(y) ? 30 : 29 };

            int m = 1;
            while (m <= 12 && dayOfYear >= monthLengths[m - 1])
            {
                dayOfYear -= monthLengths[m - 1];
                m++;
            }

            year = y;
            month = Math.Min(m, 12);
            day = Math.Min(dayOfYear + 1, monthLengths[month - 1]);
        }

        /// <summary>Replace ASCII digits 0-9 with Persian digits ۰-۹.</summary>
        public static string ToPersianDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
                sb.Append(c >= '0' && c <= '9' ? (char)('۰' + (c - '0')) : c);
            return sb.ToString();
        }

        /// <summary>Full date, e.g. "۱۴۰۴/۱۰/۱۱".</summary>
        public static string FormatDate(DateTime date)
        {
            ToSolarHijri(date, out int y, out int m, out int d);
            return ToPersianDigits(y + "/" + m.ToString("00") + "/" + d.ToString("00"));
        }

        /// <summary>Clock, e.g. "۱۳:۰۰".</summary>
        public static string FormatTime(DateTime date)
        {
            return ToPersianDigits(date.Hour.ToString("00") + ":" + date.Minute.ToString("00"));
        }

        /// <summary>Day counter, e.g. "روز ۰".</summary>
        public static string FormatDay(long dayNumber)
        {
            return "روز " + ToPersianDigits(dayNumber.ToString());
        }
    }
}
