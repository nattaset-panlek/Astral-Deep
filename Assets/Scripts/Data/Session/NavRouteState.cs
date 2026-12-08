using System.Collections.Generic;

namespace AstralDeep.Data
{
    /// <summary>Where the pilot is, is going and has been.</summary>
    public sealed class NavRouteState
    {
        #region Properties
        public int CurrentGalaxyIndex { get; set; }
        /// <summary>What to call that place in the menu, which has no galaxy data. Rewritten on every save.</summary>
        public string PlaceName { get; set; }
        /// <summary>"system:planet:station", or null in open space.</summary>
        public string CurrentStationKey { get; set; }
        /// <summary>Metres in system space (x, y, z), or null.</summary>
        public double[] ShipPosition { get; set; }
        /// <summary>Quaternion (x, y, z, w), or null.</summary>
        public float[] ShipRotation { get; set; }
        /// <summary>The systems of the set route in flying order, start and destination included; null without one.</summary>
        public int[] ActiveRoute { get; set; }
        public RoutePreference Preference { get; set; }
        /// <summary>Systems the player marked, oldest first.</summary>
        public List<int> Marked { get; set; } = new List<int>();
        /// <summary>Latest visit first.</summary>
        public List<SystemVisit> Visited { get; set; } = new List<SystemVisit>();
        #endregion
    }
}
