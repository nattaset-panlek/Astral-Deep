using System;

namespace AstralDeep.Data
{
    /// <summary>How far a ship jumps (GDD 01): base range, shortened by the square root of how heavy the load makes it.</summary>
    public static class JumpMath
    {
        // GDD's navigation bonus has no source in the game yet, so it is not in the formula.
        public static float Range(double baseRange, double dryMassT, double cargoMassT) =>
            dryMassT <= 0d ? (float)baseRange : (float)(baseRange * Math.Sqrt(dryMassT / (dryMassT + Math.Max(0d, cargoMassT))));
    }
}
