using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>An asteroid field orbiting the star.</summary>
    public sealed class MiningSite : SpaceSite
    {
        public MiningSite(string name, double3 position, SpaceObject star = null)
            : base(name, position, star)
        {
        }

        public override CelestialKind Kind => CelestialKind.MiningSite;
    }
}
