using UnityEngine;

namespace MobileRP.City
{
    /// <summary>
    /// Static time utilities: converts a 0-24 hour float into normalized
    /// 0-1 day progress, provides sun angle, and exposes preset keys.
    /// </summary>
    public static class TimeManager
    {
        public const float HoursPerDay = 24f;
        public const float SecondsPerHour = 3600f;
        public const float DefaultTimeScale = 60f; // 1 real second = 1 game minute

        /// <summary>Current in-game hour (0-24), updated by DayNight.</summary>
        public static float CurrentHour { get; private set; } = 12f;

        public static void SetCurrentHour(float hour24)
        {
            CurrentHour = Mathf.Repeat(hour24, HoursPerDay);
        }

        /// <summary>Normalized 0-1 where 0 = midnight, 0.25 = 6am, 0.5 = noon, 0.75 = 6pm.</summary>
        public static float NormalizedTime(float hour24) => Mathf.Repeat(hour24, HoursPerDay) / HoursPerDay;

        /// <summary>Sun elevation in degrees: -90 (midnight) to +90 (noon).</summary>
        public static float SunElevation(float hour24)
        {
            float t = NormalizedTime(hour24);
            return -90f * Mathf.Cos(t * 2f * Mathf.PI);
        }

        /// <summary>Sun azimuth in degrees: 0 = north, 90 = east, 180 = south, 270 = west.</summary>
        public static float SunAzimuth(float hour24)
        {
            float t = NormalizedTime(hour24);
            return t * 360f;
        }

        /// <summary>Direction vector for the sun light (points FROM sun TO scene).</summary>
        public static Vector3 SunDirection(float hour24)
        {
            float elev = SunElevation(hour24) * Mathf.Deg2Rad;
            float azim = SunAzimuth(hour24) * Mathf.Deg2Rad;
            float x = Mathf.Cos(elev) * Mathf.Sin(azim);
            float y = Mathf.Sin(elev);
            float z = Mathf.Cos(elev) * Mathf.Cos(azim);
            return new Vector3(x, y, z);
        }

        /// <summary>Returns a preset name for the given hour (Dawn, Day, Dusk, Night).</summary>
        public static string PresetForHour(float hour24)
        {
            float h = Mathf.Repeat(hour24, HoursPerDay);
            if (h >= 5f && h < 7f) return "Dawn";
            if (h >= 7f && h < 18f) return "Day";
            if (h >= 18f && h < 20f) return "Dusk";
            return "Night";
        }
    }
}
