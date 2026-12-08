using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A place ships fly to that has no surface of its own: a station, a mining site, a nebula, later an anomaly.</summary>
    public abstract class SpaceSite : SpaceObject
    {
        protected SpaceSite(string name, double3 position, SpaceObject parent, double radius = 0d)
            : base(name, position, radius, parent)
        {
        }

        public override double LandingAltitude => 1_000d;
        public override double KeepOutAltitude => 500d;
        public override double FocusDistance => 2_000d;
    }
}
