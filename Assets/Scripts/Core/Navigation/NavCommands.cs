using System;
using System.Collections.Generic;
using AstralDeep.Data;

namespace AstralDeep.Core
{
    /// <summary>Everything that changes where the player is going, has marked and has been, with its rules.</summary>
    public sealed class NavCommands
    {
        #region State
        private readonly NavRouteState _state;
        private readonly GalaxyDatabase _database;
        private readonly GalaxyLanes _lanes;
        private readonly Func<float> _range;
        #endregion

        #region Properties
        public int Here => _state.CurrentGalaxyIndex;

        /// <summary>The set route, start and destination included; null without one.</summary>
        public IReadOnlyList<int> Route => _state.ActiveRoute;

        /// <summary>Where the set route ends, or -1.</summary>
        public int Destination => _state.ActiveRoute == null ? -1 : _state.ActiveRoute[_state.ActiveRoute.Length - 1];

        /// <summary>How many jumps of the set route are behind the pilot.</summary>
        public int JumpsDone => _state.ActiveRoute == null ? 0 : Math.Max(0, Array.IndexOf(_state.ActiveRoute, Here));

        /// <summary>The system the next jump of the route goes to, or -1.</summary>
        public int NextHop => _state.ActiveRoute != null && JumpsDone + 1 < _state.ActiveRoute.Length ? _state.ActiveRoute[JumpsDone + 1] : -1;

        /// <summary>Longest lane the flown ship can take now, in map units.</summary>
        public float JumpRange => _range?.Invoke() ?? float.PositiveInfinity;

        /// <summary>False without a next hop, or when the ship (heavier or another one since the route was set) falls short.</summary>
        public bool CanJump => NextHop >= 0
            && UnityEngine.Vector3.Distance(_database.Get(Here).MapPosition, _database.Get(NextHop).MapPosition) <= JumpRange;

        public RoutePreference Preference => _state.Preference;
        public IReadOnlyList<int> Marked => _state.Marked;
        /// <summary>Latest visit first.</summary>
        public IReadOnlyList<SystemVisit> Visited => _state.Visited;
        #endregion

        #region Events
        /// <summary>The route, the preference, a mark or the place changed.</summary>
        public event Action Changed;
        #endregion

        #region Construction
        /// <summary>Forgets saved systems the galaxy does not have.</summary>
        public NavCommands(NavRouteState state, GalaxyDatabase database, GalaxyLanes lanes, Func<float> range = null)
        {
            _range = range;
            _state = state;
            _database = database;
            _lanes = lanes;

            _state.Marked.RemoveAll(system => !database.IsValidIndex(system));
            _state.Visited.RemoveAll(visit => visit == null || !database.IsValidIndex(visit.System));
            int[] route = _state.ActiveRoute;
            if (route != null && (route.Length < 2 || Array.Exists(route, system => !database.IsValidIndex(system))))
                _state.ActiveRoute = null;
        }
        #endregion

        #region Public API
        /// <summary>The way from here by the player's preference, both ends included. Empty when there is none.</summary>
        public List<int> PathTo(int system) => _lanes.FindPath(_database.Galaxies, Here, system, _state.Preference, JumpRange);

        /// <summary>The jumps of <see cref="PathTo"/> for every system.</summary>
        public int[] JumpsFromHere() => _lanes.PathJumps(_database.Galaxies, Here, _state.Preference, JumpRange);

        /// <summary>Sets the route from here. False: the pilot is already there, or there is no way.</summary>
        public bool SetDestination(int system)
        {
            List<int> path = PathTo(system);
            if (path.Count < 2)
                return false;

            _state.ActiveRoute = path.ToArray();
            Changed?.Invoke();
            return true;
        }

        public void ClearRoute()
        {
            _state.ActiveRoute = null;
            Changed?.Invoke();
        }

        /// <summary>Changes the kind of way; a set route is planned again from here.</summary>
        public void Prefer(RoutePreference preference)
        {
            if (preference == _state.Preference)
                return;

            _state.Preference = preference;
            if (_state.ActiveRoute == null || !SetDestination(Destination))
                Changed?.Invoke();
        }

        public bool IsMarked(int system) => _state.Marked.Contains(system);

        public void ToggleMark(int system)
        {
            if (!_state.Marked.Remove(system))
                _state.Marked.Add(system);
            Changed?.Invoke();
        }

        /// <summary>Puts the pilot in a system: notes the visit, drops the route at its end, and plans it again when the pilot left it.</summary>
        public void Arrive(int system)
        {
            _state.CurrentGalaxyIndex = system;
            _state.Visited.RemoveAll(visit => visit.System == system);
            _state.Visited.Insert(0, new SystemVisit { System = system, LastUtcIso = DateTime.UtcNow.ToString("o") });
            if (_state.ActiveRoute != null && (Destination == system || Array.IndexOf(_state.ActiveRoute, system) < 0))
            {
                List<int> path = PathTo(Destination);
                _state.ActiveRoute = path.Count > 1 ? path.ToArray() : null;
            }
            Changed?.Invoke();
        }
        #endregion
    }
}
