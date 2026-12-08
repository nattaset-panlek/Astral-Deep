using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A moon orbiting a planet.</summary>
    public sealed class Moon : CelestialBody
    {
        public Moon(string name, double3 position, double radius, Planet planet, int seed = 0)
            : base(name, position, radius, planet, seed, planet.OrbitAU, planet.StarClass)
        {
        }

        public override CelestialKind Kind => CelestialKind.Moon;
    }
}
