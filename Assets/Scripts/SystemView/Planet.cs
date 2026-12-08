using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A rocky or gas planet orbiting the star.</summary>
    public sealed class Planet : CelestialBody
    {
        public Planet(string name, double3 position, double radius, Star star = null, int seed = 0, double orbitAU = 1d,
            bool isGas = false, bool hasRing = false, bool? hasWater = null)
            : base(name, position, radius, star, seed, orbitAU, star?.StarClass ?? "G")
        {
            IsGas = isGas;
            HasRing = hasRing;
            HasWater = hasWater;
        }

        public bool IsGas { get; }
        public bool HasRing { get; }
        public bool? HasWater { get; }
        public override CelestialKind Kind => CelestialKind.Planet;
    }
}
