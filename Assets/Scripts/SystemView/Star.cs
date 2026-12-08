using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>The system's star, at the origin. Ships keep away from it by a share of its radius.</summary>
    public sealed class Star : CelestialBody
    {
        public Star(string name, double radius, Color color, int seed = 0, string starClass = "G")
            : base(name, double3.zero, radius, null, seed, 1d, starClass)
        {
            Color = color;
        }

        public Color Color { get; }
        public override CelestialKind Kind => CelestialKind.Star;
        public override double LandingAltitude => Radius * 0.5d;
        public override double KeepOutAltitude => Radius * 0.25d;
    }
}
