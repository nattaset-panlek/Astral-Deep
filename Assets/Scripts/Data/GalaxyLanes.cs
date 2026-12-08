using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace AstralDeep.Data
{
    /// <summary>
    /// Which systems are linked, read from GalaxyLanes.json (written by Tools/dax-galaxy-generator).
    /// Systems are addressed like in <see cref="GalaxyDatabase"/>.
    /// </summary>
    public sealed class GalaxyLanes
    {
        #region Types
        private sealed class File
        {
            public int Systems { get; set; }
            public int[][] Lanes { get; set; }
        }
        #endregion

        #region State
        private readonly List<int>[] _links;
        #endregion

        #region Properties
        /// <summary>Each lane once, as two system indices.</summary>
        public IReadOnlyList<Vector2Int> Lanes { get; }
        #endregion

        #region Construction
        private GalaxyLanes(Vector2Int[] lanes, List<int>[] links)
        {
            Lanes = lanes;
            _links = links;
        }

        /// <summary>Throws when the file was written for a map with another number of systems.</summary>
        public static GalaxyLanes FromJson(string json, int systemCount)
        {
            File file = JsonConvert.DeserializeObject<File>(json);
            if (file?.Lanes == null || file.Systems != systemCount)
                throw new FormatException($"GalaxyLanes.json does not match the {systemCount} systems; run the generator's 'lanes' script again.");

            var links = new List<int>[systemCount];
            for (int i = 0; i < systemCount; i++)
                links[i] = new List<int>();

            var lanes = new Vector2Int[file.Lanes.Length];
            for (int i = 0; i < lanes.Length; i++)
            {
                int a = file.Lanes[i][0], b = file.Lanes[i][1];
                links[a].Add(b);
                links[b].Add(a);
                lanes[i] = new Vector2Int(a, b);
            }

            return new GalaxyLanes(lanes, links);
        }
        #endregion

        #region Public API
        /// <summary>The systems one jump away.</summary>
        public IReadOnlyList<int> Neighbours(int system) => _links[system];

        /// <summary>Fewest jumps from this system to each other one; int.MaxValue where there is no way.</summary>
        public int[] JumpsFrom(int system)
        {
            var jumps = new int[_links.Length];
            for (int i = 0; i < jumps.Length; i++)
                jumps[i] = int.MaxValue;
            jumps[system] = 0;

            var open = new Queue<int>();
            open.Enqueue(system);
            while (open.Count > 0)
            {
                int current = open.Dequeue();
                foreach (int next in _links[current])
                {
                    if (jumps[next] != int.MaxValue)
                        continue;

                    jumps[next] = jumps[current] + 1;
                    open.Enqueue(next);
                }
            }

            return jumps;
        }

        /// <summary>The best way along lanes no longer than maxLength, both ends included. Empty when there is none.</summary>
        public List<int> FindPath(IReadOnlyList<GalaxyData> systems, int from, int to, RoutePreference preference = RoutePreference.Shortest,
            float maxLength = float.PositiveInfinity)
        {
            int[] previous = Search(systems, from, to, preference, maxLength, out int[] jumps);
            var path = new List<int>();
            if (jumps[to] == int.MaxValue)
                return path;

            for (int i = to; i >= 0; i = previous[i])
                path.Add(i);
            path.Reverse();
            return path;
        }

        /// <summary>The jumps of <see cref="FindPath"/> from one system to each other one; int.MaxValue where there is no way.</summary>
        public int[] PathJumps(IReadOnlyList<GalaxyData> systems, int from, RoutePreference preference, float maxLength = float.PositiveInfinity)
        {
            Search(systems, from, -1, preference, maxLength, out int[] jumps);
            return jumps;
        }
        #endregion

        #region Private Methods
        // Stops once "to" is reached; -1 goes everywhere. Returns the system before each one on its best way.
        private int[] Search(IReadOnlyList<GalaxyData> systems, int from, int to, RoutePreference preference, float maxLength, out int[] jumps)
        {
            // shortcut: Dijkstra without a queue, about a million steps for 1,000 systems; use a heap if NPCs route every frame.
            int count = _links.Length;
            var distance = new float[count];
            var previous = new int[count];
            var done = new bool[count];
            jumps = new int[count];
            for (int i = 0; i < count; i++)
            {
                distance[i] = float.MaxValue;
                previous[i] = -1;
                jumps[i] = int.MaxValue;
            }
            distance[from] = 0f;
            jumps[from] = 0;

            while (true)
            {
                int current = -1;
                for (int i = 0; i < count; i++)
                {
                    if (!done[i] && distance[i] < float.MaxValue && (current < 0 || distance[i] < distance[current]))
                        current = i;
                }

                if (current < 0 || current == to)
                    return previous;

                done[current] = true;
                foreach (int next in _links[current])
                {
                    if (Vector3.Distance(systems[current].MapPosition, systems[next].MapPosition) > maxLength)
                        continue;

                    float through = distance[current] + Weight(systems[current], systems[next], preference);
                    if (through < distance[next])
                    {
                        distance[next] = through;
                        previous[next] = current;
                        jumps[next] = jumps[current] + 1;
                    }
                }
            }
        }

        // GDD 01, Auto-Route: entering a system on the wrong side of the limit makes the lane count as longer.
        private static float Weight(GalaxyData from, GalaxyData into, RoutePreference preference)
        {
            float length = Vector3.Distance(from.MapPosition, into.MapPosition);
            switch (preference)
            {
                case RoutePreference.Safer:
                    float below = Mathf.Max(0f, 0.5f - into.SecurityLevel);
                    return length * (1f + 8f * below * below);
                case RoutePreference.LessSecure:
                    float above = Mathf.Max(0f, into.SecurityLevel - 0.2f);
                    return length * (1f + 6f * above * above);
                default:
                    return length;
            }
        }
        #endregion
    }
}
