using AstralDeep.Core;
using AstralDeep.SystemView;
using UnityEngine;

namespace AstralDeep.Sandbox
{
    /// <summary>
    /// Test stage for the procedural planet and nebula shaders: one sphere per biome, one cloud per nebula colour style behind them,
    /// a star you can swing around them, and seed / octave controls. Looks come from PlanetLookGenerator and NebulaLook, so the
    /// seed buttons show what the game would draw for that seed.
    /// </summary>
    public sealed class PlanetSandboxBench : MonoBehaviour
    {
        #region Constants
        private static readonly string[] BiomeNames = { "Rocky", "Desert", "Ice", "Lava", "Moon", "Gas", "Star" };
        private const int NebulaSolo = 7; // the "show only" number after the last body
        private static readonly int StarPositionId = Shader.PropertyToID("_StarPositionWS");
        private static readonly int StarColorId = Shader.PropertyToID("_StarColor");
        private static readonly int StarIntensityId = Shader.PropertyToID("_StarIntensity");
        private static readonly int MaxOctavesId = Shader.PropertyToID("_PlanetMaxOctaves");
        #endregion

        #region Inspector
        [SerializeField] private Material _rockyMaterial;
        [SerializeField] private Material _gasMaterial;
        [SerializeField] private Material _ringMaterial;
        [SerializeField] private Material _atmosphereMaterial;
        [SerializeField] private Material _starMaterial;
        [SerializeField] private Material _coronaMaterial;
        private int _starClass = 4; // O B A F G K M = 0..6
        [SerializeField] private MeshRenderer _nebulaPrefab;
        [SerializeField, Tooltip("Same order as SolarSystemBuilder in Game.unity, or a seed gets another colour here than in the game.")]
        private Material[] _nebulaMaterials = System.Array.Empty<Material>();
        [SerializeField, Tooltip("Cloud diameter in metres.")] private float _nebulaDiameter = 18f;
        [SerializeField] private Vector3 _nebulaRowCenter = new Vector3(0f, 12f, 66f);
        [SerializeField] private OrbitCamera _camera;
        [SerializeField, Tooltip("Sphere diameter in metres.")] private float _diameter = 8f;
        [SerializeField] private float _spacing = 10.5f;
        [SerializeField] private Vector3 _rowCenter = new Vector3(0f, 10f, 40f);
        [SerializeField] private float _starDistance = 400f;
        #endregion

