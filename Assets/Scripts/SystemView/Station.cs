using System;
using System.Collections.Generic;
using AstralDeep.Core;
using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>A station orbiting a planet.</summary>
    public sealed class Station : SpaceSite
    {
        public Station(string name, double3 position, SpaceObject planet = null, int seed = 0, int size = 1, IReadOnlyList<StationBox> hull = null,
            string key = null, int technology = 0, IReadOnlyList<DockBay> bays = null)
            : base(name, position, planet, hull == null ? 0d : StationAssembly.Radius(hull))
        {
            Seed = seed;
            Size = size;
            Hull = hull ?? Array.Empty<StationBox>();
            Key = key;
            Technology = technology;
            Bays = bays ?? Array.Empty<DockBay>();
        }

        /// <summary>Its shape, one box per part; ships are held <see cref="KeepOutAltitude"/> from these.</summary>
        public IReadOnlyList<StationBox> Hull { get; }

        /// <summary>"system:planet:station"; names its storage and the save of a docked pilot.</summary>
        public string Key { get; }

        public int Technology { get; }

        /// <summary>Where ships can dock.</summary>
        public IReadOnlyList<DockBay> Bays { get; }

        /// <summary>Indices of <see cref="Bays"/> something else sits in.</summary>
        // shortcut: nothing fills it yet, NPC traffic (SYS-F) will.
        public HashSet<int> OccupiedBays { get; } = new HashSet<int>();

        public override double LandingAltitude => 100d;
        public override double KeepOutAltitude => 50d;

        /// <summary>Picks its layout, see <see cref="Core.StationAssembly"/>.</summary>
        public int Seed { get; }

        /// <summary>1 small, 2 medium, 3 large.</summary>
        public int Size { get; }

        public override CelestialKind Kind => CelestialKind.Station;
    }
}
