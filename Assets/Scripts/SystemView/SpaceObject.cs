using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Anything in a star system the player can select, focus, orbit or warp to. Positions are system coordinates in metres,
    /// star at the origin, Y up. Each kind of object is a subclass that holds its own flight rules, so a new kind needs no
    /// changes in the camera, warp or orbit code.
    /// </summary>
    public abstract class SpaceObject
    {
        protected SpaceObject(string name, double3 position, double radius, SpaceObject parent)
        {
            Name = name;
            Position = position;
            Radius = radius;
            Parent = parent;
        }

        #region Properties
        public string Name { get; }
        public double3 Position { get; }

        /// <summary>Metres; 0 for something without a surface.</summary>
        public double Radius { get; }

        /// <summary>What it orbits; null for the star.</summary>
        public SpaceObject Parent { get; }

        /// <summary>Picks its HUD symbol.</summary>
        public abstract CelestialKind Kind { get; }

        /// <summary>Gap above the surface where a warp or an approach stops, and where a new orbit starts, in metres.</summary>
        public abstract double LandingAltitude { get; }

        /// <summary>A ship that would come closer to the surface than this is turned back, in metres.</summary>
        public abstract double KeepOutAltitude { get; }

        /// <summary>Camera distance when it is first focused, in metres.</summary>
        public abstract double FocusDistance { get; }

        /// <summary>Closest the camera may zoom while it is focused, in metres; 0 leaves it to the camera.</summary>
        public virtual double ClosestFocusDistance => 0d;

        /// <summary><see cref="LandingAltitude"/> from the centre.</summary>
        public double LandingRadius => Radius + LandingAltitude;

        /// <summary><see cref="KeepOutAltitude"/> from the centre.</summary>
        public double KeepOutRadius => Radius + KeepOutAltitude;
        #endregion

        #region Public API
        /// <summary>Whether its context menu offers the command.</summary>
        public virtual bool Allows(FlightCommand command) => true;
        #endregion
    }
}