        #region State
        private readonly Transform[] _roots = new Transform[BiomeNames.Length];
        private readonly PlanetModel[] _models = new PlanetModel[BiomeNames.Length];
        private MeshRenderer[] _nebulae = System.Array.Empty<MeshRenderer>();
        private int[] _nebulaSeeds;
        private Mesh _ringMesh;
        private readonly PlanetLook[] _looks = new PlanetLook[BiomeNames.Length];
        private PlanetPaletteSet _set;
        private PlanetRampCache _cache;
        private int _looksSeed = int.MinValue;
        private int _paintedClass = -1;
        private int _seed = 1;
        private float _starAngle = 35f;
        private float _starElevation = 15f;
        private float _maxOctaves = 8f;
        private int _solo = -1;
        private float _lockAhead; // > 0: the solo planet floats in front of the camera at this many radii, so it can fill the screen
        private readonly int[] _tiers = new int[BiomeNames.Length];
        private readonly PlanetLodState[] _lod = new PlanetLodState[BiomeNames.Length];
        private readonly FrameTiming[] _timings = new FrameTiming[1];
        private float _gpuMs;
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            _set = PlanetPaletteSet.CreateDefault();
            _cache = new PlanetRampCache();
            _ringMesh = PlanetRingMesh.Create();
            for (int i = 0; i < BiomeNames.Length; i++)
            {
                var root = new GameObject("Planet_" + BiomeNames[i]).transform;
                root.SetParent(transform, false);
                root.position = _rowCenter + Vector3.right * ((i - (BiomeNames.Length - 1) * 0.5f) * _spacing);
                root.localScale = Vector3.one * _diameter;
                bool star = i == 6;
                Renderer surface = CreateSphere("Surface", root, star ? _starMaterial : i == 5 ? _gasMaterial : _rockyMaterial);
                Renderer atmosphere = CreateSphere("Atmosphere", root, star ? _coronaMaterial : _atmosphereMaterial);
                var ringGo = new GameObject("Ring");
                ringGo.transform.SetParent(root, false);
                ringGo.AddComponent<MeshFilter>().sharedMesh = _ringMesh;
                Renderer ring = ringGo.AddComponent<MeshRenderer>();
                ring.sharedMaterial = _ringMaterial;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                atmosphere.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _models[i] = root.gameObject.AddComponent<PlanetModel>();
                _models[i].Initialize(surface, ring, atmosphere);
                _roots[i] = root;
            }
            if (_nebulaPrefab != null)
            {
                _nebulae = new MeshRenderer[_nebulaMaterials.Length];
                _nebulaSeeds = new int[_nebulae.Length];
                for (int i = 0; i < _nebulae.Length; i++)
                {
                    _nebulae[i] = Instantiate(_nebulaPrefab, transform, false);
                    _nebulae[i].name = _nebulaMaterials[i].name;
                    _nebulae[i].transform.position = _nebulaRowCenter + Vector3.right * ((i - (_nebulae.Length - 1) * 0.5f) * _nebulaDiameter);
                    _nebulae[i].transform.localScale = Vector3.one * _nebulaDiameter;
                }
            }
            if (_camera != null)
                _camera.FocusOn(_rowCenter);
        }

        private void OnDestroy()
        {
            if (_ringMesh != null)
                Destroy(_ringMesh);
            _cache?.Dispose();
            if (_set != null)
                Destroy(_set);
        }

