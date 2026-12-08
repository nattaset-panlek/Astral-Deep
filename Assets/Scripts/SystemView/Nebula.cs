using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A gas cloud orbiting the star. It has no surface, so ships fly into it and warp to its middle.</summary>
    public sealed class Nebula : SpaceSite
    {
        private const double FocusRadii = 2.5d;
        private readonly double _cloudRadius;

        public Nebula(string name, double3 position, double cloudRadius, SpaceObject star = null)
            : base(name, position, star)
        {
            _cloudRadius = cloudRadius;
        }

        public override CelestialKind Kind => CelestialKind.Nebula;

        /// <summary>Far enough back to see the whole cloud.</summary>
        public override double FocusDistance => _cloudRadius * FocusRadii;
    }
}
