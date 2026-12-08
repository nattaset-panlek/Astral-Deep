using AstralDeep.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using AstralDeep.Data;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Builds a galaxy's star, planets and moons at real size and draws them in scaled space: a copy of the system shrunk by
    /// <see cref="Scale"/>, seen by its own camera behind the ship's. Sizes and distances shrink together, so every body
    /// looks exactly as big as it would at full size. Children take this object's layer, which only the scaled camera sees.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SolarSystemBuilder : MonoBehaviour
    {
        #region Constants
        /// <summary>Scaled-space units per metre: 1 unit = 1,000 km.</summary>
        public const double Scale = 1e-6;

        private const int OrbitSegments = 1024;
        private static readonly int StarPositionId = Shader.PropertyToID("_StarPositionWS");
        private static readonly int StarColorId = Shader.PropertyToID("_StarColor");
        private static readonly int StarIntensityId = Shader.PropertyToID("_StarIntensity");
        private static readonly int MaxOctavesId = Shader.PropertyToID("_PlanetMaxOctaves");
        private const float MaxOctaves = 8f;
        #endregion

        #region Inspector
        [Header("Models (surface 1 unit across)")]
        [SerializeField] private PlanetModel _starPrefab;
        [SerializeField, Tooltip("Rocky planets and moons.")]
        private PlanetModel _rockyPrefab;
        [SerializeField] private PlanetModel _gasPrefab;

        [Header("Look (each body's pattern and colour come from its seed)")]
        [SerializeField, Tooltip("Colour ramps the seed picks from. Empty = the built-in defaults.")]
        private PlanetPaletteSet _paletteSet;
        [SerializeField, Tooltip("Shared by every water-bearing planet. All cloud style settings come from this material.")]
        private Material _cloudMaterial;

        [Header("Nebulae (each cloud's shape comes from its seed)")]
        [SerializeField, Tooltip("A 1 unit cube; the gas fills the sphere inside it.")]
        private MeshRenderer _nebulaPrefab;
        [SerializeField, Tooltip("Colour styles the seed picks from. Must use the AstralDeep/NebulaVolume shader.")]
        private Material[] _nebulaMaterials = Array.Empty<Material>();

        [Header("Orbit Lines")]
        [SerializeField, Tooltip("Must use the AstralDeep/SystemLine shader: width, dashes and fade are set there.")]
        private Material _orbitLineMaterial;
        [SerializeField] private Color _orbitLineColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField, Tooltip("The system boundary ring: ships may not fly past it.")]
        private Color _boundaryColor = new Color(1f, 0.4f, 0.4f, 0.5f);
        #endregion

        #region State
        private readonly List<CelestialBody> _bodies = new List<CelestialBody>();
        private readonly List<Transform> _visuals = new List<Transform>();
        private readonly List<(Transform Cloud, double3 Position)> _nebulae = new List<(Transform, double3)>();
        private Transform _orbits;
        private Transform _satelliteOrbits;
        private SpaceObject _satelliteCenter;
        private readonly List<PlanetModel> _models = new List<PlanetModel>();
        private readonly List<int> _tiers = new List<int>();
        private PlanetRampCache _ramps;
        private PlanetPaletteSet _defaultPaletteSet;
        private float _starIntensity = 1f;
        #endregion

        #region Properties
        /// <summary>The star first, then each planet followed by its moons.</summary>
        public IReadOnlyList<CelestialBody> Bodies => _bodies;

        /// <summary>The scaled-space object drawing each body, in the same order as <see cref="Bodies"/>.</summary>
        public IReadOnlyList<Transform> Visuals => _visuals;

        public bool IsBuilt => _bodies.Count > 0;

        /// <summary>The colour of the light this system's star gives; the ship's sun light uses it too.</summary>
        public Color StarLightColor { get; private set; } = Color.white;
        #endregion

        #region Public API
        /// <summary>Clears any previous system and builds the given galaxy's.</summary>
        public void Build(GalaxyData galaxy)
        {
            if (galaxy == null)
                throw new ArgumentNullException(nameof(galaxy));

            Clear();
            StarData star = galaxy.Star ?? new StarData { Name = galaxy.Name };
            _bodies.AddRange(SystemLayout.Create(star));
            // Only the spin is rolled here; it is cosmetic, but seeded so a system looks the same every visit.
            var random = new Random(GetSeed(galaxy));

            foreach (CelestialBody body in _bodies)
                _visuals.Add(CreateVisual(body, (float)(random.NextDouble() * 0.25 + 0.05)));

            foreach (NebulaData nebula in star.Nebulae)
                _nebulae.Add((CreateNebula(nebula), SystemLayout.PositionOf(nebula)));

            _orbits = CreateChild("Orbits").transform;
            _satelliteOrbits = CreateChild("SatelliteOrbits").transform;
            foreach (CelestialBody body in _bodies)
            {
                if (body is Planet)
                    CreateRing(_orbits, $"Orbit {body.Name}", math.length(body.Position.xz), _orbitLineColor);
            }
        }

        /// <summary>
        /// Places scaled space around a camera at the given system position: the scaled camera sits at (0,0,0) and every
        /// body is put relative to it, so the bodies near the camera keep full float precision.
        /// </summary>
        public void Sync(double3 cameraPosition)
        {
            for (int i = 0; i < _bodies.Count; i++)
                _visuals[i].position = ToScaled(_bodies[i].Position - cameraPosition);

            foreach ((Transform cloud, double3 position) in _nebulae)
                cloud.position = ToScaled(position - cameraPosition);

            Vector3 star = ToScaled(-cameraPosition);
            _orbits.position = star;
            if (_satelliteCenter != null)
                _satelliteOrbits.position = ToScaled(_satelliteCenter.Position - cameraPosition);
            Shader.SetGlobalVector(StarPositionId, star);
        }

        /// <summary>
        /// Picks each body's detail tier for this frame and applies it. Call after <see cref="Sync"/> and after the scaled
        /// camera has its rotation and field of view.
        /// </summary>
        public void UpdateLod(Camera scaledCamera)
        {
            Shader.SetGlobalColor(StarColorId, StarLightColor);
            Shader.SetGlobalFloat(StarIntensityId, _starIntensity);
            Shader.SetGlobalFloat(MaxOctavesId, MaxOctaves);

            float nearestSurface = float.MaxValue;
            for (int i = 0; i < _models.Count; i++)
            {
                Vector3 centre = _visuals[i].position;
                float radius = (float)(_bodies[i].Radius * Scale);
                nearestSurface = Mathf.Min(nearestSurface, Vector3.Distance(scaledCamera.transform.position, centre) - radius);
                Vector3 viewport = scaledCamera.WorldToViewportPoint(centre);
                float ndc = viewport.z > 0f ? new Vector2(viewport.x - 0.5f, viewport.y - 0.5f).magnitude * 2f : 2f;
                PlanetLodState lod = PlanetRenderRange.Evaluate(radius, Vector3.Distance(scaledCamera.transform.position, centre),
                    scaledCamera.fieldOfView, scaledCamera.pixelHeight, ndc, false, 1f, MaxOctaves, _tiers[i]);
                _tiers[i] = lod.DetailLevel;
                _models[i].ApplyLodState(lod, centre, radius);
            }

            // Close to a surface the near plane must come in or it cuts the sphere; farther out it stays at 100 km for depth precision.
            scaledCamera.nearClipPlane = Mathf.Clamp(nearestSurface * 0.5f, 0.002f, 0.1f);
        }

        /// <summary>Draws the system boundary ring around the star, radius in metres. Call after Build.</summary>
        public void ShowBoundary(double radius) => CreateRing(_orbits, "Boundary", radius, _boundaryColor);

        /// <summary>
        /// Draws the orbit of every target that circles the given body, or none with null. Planets are left out: their orbits always show.
        /// Cheap to call every frame; it only rebuilds when the body changes.
        /// </summary>
        public void ShowSatelliteOrbits(SpaceObject center, IReadOnlyList<SpaceObject> targets)
        {
            if (center == _satelliteCenter)
                return;

            ClearRings(_satelliteOrbits);
            _satelliteCenter = center;
            if (center == null)
                return;
            foreach (SpaceObject target in targets)
            {
                if (target.Parent == center && target is not Planet)
                    CreateRing(_satelliteOrbits, $"Orbit {target.Name}", math.length((target.Position - center.Position).xz), _orbitLineColor);
            }
        }

        /// <summary>Destroys everything this builder created.</summary>
        public void Clear()
        {
            ClearRings(_orbits);
            ClearRings(_satelliteOrbits);

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                child.SetActive(false);
                DestroyEitherMode(child);
            }

            _bodies.Clear();
            _visuals.Clear();
            _nebulae.Clear();
            _models.Clear();
            _tiers.Clear();
            _orbits = null;
            _satelliteOrbits = null;
            _satelliteCenter = null;
        }
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            _ramps?.Dispose();
            if (_defaultPaletteSet != null)
                DestroyEitherMode(_defaultPaletteSet);
        }
        #endregion

        #region Private Methods
        private Transform CreateVisual(CelestialBody body, float spin)
        {
            PlanetModel prefab = body is Star ? _starPrefab : body is Planet { IsGas: true } ? _gasPrefab : _rockyPrefab;
            // No prefab (tests, unwired scene): an empty stand-in keeps the layout and the names.
            PlanetModel model = prefab != null ? Instantiate(prefab, transform, false) : CreateChild(body.Name).AddComponent<PlanetModel>();
            model.name = body.Name;
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = gameObject.layer;
            model.transform.localScale = Vector3.one * (float)(body.Radius * 2d * Scale);
            model.gameObject.AddComponent<CelestialSpin>().Initialize(spin);
            Paint(model, body);
            _models.Add(model);
            _tiers.Add(0);
            return model.transform;
        }

        private Transform CreateNebula(NebulaData nebula)
        {
            // No prefab (tests, unwired scene): an empty stand-in, like the bodies.
            MeshRenderer cloud = _nebulaPrefab != null ? Instantiate(_nebulaPrefab, transform, false) : CreateChild(nebula.Name).AddComponent<MeshRenderer>();
            cloud.name = nebula.Name;
            cloud.gameObject.layer = gameObject.layer;
            cloud.transform.localScale = Vector3.one * (float)(nebula.RadiusKm * 1000d * 2d * Scale);
            NebulaLook.Paint(cloud, nebula.Seed, _nebulaMaterials);
            return cloud.transform;
        }

        private void Paint(PlanetModel model, CelestialBody body)
        {
            _ramps ??= new PlanetRampCache();
            PlanetPaletteSet set = _paletteSet;
            if (set == null)
                set = _defaultPaletteSet != null ? _defaultPaletteSet : _defaultPaletteSet = PlanetPaletteSet.CreateDefault();

            if (body is Star sun)
            {
                // The class ramp already has the colour; the data colour only leans it, or it would saturate twice.
                StarLook star = PlanetLookGenerator.GenerateStar(body.Seed, body.StarClass, Color.Lerp(Color.white, sun.Color, 0.35f));
                StarLightColor = Color.Lerp(Color.white, sun.Color, 0.5f);
                _starIntensity = star.LightIntensity;
                model.PaintStar(star, set, _ramps);
                return;
            }

            var planet = body as Planet;
            PlanetLook look = PlanetLookGenerator.Generate(body.Seed, body.Kind, planet?.IsGas ?? false, planet?.HasRing ?? false,
                body.OrbitAU, body.StarClass, planet?.HasWater);
            model.transform.localRotation = Quaternion.Euler(look.AxialTiltDegrees.x, 0f, look.AxialTiltDegrees.y);
            model.Paint(look, set, _ramps, _cloudMaterial);
        }

        private static void ClearRings(Transform rings)
        {
            if (rings == null)
                return;
            for (int i = rings.childCount - 1; i >= 0; i--)
            {
                GameObject ring = rings.GetChild(i).gameObject;
                DestroyEitherMode(ring.GetComponent<MeshFilter>().sharedMesh);
                DestroyEitherMode(ring);
            }
        }

        /// <summary>A circle of 1-pixel lines around the parent, so it stays thin at any distance.</summary>
        private void CreateRing(Transform parent, string ringName, double metres, Color color)
        {
            GameObject line = CreateChild(ringName);
            line.transform.SetParent(parent, false);
            line.AddComponent<MeshFilter>().sharedMesh = SystemLineMesh.CreateRing(ringName, (float)(metres * Scale), OrbitSegments, color);
            line.AddComponent<MeshRenderer>().sharedMaterial = _orbitLineMaterial;
        }

        private GameObject CreateChild(string objectName)
        {
            var go = new GameObject(objectName) { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            return go;
        }

        internal static Vector3 ToScaled(double3 metres)
        {
            double3 scaled = metres * Scale;
            return new Vector3((float)scaled.x, (float)scaled.y, (float)scaled.z);
        }

        private static int GetSeed(GalaxyData galaxy)
        {
            return int.TryParse(galaxy.Seed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed) ? seed : galaxy.Index;
        }

        private static void DestroyEitherMode(Object target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
        #endregion
    }
}
