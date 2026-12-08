using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A star, planet or moon: a <see cref="SpaceObject"/> with a surface, drawn by <see cref="SolarSystemBuilder"/>.</summary>
    public abstract class CelestialBody : SpaceObject
    {
        #region Constants
        private const double FocusRadii = 4d;
        private const double ClosestFocusRadii = 1.3d;
        // Outside the scaled camera's near plane, which would cut a small moon.
        private const double ClosestFocusAltitude = 150_000d;
        #endregion

        protected CelestialBody(string name, double3 position, double radius, SpaceObject parent, int seed, double orbitAU, string starClass)
            : base(name, position, radius, parent)
        {
            Seed = seed;
            OrbitAU = orbitAU;
            StarClass = starClass;
        }

        #region Properties
        /// <summary>The body's own seed from the data, for picking its look.</summary>
        public int Seed { get; }

        /// <summary>Distance from its star in AU (a moon: its planet's), for deciding how hot the surface looks.</summary>
        public double OrbitAU { get; }

        /// <summary>Spectral class (O B A F G K M) of the system's star.</summary>
        public string StarClass { get; }

        public override double LandingAltitude => 1_000_000d;
        public override double KeepOutAltitude => 50_000d;
        public override double FocusDistance => Radius * FocusRadii;
        public override double ClosestFocusDistance => math.max(Radius * ClosestFocusRadii, Radius + ClosestFocusAltitude);
        #endregion
    }
}
