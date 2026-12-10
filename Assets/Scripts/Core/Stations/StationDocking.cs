using System.Collections.Generic;
using System.Linq;
using AstralDeep.Data;
using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>One place a ship can dock, relative to the station root.</summary>
    public readonly struct DockBay
    {
        public DockBay(string type, Pose pose, Vector3 entry, bool isHangar = false)
        {
            Type = type;
            Pose = pose;
            Entry = entry;
            IsHangar = isHangar;
        }

        /// <summary>PAD_S, PAD_M or BAY_L.</summary>
        public string Type { get; }
        /// <summary>Where the belly of a docked ship rests, and how the ship sits there.</summary>
        public Pose Pose { get; }
        /// <summary>The point a ship lines up at before moving in, and leaves through.</summary>
        public Vector3 Entry { get; }
        public bool IsHangar { get; }
    }

    /// <summary>The docks of a station layout and which of them a ship takes.</summary>
    public static class StationDocking
    {
        private const string Approach = "APPROACH";
        private const float PadClearance = 80f;
        // Four small ships side by side around the hangar's one touchdown anchor.
        private static readonly Vector3[] HangarSlots =
        {
            new Vector3(-22f, 0f, 22f), new Vector3(22f, 0f, 22f), new Vector3(-22f, 0f, -22f), new Vector3(22f, 0f, -22f),
        };

        public static DockBay[] Bays(StationPool pool, StationLayout layout)
        {
            Pose[] poses = StationAssembly.Resolve(pool, layout);
            var bays = new List<DockBay>();
            for (int i = 0; i < poses.Length; i++)
            {
                Pose part = poses[i];
                List<StationAnchor> anchors = pool.Parts[layout.Nodes[i].Part].Anchors;
                StationAnchor gate = anchors.FirstOrDefault(anchor => anchor.Type == Approach);
                foreach (StationAnchor anchor in anchors.Where(anchor => anchor.Type != Approach))
                {
                    Vector3 point = Place(part, Vector(anchor.Pos));
                    if (gate == null)
                        bays.Add(new DockBay(anchor.Type, new Pose(point, part.rotation), point + part.rotation * Vector(anchor.Normal) * PadClearance));
                    else
                        foreach (Vector3 slot in HangarSlots)
                            bays.Add(new DockBay(anchor.Type, new Pose(point + part.rotation * slot, part.rotation), Place(part, Vector(gate.Pos)), true));
                }
            }
            return bays.ToArray();
        }

        /// <summary>The free bay that suits the ship best, or -1: nothing free takes it.</summary>
        public static int Pick(IReadOnlyList<DockBay> bays, string shipSize, ICollection<int> occupied)
        {
            int best = -1, bestRank = int.MaxValue;
            for (int i = 0; i < bays.Count; i++)
            {
                int rank = Rank(bays[i], shipSize);
                if (rank < 0 || rank >= bestRank || occupied.Contains(i))
                    continue;
                best = i;
                bestRank = rank;
            }
            return best;
        }

        // Lower is better, -1 does not take the ship. The outside berths are kept for large ships.
        private static int Rank(DockBay bay, string shipSize)
        {
            if (shipSize == "L")
                return bay.Type != "BAY_L" ? -1 : bay.IsHangar ? 1 : 0;
            if (bay.IsHangar)
                return 1;
            if (bay.Type == "PAD_M")
                return shipSize == "M" ? 0 : 2;
            return bay.Type == "PAD_S" && shipSize == "S" ? 0 : -1;
        }

        private static Vector3 Place(Pose part, Vector3 local) => part.position + part.rotation * local;

        private static Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);
    }
}
