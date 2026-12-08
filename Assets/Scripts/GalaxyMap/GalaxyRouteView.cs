using System.Collections.Generic;
using AstralDeep.Core;
using AstralDeep.Data;
using UnityEngine;

namespace AstralDeep.GalaxyMap
{
    /// <summary>Draws all stars, all lanes and the chosen route, each as one mesh.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyRouteView : MonoBehaviour
    {
        #region Inspector
        [SerializeField, Tooltip("AstralDeep/StarPoint")] private Material _stars;
        [SerializeField, Tooltip("AstralDeep/SystemLine")] private Material _lanes;
        [SerializeField, Tooltip("Lanes one jump from the player.")] private Material _nearLanes;
        [SerializeField, Tooltip("AstralDeep/SystemLine")] private Material _route;
        [SerializeField, Tooltip("AstralDeep/StarPoint, larger than the stars.")] private Material _routeStops;
        [SerializeField, Range(0f, 1f), Tooltip("Brightness of stars and lanes Far Jumps or more from the player, times the material colour. One jump away is full.")]
        private float _farBrightness = 0.25f;
        [SerializeField, Min(2)] private int _farJumps = 4;
        #endregion

        #region State
        private GalaxyDatabase _database;
        private GalaxyLanes _network;
        private MeshFilter _near;
        private MeshFilter _allStars;
        private MeshFilter _allLanes;
        private Color[] _starColors;
        private MeshFilter _routeLine;
        private MeshFilter _stops;
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
                Destroy(filter.sharedMesh);
        }
        #endregion

        #region Public API
        public void Build(GalaxyDatabase database, GalaxyLanes lanes)
        {
            _database = database;
            _network = lanes;

            var positions = new Vector3[database.Count];
            var colors = _starColors = new Color[database.Count];
            for (int i = 0; i < database.Count; i++)
            {
                positions[i] = database.Get(i).MapPosition;
                colors[i] = ColorUtility.TryParseHtmlString(database.Get(i).Star?.Color, out Color color) ? color : Color.white;
            }

            var ends = new Vector3[lanes.Lanes.Count * 2];
            for (int i = 0; i < lanes.Lanes.Count; i++)
            {
                ends[i * 2] = positions[lanes.Lanes[i].x];
                ends[i * 2 + 1] = positions[lanes.Lanes[i].y];
            }

            _allLanes = Add("Lanes", SystemLineMesh.CreateSegments("Lanes", ends, Color.white), _lanes);
            _near = Add("NearLanes", new Mesh(), _nearLanes);
            _allStars = Add("Stars", CreatePoints("Stars", positions, colors), _stars);
            _routeLine = Add("Route", new Mesh(), _route);
            _stops = Add("RouteStops", new Mesh(), _routeStops);
        }

        /// <summary>Puts the focus around the player's system: its lanes stand out, the rest fades with the jumps away.</summary>
        public void ShowHome(int system)
        {
            DimByJumps(system);

            IReadOnlyList<int> neighbours = _network.Neighbours(system);
            var ends = new Vector3[neighbours.Count * 2];
            for (int i = 0; i < neighbours.Count; i++)
            {
                ends[i * 2] = _database.Get(system).MapPosition;
                ends[i * 2 + 1] = _database.Get(neighbours[i]).MapPosition;
            }

            Replace(_near, SystemLineMesh.CreateSegments("NearLanes", ends, Color.white));
        }

        /// <summary>Highlights the systems in order; an empty list clears the highlight.</summary>
        public void ShowRoute(IReadOnlyList<int> path)
        {
            var points = new Vector3[path.Count];
            var colors = new Color[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                points[i] = _database.Get(path[i]).MapPosition;
                colors[i] = Color.white;
            }

            Replace(_routeLine, path.Count > 1 ? SystemLineMesh.Create("Route", points, Color.white) : new Mesh());
            Replace(_stops, CreatePoints("RouteStops", points, colors));
        }
        #endregion

        #region Private Methods
        // Both meshes hold four vertices per star or lane, in list order.
        private void DimByJumps(int home)
        {
            int[] jumps = _network.JumpsFrom(home);
            var stars = new Color[jumps.Length * 4];
            for (int i = 0; i < stars.Length; i++)
            {
                Color color = _starColors[i / 4];
                color.a *= Brightness(jumps[i / 4]);
                stars[i] = color;
            }
            _allStars.sharedMesh.colors = stars;

            var lanes = new Color[_network.Lanes.Count * 4];
            for (int i = 0; i < lanes.Length; i++)
            {
                Vector2Int lane = _network.Lanes[i / 4];
                lanes[i] = new Color(1f, 1f, 1f, Brightness(Mathf.Min(jumps[lane.x], jumps[lane.y])));
            }
            _allLanes.sharedMesh.colors = lanes;
        }

        private float Brightness(int jumps) => Mathf.Lerp(1f, _farBrightness, Mathf.InverseLerp(1f, _farJumps, jumps));

        private MeshFilter Add(string name, Mesh mesh, Material material) =>
            SystemLineMesh.CreateLine(name, transform, mesh, material).GetComponent<MeshFilter>();

        private static void Replace(MeshFilter filter, Mesh mesh)
        {
            Destroy(filter.sharedMesh);
            filter.sharedMesh = mesh;
        }

        // One quad per point; the shader turns it to the camera and sizes it.
        private static Mesh CreatePoints(string name, Vector3[] points, Color[] colors)
        {
            var corners = new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };
            var vertices = new Vector3[points.Length * 4];
            var vertexColors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = points[i / 4];
                vertexColors[i] = colors[i / 4];
                uv[i] = corners[i % 4];
                indices[i] = i;
            }

            var mesh = new Mesh { name = name, vertices = vertices, colors = vertexColors, uv = uv };
            mesh.SetIndices(indices, MeshTopology.Quads, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e9f);
            return mesh;
        }
        #endregion
    }
}
