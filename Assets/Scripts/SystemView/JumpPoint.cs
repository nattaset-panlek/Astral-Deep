using AstralDeep.Data;
using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>Where the Lacuna Drive can open the way to the next system of the route. Empty space until then.</summary>
    public sealed class JumpPoint : SpaceSite
    {
        public JumpPoint(string name, double3 position)
            : base(name, position, null)
        {
        }

        public override CelestialKind Kind => CelestialKind.JumpPoint;
        // Close enough that the rift opens where the point was.
        public override double LandingAltitude => 45d;
        public override double KeepOutAltitude => 0d;

        public override bool Allows(FlightCommand command) =>
            command == FlightCommand.Approach || command == FlightCommand.Warp
            || command == FlightCommand.Focus || command == FlightCommand.Jump;

        /// <summary>The spot of one lane in one system: out toward the other system, the same every time.</summary>
        public static double3 Place(GalaxyData here, GalaxyData toward, double boundary)
        {
            var random = new System.Random(unchecked(here.Index * 486187739 + toward.Index + 1));
            double heading = math.atan2(toward.MapPosition.z - here.MapPosition.z, toward.MapPosition.x - here.MapPosition.x)
                + math.radians(random.NextDouble() * 20d - 10d);
            double radius = boundary * (0.72d + random.NextDouble() * 0.1d);
            return new double3(math.cos(heading), 0d, math.sin(heading)) * radius;
        }
    }
}
