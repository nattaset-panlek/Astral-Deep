using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.SystemView;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AstralDeep.Tests
{
    public sealed class StationAssemblyTests
    {
        private static StationPool _pool;

        private static StationPool Pool => _pool ??= StationPool.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Addressable", "Data", "StationPool.json")));

        /// <summary>StationPoses.json holds the position, forward and up of every preset node as StationForge resolves them.</summary>
        [Test]
        public void Presets_resolve_to_the_same_poses_as_StationForge()
        {
            JObject expected = JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Tests", "EditMode", "StationPoses.json")));
            Assert.AreEqual(5, Pool.Presets.Count);
            foreach (StationLayout preset in Pool.Presets)
            {
                Pose[] poses = StationAssembly.Resolve(Pool, preset);
                var rows = (JArray)expected[preset.Id];
                Assert.AreEqual(rows.Count, poses.Length, preset.Id);
                for (int i = 0; i < poses.Length; i++)
                {
                    float[] row = rows[i].ToObject<float[]>();
                    string node = $"{preset.Id} {preset.Nodes[i].Id} {preset.Nodes[i].Part}";
                    Assert.Less(Vector3.Distance(poses[i].position, new Vector3(row[0], row[1], row[2])), 0.05f, node);
                    Assert.Less(Vector3.Distance(poses[i].rotation * Vector3.forward, new Vector3(row[3], row[4], row[5])), 0.01f, node);
                    Assert.Less(Vector3.Distance(poses[i].rotation * Vector3.up, new Vector3(row[6], row[7], row[8])), 0.01f, node);
                }
            }
        }

        /// <summary>Against the real models: every joint's two Socket_ empties meet, facing each other.</summary>
        [Test]
        public void Preset_joints_meet_on_the_real_models()
        {
            foreach (StationLayout preset in Pool.Presets)
            {
                Pose[] poses = StationAssembly.Resolve(Pool, preset);
                var parts = new Dictionary<string, Transform>();
                var root = new GameObject(preset.Id);
                try
                {
                    for (int i = 0; i < poses.Length; i++)
                    {
                        StationNode node = preset.Nodes[i];
                        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Addressable/Stations/" + Pool.Parts[node.Part].Mesh);
                        Assert.IsNotNull(model, node.Part);
                        Transform part = Object.Instantiate(model, root.transform).transform;
                        part.SetLocalPositionAndRotation(poses[i].position, poses[i].rotation);
                        parts.Add(node.Id, part);
                        if (node.Parent == null)
                            continue;

                        Transform from = Socket(parts[node.Parent], node.ParentSocket);
                        Transform to = Socket(part, node.Socket);
                        Assert.Less(Vector3.Distance(from.position, to.position), 0.05f, $"{preset.Id} {node.Id}");
                        Assert.Less(Vector3.Dot(from.forward, to.forward), -0.99f, $"{preset.Id} {node.Id}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        [TestCase(1, "OUTPOST_Z10")]
        [TestCase(2, "HABITAT_HAVEN", "MINING_FOUNDRY")]
        [TestCase(3, "FLEET_MERIDIAN", "TOURISM_LANTERN")]
        public void Station_seeds_select_only_the_presets_for_their_size(int size, params string[] expectedIds)
        {
            var selected = new HashSet<string>();
            for (int index = 0; index < 32; index++)
            {
                int seed = StationAssembly.SeedOf(2134507522, index);
                StationLayout preset = StationAssembly.Select(Pool, seed, size);
                Assert.Contains(preset, Pool.Presets);
                Assert.AreSame(preset, StationAssembly.Select(Pool, seed, size));
                selected.Add(preset.Id);
            }

            CollectionAssert.AreEquivalent(expectedIds, selected);
        }

        [Test]
        public void The_runtime_pool_loads_without_generated_layouts()
        {
            string path = Path.Combine(Application.dataPath, "Addressable", "Data", "StationPool.json");
            JObject data = JObject.Parse(File.ReadAllText(path));
            data.Remove("stations");
            StationPool pool = StationPool.Parse(data.ToString());
            Assert.AreEqual("OUTPOST_Z10", StationAssembly.Select(pool, 0, 1).Id);
        }

        /// <summary>A new part, or one exported with other material names, would come in white and never fade.</summary>
        [Test]
        public void Every_part_model_uses_the_station_materials()
        {
            foreach (StationPart part in Pool.Parts.Values)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Addressable/Stations/" + part.Mesh);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
                    foreach (Material material in renderer.sharedMaterials)
                        Assert.AreEqual("AstralDeep/StationSurface", material.shader.name, $"{part.Mesh}: remap its materials in the import settings");
            }
        }

        [Test]
        public void A_ship_is_held_off_the_parts_not_the_centre()
        {
            // A 40 x 40 x 200 m part, centred 100 m ahead of the station root.
            var hull = new[] { new StationBox(Pose.identity, new Bounds(new Vector3(0, 0, 100), new Vector3(40, 40, 200))) };
            Assert.AreEqual(430f, StationAssembly.DistanceToHull(hull, new Vector3(500, 0, 100), Vector3.left, 50f), 0.01f);
            Assert.AreEqual(250f, StationAssembly.DistanceToHull(hull, new Vector3(0, 0, 500), Vector3.back, 50f), 0.01f);
            Assert.IsTrue(float.IsPositiveInfinity(StationAssembly.DistanceToHull(hull, new Vector3(500, 0, 100), Vector3.right, 50f)));
            Assert.IsTrue(float.IsPositiveInfinity(StationAssembly.DistanceToHull(hull, new Vector3(500, 80, 100), Vector3.left, 50f)), "passes above");
            Assert.AreEqual(0f, StationAssembly.DistanceToHull(hull, new Vector3(60, 0, 100), Vector3.left, 50f));
            Assert.IsTrue(float.IsPositiveInfinity(StationAssembly.DistanceToHull(hull, new Vector3(60, 0, 100), Vector3.right, 50f)), "may fly out");
            foreach (StationLayout layout in Pool.Presets)
                Assert.Greater(StationAssembly.Radius(StationAssembly.Hull(Pool, layout)), 20f, layout.Name);
        }

        [Test]
        public void Every_preset_in_the_pool_resolves()
        {
            foreach (StationLayout layout in Pool.Presets)
                Assert.AreEqual(layout.Nodes.Count, StationAssembly.Resolve(Pool, layout).Length);
        }

        [Test]
        public void Stations_are_built_near_the_ship_and_released_behind_it()
        {
            var provider = new PartProvider();
            var parent = new GameObject("Content");
            var scope = new AssetScope(provider);
            try
            {
                var station = new Station("Test", new double3(0, 0, 1_000_000), null, 5, 2);
                var streamer = new StationStreamer(Pool, scope, parent.transform);
                streamer.SetSystem(new SpaceObject[] { station });
                var space = new SystemSpace();

                streamer.Tick(space, double3.zero, null);
                Assert.AreEqual(0, streamer.Count, "far away nothing is loaded");

                double3 near = station.Position - new double3(0, 0, 1_000);
                streamer.Tick(space, near, null);
                streamer.Tick(space, near, null);
                Assert.AreEqual(1, parent.transform.childCount);
                Transform model = parent.transform.GetChild(0);
                StationLayout preset = StationAssembly.Select(Pool, station.Seed, station.Size);
                Assert.AreEqual($"Test ({preset.Name})", model.name);
                Assert.AreEqual(preset.Nodes.Count, model.childCount);
                Assert.IsTrue(model.gameObject.activeSelf);
                Assert.Greater(scope.Count, 0);

                streamer.Tick(space, double3.zero, null);
                Assert.AreEqual(0, parent.transform.childCount);
                Assert.AreEqual(0, scope.Count);
                Assert.AreEqual(provider.Loaded, provider.Released);

                streamer.Tick(space, double3.zero, station);
                Assert.AreEqual(1, streamer.Count, "a warp target is loaded from afar");
                streamer.SetSystem(Array.Empty<SpaceObject>());
                Assert.AreEqual(provider.Loaded, provider.Released);
            }
            finally
            {
                scope.Dispose();
                Object.DestroyImmediate(parent);
                provider.DestroyAsset();
            }
        }

        private static Transform Socket(Transform part, string name) =>
            part.GetComponentsInChildren<Transform>().First(child => child.name == "Socket_" + name);

        /// <summary>Hands out one empty object for every part, at once.</summary>
        private sealed class PartProvider : IAssetProvider
        {
            private readonly GameObject _asset = new GameObject("Part");

            public int Loaded { get; private set; }
            public int Released { get; private set; }

            public Task<(T Asset, Action Release)> LoadAsync<T>(object key) where T : Object
            {
                Loaded++;
                return Task.FromResult(((T)(Object)_asset, (Action)(() => Released++)));
            }

            public void DestroyAsset() => Object.DestroyImmediate(_asset);
        }
    }
}
