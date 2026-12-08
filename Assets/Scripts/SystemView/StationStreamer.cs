using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AstralDeep.Core;
using AstralDeep.Data;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Builds a station's model before the ship gets there and gives it back after the ship leaves.
    /// Each built station owns a child <see cref="AssetScope"/>; Addressables counts the parts stations share.
    /// </summary>
    public sealed class StationStreamer
    {
        #region Constants
        /// <summary>Metres. Parts load inside this; at 20 km/s cruise it is a ten second lead.</summary>
        public const double LoadDistance = 200_000d;
        /// <summary>Farther than <see cref="LoadDistance"/>, so a ship at the edge does not load and release in turns.</summary>
        public const double ReleaseDistance = 300_000d;
        /// <summary>A built station is only switched on this close; float positions jitter far out.</summary>
        public const double ShowDistance = 40_000d;
        private const string PartFolder = "Stations/";
        #endregion

        #region State
        private sealed class Built
        {
            public AssetScope Scope;
            public GameObject Root;
        }

        private readonly StationPool _pool;
        private readonly AssetScope _scope;
        private readonly Transform _parent;
        private readonly Dictionary<Station, Built> _built = new Dictionary<Station, Built>();
        private readonly List<Station> _stations = new List<Station>();
        #endregion

        #region Properties
        /// <summary>Stations loading or built.</summary>
        public int Count => _built.Count;
        #endregion

        #region Construction
        public StationStreamer(StationPool pool, AssetScope scope, Transform parent)
        {
            _pool = pool;
            _scope = scope;
            _parent = parent;
        }
        #endregion

        #region Public API
        /// <summary>Releases what is built and watches the stations among the targets of a newly shown system.</summary>
        public void SetSystem(IEnumerable<SpaceObject> targets)
        {
            foreach (Station station in _built.Keys.ToArray())
                Release(station);
            _stations.Clear();
            _stations.AddRange(targets.OfType<Station>());
        }

        /// <summary>Call after the ship has moved. warpTarget is loaded however far away it still is.</summary>
        public void Tick(SystemSpace space, double3 ship, SpaceObject warpTarget)
        {
            foreach (Station station in _stations)
            {
                double distance = math.distance(ship, station.Position);
                if (!_built.TryGetValue(station, out Built built))
                {
                    if (distance <= LoadDistance || station == warpTarget)
                        _ = Build(station);
                    continue;
                }

                if (distance > ReleaseDistance && station != warpTarget)
                {
                    Release(station);
                    continue;
                }

                if (built.Root == null)
                    continue;
                bool isShown = distance <= ShowDistance;
                if (built.Root.activeSelf != isShown)
                    built.Root.SetActive(isShown);
                if (isShown)
                    built.Root.transform.position = space.ToLocal(station.Position);
            }
        }
        #endregion

        #region Private Methods
        private async Task Build(Station station)
        {
            var built = new Built { Scope = _scope.CreateChild() };
            _built.Add(station, built);
            try
            {
                StationLayout layout = StationAssembly.Select(_pool, station.Seed, station.Size);
                Pose[] poses = StationAssembly.Resolve(_pool, layout);
                // One load per distinct part, however often the station uses it.
                Dictionary<string, Task<GameObject>> loads = layout.Nodes.Select(node => node.Part).Distinct()
                    .ToDictionary(part => part, part => built.Scope.LoadAsync<GameObject>(PartFolder + _pool.Parts[part].Mesh));
                await Task.WhenAll(loads.Values);
                // Released while loading: the scope is closed and must not be built from.
                if (!_built.TryGetValue(station, out Built current) || current != built)
                    return;

                var root = new GameObject($"{station.Name} ({layout.Name})");
                root.SetActive(false);
                root.transform.SetParent(_parent, false);
                for (int i = 0; i < poses.Length; i++)
                {
                    Transform part = Object.Instantiate(loads[layout.Nodes[i].Part].Result, root.transform).transform;
                    part.SetLocalPositionAndRotation(poses[i].position, poses[i].rotation);
                }
                built.Root = root;
            }
            catch (OperationCanceledException)
            {
                // The ship left, or the Game scene closed, before the parts arrived.
            }
            catch (Exception error)
            {
                // Kept in _built so a broken station is reported once, not every frame.
                Debug.LogError($"{nameof(StationStreamer)}: {station.Name} was not built. {error.Message}");
            }
        }

        private void Release(Station station)
        {
            Built built = _built[station];
            _built.Remove(station);
            // Objects first, then the assets they use.
            if (built.Root != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(built.Root);
                else
                    Object.DestroyImmediate(built.Root);
            }
            built.Scope.Dispose();
        }
        #endregion
    }
}
