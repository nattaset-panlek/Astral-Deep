using System;
using System.Collections.Generic;
using AstralDeep.Core;
using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A station orbiting a planet.</summary>
    public sealed class Station : SpaceSite
    {
        public Station(string name, double3 position, SpaceObject planet = null, int seed = 0, int size = 1, IReadOnlyList<StationBox> hull = null)
            : base(name, position, planet, hull == null ? 0d : StationAssembly.Radius(hull))
        {
            Seed = seed;
            Size = size;
            Hull = hull ?? Array.Empty<StationBox>();
        }

        /// <summary>Its shape, one box per part; ships are held <see cref="KeepOutAltitude"/> from these.</summary>
        public IReadOnlyList<StationBox> Hull { get; }

        public override double LandingAltitude => 100d;
        public override double KeepOutAltitude => 50d;

        /// <summary>Picks its layout, see <see cref="Core.StationAssembly"/>.</summary>
        public int Seed { get; }

        /// <summary>1 small, 2 medium, 3 large.</summary>
        public int Size { get; }

        public override CelestialKind Kind => CelestialKind.Station;
    }
}
