using System;
using System.Collections.Generic;
using AstralDeep.Data;
using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>The box around one part, placed in the station.</summary>
    public readonly struct StationBox
    {
        public StationBox(Pose pose, Bounds bounds)
        {
            Pose = pose;
            Bounds = bounds;
        }

        public Pose Pose { get; }
        public Bounds Bounds { get; }
    }

    /// <summary>
    /// Which layout a station has and where its parts go. Same maths as Tools/StationForge (core/snap.ts),
    /// so the game shows what the tool previews.
    /// </summary>
    public static class StationAssembly
    {
        /// <summary>Stable for a given planet and station, and different for stations that share a planet.</summary>
        public static int SeedOf(int planetSeed, int stationIndex) => unchecked(planetSeed * 486187739 + stationIndex + 1);

        /// <summary>The same seed and size always select the same curated preset.</summary>
        public static StationLayout Select(StationPool pool, int seed, int size)
        {
            string tier = size <= 1 ? "S" : size == 2 ? "M" : "L";
            IReadOnlyList<StationLayout> presets = pool.PresetsForTier(tier);
            var random = new System.Random(seed);
            return presets[random.Next(presets.Count)];
        }

        /// <summary>The pose of every node relative to the station root, in node order.</summary>
        public static Pose[] Resolve(StationPool pool, StationLayout layout)
        {
            var poses = new Pose[layout.Nodes.Count];
            var index = new Dictionary<string, int>();
            for (int i = 0; i < poses.Length; i++)
            {
                StationNode node = layout.Nodes[i];
                index.Add(node.Id, i);
                if (node.Parent == null)
                {
                    poses[i] = Pose.identity;
                    continue;
                }

                if (!index.TryGetValue(node.Parent, out int parent))
                    throw new InvalidOperationException($"{layout.Name}: node {node.Id} comes before its parent {node.Parent}.");
                StationSocket from = pool.Parts[layout.Nodes[parent].Part].Socket(node.ParentSocket);
                StationSocket to = pool.Parts[node.Part].Socket(node.Socket);
                // The two sockets meet with opposite normals; roll turns the child around that joint.
                Quaternion rotation = poses[parent].rotation * Frame(from) * Quaternion.AngleAxis(node.Roll, Vector3.forward)
                    * Quaternion.AngleAxis(180f, Vector3.up) * Quaternion.Inverse(Frame(to));
                Vector3 joint = poses[parent].position + poses[parent].rotation * Vector(from.Pos);
                poses[i] = new Pose(joint - rotation * Vector(to.Pos), rotation);
            }
            return poses;
        }

        /// <summary>The station's shape for flight: one box per part.</summary>
        public static StationBox[] Hull(StationPool pool, StationLayout layout)
        {
            Pose[] poses = Resolve(pool, layout);
            var boxes = new StationBox[poses.Length];
            for (int i = 0; i < boxes.Length; i++)
            {
                StationPart part = pool.Parts[layout.Nodes[i].Part];
                boxes[i] = new StationBox(poses[i], new Bounds(Vector(part.Center), Vector(part.Size)));
            }
            return boxes;
        }

        /// <summary>Radius of the sphere around the station root that holds every box.</summary>
        public static float Radius(IReadOnlyList<StationBox> hull)
        {
            float radius = 0f;
            foreach (StationBox box in hull)
                for (int corner = 0; corner < 8; corner++)
                {
                    var side = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    Vector3 point = box.Bounds.center + Vector3.Scale(box.Bounds.extents, side);
                    radius = Mathf.Max(radius, (box.Pose.position + box.Pose.rotation * point).magnitude);
                }
            return radius;
        }

        /// <summary>
        /// How far something flying from a point (relative to the station root) goes before it is margin metres from a part.
        /// Infinity if it never does; 0 if it is that close already and heading further in.
        /// </summary>
        public static float DistanceToHull(IReadOnlyList<StationBox> hull, Vector3 from, Vector3 direction, float margin)
        {
            float nearest = float.PositiveInfinity;
            foreach (StationBox box in hull)
            {
                Quaternion toBox = Quaternion.Inverse(box.Pose.rotation);
                var ray = new Ray(toBox * (from - box.Pose.position), toBox * direction);
                var zone = new Bounds(box.Bounds.center, box.Bounds.size + Vector3.one * (margin * 2f));
                if (zone.Contains(ray.origin))
                {
                    // Flying out is always allowed.
                    if (Vector3.Dot(zone.center - ray.origin, ray.direction) > 0f)
                        return 0f;
                }
                else if (zone.IntersectRay(ray, out float distance))
                    nearest = Mathf.Min(nearest, distance);
            }
            return nearest;
        }

        private static Quaternion Frame(StationSocket socket)
        {
            Vector3 normal = Vector(socket.Normal);
            return Quaternion.LookRotation(normal, Mathf.Abs(normal.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
        }

        private static Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);
    }
}