        private void Update()
        {
            Quaternion toStar = Quaternion.Euler(-_starElevation, _starAngle, 0f);
            Shader.SetGlobalVector(StarPositionId, _rowCenter + toStar * Vector3.forward * -_starDistance);
            Shader.SetGlobalColor(StarColorId, new Color(1f, 0.93f, 0.8f));
            Shader.SetGlobalFloat(StarIntensityId, 1.15f);
            Shader.SetGlobalFloat(MaxOctavesId, _maxOctaves);

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timings) > 0 && _timings[0].gpuFrameTime > 0d)
                _gpuMs = Mathf.Lerp(_gpuMs, (float)_timings[0].gpuFrameTime, 0.1f);

            if (_looksSeed != _seed)
                PaintNebulae();
            foreach (MeshRenderer cloud in _nebulae)
                cloud.gameObject.SetActive(_solo < 0 || _solo == NebulaSolo);

            for (int i = 0; i < _roots.Length; i++)
            {
                bool shown = _solo < 0 || _solo == i;
                _roots[i].gameObject.SetActive(shown);
                if (!shown)
                    continue;
                Place(i);
                EvaluateLod(i);
                Apply(i);
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 300, 410), GUI.skin.box);
            GUILayout.Label($"Planet bench  seed {_seed}  octaves {_maxOctaves:0}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Seed -")) _seed--;
            if (GUILayout.Button("Seed +")) _seed++;
            if (GUILayout.Button("Random")) _seed = Random.Range(0, 99999);
            GUILayout.EndHorizontal();
            GUILayout.Label("Star angle");
            _starAngle = GUILayout.HorizontalSlider(_starAngle, -180f, 180f);
            GUILayout.Label("Star elevation");
            _starElevation = GUILayout.HorizontalSlider(_starElevation, -80f, 80f);
            GUILayout.Label("Max octaves");
            _maxOctaves = GUILayout.HorizontalSlider(_maxOctaves, 1f, 12f);
            GUILayout.Label("Size preset (diameter m)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hero")) { _diameter = 30f; _lockAhead = 1.6f; if (_solo < 0 || _solo == NebulaSolo) _solo = 2; }
            if (GUILayout.Button("Mid")) { _diameter = 3f; _lockAhead = 0f; }
            if (GUILayout.Button("Far")) { _diameter = 0.5f; _lockAhead = 0f; }
            if (GUILayout.Button("Dot")) { _diameter = 0.1f; _lockAhead = 0f; }
            if (GUILayout.Button("Row")) { _diameter = 8f; _lockAhead = 0f; }
            GUILayout.EndHorizontal();
            GUILayout.Label($"Star class {"OBAFGKM"[_starClass]}");
            _starClass = Mathf.RoundToInt(GUILayout.HorizontalSlider(_starClass, 0f, 6f));
            GUILayout.Label("Look settings: SystemView/Materials/Planet, Nebula");
            GUILayout.Label("Show only");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("All")) SoloTo(-1, _rowCenter);
            for (int i = 0; i < BiomeNames.Length; i++)
                if (GUILayout.Button(BiomeNames[i].Substring(0, 2))) SoloTo(i, _rowCenter);
            if (GUILayout.Button("Ne")) SoloTo(NebulaSolo, _nebulaRowCenter);
            GUILayout.EndHorizontal();
            GUILayout.Label(_gpuMs > 0f ? $"GPU frame {_gpuMs:0.00} ms" : "GPU frame: not available");
            GUILayout.EndArea();

            Camera cam = Camera.main;
            for (int i = 0; cam != null && i < _roots.Length; i++)
            {
                if (!_roots[i].gameObject.activeSelf)
                    continue;
                Vector3 view = cam.WorldToScreenPoint(_roots[i].position);
                if (view.z > 0f)
                    GUI.Label(new Rect(view.x - 60f, Screen.height - view.y - 10f, 140f, 22f), $"{BiomeNames[i]}  {_lod[i].ScreenPixels:0}px  T{_lod[i].DetailLevel}");
            }
            for (int i = 0; cam != null && i < _nebulae.Length; i++)
            {
                if (!_nebulae[i].gameObject.activeSelf)
                    continue;
                Vector3 view = cam.WorldToScreenPoint(_nebulae[i].transform.position + Vector3.down * (_nebulaDiameter * 0.3f));
                if (view.z > 0f)
                    GUI.Label(new Rect(view.x - 80f, Screen.height - view.y - 10f, 180f, 22f), $"{_nebulae[i].name}  seed {_nebulaSeeds[i]}");
            }
        }
        #endregion

        #region Public API
        /// <summary>Sets the sphere size and which biome shows (-1 = all). The GUI buttons use the same fields; this is for scripted measuring.</summary>
        public void SetPreset(float diameter, int solo, float maxOctaves, float lockAhead = 0f)
        {
            _lockAhead = lockAhead;
            _diameter = diameter;
            _solo = solo;
            _maxOctaves = maxOctaves;
        }

        public float GpuMilliseconds => _gpuMs;
        public float ScreenPixels(int biome) => _lod[biome].ScreenPixels;
        public int Tier(int biome) => _lod[biome].DetailLevel;
        #endregion

        #region Private Methods
        private void SoloTo(int solo, Vector3 focus)
        {
            // Only move the camera when switching between the planet row and the nebula row.
            if (_camera != null && (solo == NebulaSolo) != (_solo == NebulaSolo))
            {
                _camera.FocusOn(focus);
                _camera.JumpTo(solo == NebulaSolo ? _nebulaDiameter * 2.5f : 25f, solo == NebulaSolo ? 5f : 25f);
            }
            _solo = solo;
        }

        /// <summary>For each style, the first seed from the bench seed on that the game would draw in it, so every style shows at once.</summary>
        private void PaintNebulae()
        {
            for (int i = 0; i < _nebulae.Length; i++)
            {
                int seed = _seed * 2003;
                while (NebulaLook.FromSeed(seed).StyleIndex(_nebulae.Length) != i)
                    seed++;
                _nebulaSeeds[i] = seed;
                NebulaLook.Paint(_nebulae[i], seed, _nebulaMaterials);
            }
        }

        private void Place(int i)
        {
            float spacing = Mathf.Max(_spacing * _diameter / 8f, _diameter * 1.3f);
            Camera cam = Camera.main;
            if (_lockAhead > 0f && _solo >= 0 && cam != null)
            {
                _roots[i].position = cam.transform.position + cam.transform.forward * (_diameter * 0.5f * _lockAhead);
                _roots[i].localScale = Vector3.one * _diameter;
                return;
            }
            _roots[i].position = _rowCenter + Vector3.right * ((_solo < 0 ? i - (BiomeNames.Length - 1) * 0.5f : 0f) * spacing);
            _roots[i].localScale = Vector3.one * _diameter;
        }

        private void EvaluateLod(int i)
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;
            Vector3 center = _roots[i].position;
            Vector3 viewport = cam.WorldToViewportPoint(center);
            float ndc = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f).magnitude * 2f;
            _lod[i] = PlanetRenderRange.Evaluate(_diameter * 0.5f, Vector3.Distance(cam.transform.position, center), cam.fieldOfView, Screen.height,
                ndc, _solo == i, 1f, _maxOctaves, _tiers[i]);
            _tiers[i] = _lod[i].DetailLevel;
        }

        /// <summary>Finds a seed from the bench seed on whose look comes out as the wanted biome, so every biome shows at once.</summary>
        private PlanetLook FindLook(int biomeSlot)
        {
            // Biome slots: 0 Rocky 1 Desert 2 Ice 3 Lava 4 Moon 5 Gas. Orbit and star pick the light zone; the bench seed picks the planet.
            if (biomeSlot == 5)
                return PlanetLookGenerator.Generate(_seed, CelestialKind.Planet, true, true, 5.0, "G");
            PlanetBiome wanted = biomeSlot switch { 1 => PlanetBiome.Desert, 2 => PlanetBiome.Ice, 3 => PlanetBiome.Lava, 4 => PlanetBiome.Moon, _ => PlanetBiome.Rocky };
            CelestialKind kind = wanted == PlanetBiome.Moon ? CelestialKind.Moon : CelestialKind.Planet;
            double orbit = wanted == PlanetBiome.Lava ? 0.3 : wanted == PlanetBiome.Ice ? 8.0 : 1.0;
            bool ring = biomeSlot == 0; // the rocky ring shows in the bench
            for (int k = 0; k < 2000; k++)
            {
                PlanetLook look = PlanetLookGenerator.Generate(_seed * 2003 + k, kind, false, ring, orbit, "G");
                if (look.Biome == wanted)
                    return look;
            }
            return PlanetLookGenerator.Generate(_seed, kind, false, ring, orbit, "G");
        }

        private Renderer CreateSphere(string name, Transform parent, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshFilter>().sharedMesh = ProceduralSphereMesh.ForTier(0); // PlanetModel swaps it by tier
            go.transform.localScale = Vector3.one; // the mesh is already 1 unit across, the primitive's was 1 too
            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private void Apply(int i)
        {
            if (_looksSeed != _seed || _paintedClass != _starClass)
            {
                for (int k = 0; k < _looks.Length; k++)
                {
                    if (k == 6)
                    {
                        _models[k].PaintStar(PlanetLookGenerator.GenerateStar(_seed, "OBAFGKM".Substring(_starClass, 1), Color.white), _set, _cache);
                        continue;
                    }
                    _looks[k] = FindLook(k);
                    _models[k].Paint(_looks[k], _set, _cache);
                }
                _looksSeed = _seed;
                _paintedClass = _starClass;
            }
            _models[i].ApplyLodState(_lod[i], _roots[i].position, _diameter * 0.5f);
        }

        #endregion
    }
}
