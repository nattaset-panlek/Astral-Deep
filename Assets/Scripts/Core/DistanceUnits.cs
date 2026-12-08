using System.Globalization;

namespace AstralDeep.Core
{
    /// <summary>
    /// The game's one distance standard: 1 Unity unit = 1 metre.
    /// Every distance stat, speed and label is in Unity units; use <see cref="Format"/> to show one to the player.
    /// </summary>
    public static class DistanceUnits
    {
        /// <summary>Metres in one Unity unit.</summary>
        public const float MetresPerUnit = 1f;

        /// <summary>From this many metres up, labels switch to kilometres.</summary>
        public const float KilometreThreshold = 1000f;

        /// <summary>Converts Unity units to metres.</summary>
        public static float ToMetres(float units) => units * MetresPerUnit;

        /// <summary>Metres in one kilometre.</summary>
        public const double MetresPerKm = 1000d;

        /// <summary>Metres in one astronomical unit.</summary>
        public const double MetresPerAU = 149_597_870_700d;

        /// <summary>From this many AU up, labels switch to AU.</summary>
        public const double AUThreshold = 0.1d;

        /// <summary>A distance in Unity units as player-facing text, such as "52 m", "1.2 km" or "3.4 AU".</summary>
        public static string Format(double units)
        {
            double metres = units * MetresPerUnit;
            if (metres >= AUThreshold * MetresPerAU)
                return (metres / MetresPerAU).ToString("0.0", CultureInfo.InvariantCulture) + " AU";
            return metres >= KilometreThreshold
                ? (metres / MetresPerKm).ToString("#,0.0", CultureInfo.InvariantCulture) + " km"
                : metres.ToString("0", CultureInfo.InvariantCulture) + " m";
        }
    }
}
