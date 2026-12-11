using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.Ships;
using AstralDeep.SystemView;
using Unity.Mathematics;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace AstralDeep.Showcase
{
    /// <summary>
    /// Still frames for the decks: real targets of the home system, the camera set straight on the OrbitCamera, the HUD
    /// hidden, a showcase grade and rim light added for the shot only. Nothing is saved to a scene or an asset.
    /// Run: ShowcaseDirector.Run("S_station,S_ship") (one scouting sheet of angles per subject, PNG in Docs/Showcase/deck/unity).
    /// </summary>
    public static partial class ShowcaseDirector
    {
        #region Constants
        private static readonly string[] StillNames = { "S_station_hero", "S_station_key", "S_ship_rings", "S_planet", "S_nebula", "S_rift", "S_ships", "S_nebulae", "S_planets" };
        private const int StillWidth = 3840;
        private const int StillHeight = 2160;
        #endregion

        #region State
        private static GameObject _grade;
        private static Light _rim;
        private static Material _sky;
        private static Material _savedSky;
        private static CameraClearFlags? _savedClear;
        #endregion

        #region Properties
        private static string StillFolder =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs", "Showcase", "deck", "unity");
        private static string StarfieldPath =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs", "Showcase", "deck", "unity_sky", "starfield.png");
        #endregion

        #region Public API
        [UnityEditor.MenuItem("Astral Deep/Showcase/Shoot Deck Stills")]
        public static void ShootStills() => Run(string.Join(",", StillNames));
        #endregion

        #region Stills
        /// <summary>How one frame is made (cinematography-lighting-director spec in numbers).</summary>
        private struct Frame
        {
            public string Name;
            public Vector3 View;     // lens axis, world; heading of the camera
            public float Pitch;      // degrees, positive looks down
            public float Lens;       // mm on a 36x24 back
            public float Fill;       // subject's bounding sphere diameter as a share of frame height
            public Vector2 At;       // where the subject's centre lands, viewport 0..1
            public bool Rim;         // add the 9000 K rim at 160 deg
        }

        private static IEnumerator Still(string name) => name switch
        {
            "S_station_hero" => StationHero(),
            "S_station_key" => StationKey(),
            "S_ship_rings" => ShipRings(),
            "S_planet" => PlanetStill(),
            "S_nebula" => NebulaStill(),
            "S_rift" => RiftStill(),
            "S_ships" => ShipsStill(),
            "S_nebulae" => NebulaeStill(),
            "S_planets" => PlanetsStill(),
            _ => throw new ArgumentException($"No still called {name}."),
        };

        // WS, 85 mm, eye-level +6 deg: the station on the right third, its planet filling the left behind it; star at
        // ~100 deg camera-left as a hard key, rim 9000 K from behind for the hull edges.
        private static IEnumerator StationHero()
        {
            int station = BigStation();
            SpaceObject planet = _world[station].Parent ?? throw new InvalidOperationException("Station has no planet.");
            yield return FocusTarget(station, StationSide(station));
            Vector3 toPlanet = Direction(planet.Position - _world[station].Position);
            foreach (float swing in new[] { -12f, -6f })
                yield return Shoot(StationBounds(station), new Frame
                {
                    Name = $"S_station_hero_s{swing:0}", View = Quaternion.Euler(0f, swing, 0f) * toPlanet, Pitch = 6f,
                    Lens = 85f, Fill = 1.0f, At = new Vector2(swing < 0f ? 0.64f : 0.36f, 0.46f), Rim = true,
                });
        }

        // MS, 50 mm, high angle 18 deg: 3/4 key from the star at 45-70 deg, 8:1 (no fill), station centred low.
        private static IEnumerator StationKey()
        {
            int station = BigStation();
            yield return FocusTarget(station, StationSide(station));
            foreach (float angle in new[] { 45f, 70f })
                yield return Shoot(StationBounds(station), new Frame
                {
                    Name = $"S_station_key_a{angle:0}", View = Quaternion.Euler(0f, angle, 0f) * SunAt(station), Pitch = 18f,
                    Lens = 50f, Fill = 1.25f, At = new Vector2(0.5f, 0.47f), Rim = true,
                });
        }

        // MCU on the ship, 100 mm: ship on the left third, nose 3/4 toward the lens; ringed planet behind, terminator
        // at ~70-110 deg from the lens axis; rim from behind separates the dark hull from the rings.
        private static IEnumerator ShipRings()
        {
            int planet = IndexOf(t => t is Planet p && p.HasRing);
            if (planet < 0)
                throw new InvalidOperationException("No ringed planet in the home system.");
            double r = _world[planet].Radius;
            foreach ((float angle, double away) in new[] { (70f, 4d), (100f, 6d) })
            {
                Vector3 view = Quaternion.Euler(0f, angle, 0f) * SunAt(planet);
                double3 at = _world[planet].Position - Metres(view) * (r * away);
                yield return Flight(at, Quaternion.Euler(0f, 145f, 0f) * view); // nose back toward the camera, 35 deg off
                yield return Wait(3f);
                foreach (float fill in new[] { 1.0f, 0.7f })
                    yield return Shoot(ShipBounds(), new Frame
                    {
                        Name = $"S_ship_rings_a{angle:0}_d{away:0}_f{fill * 100:0}",
                        View = Quaternion.Euler(0f, 10f, 0f) * view, Pitch = 7f, Lens = 100f, Fill = fill,
                        At = new Vector2(0.34f, 0.44f), Rim = true,
                    });
            }
        }

        // WS of the ringed planet as a crescent: the star 120-140 deg behind, lens 50 mm, planet on the right third.
        private static IEnumerator PlanetStill()
        {
            int planet = IndexOf(t => t is Planet p && p.HasRing);
            yield return FocusTarget(planet, SunAt(planet));
            float radius = (float)_world[planet].Radius;
            foreach (float angle in new[] { 120f, 140f })
                yield return Shoot(null, new Frame
                {
                    Name = $"S_planet_a{angle:0}", View = Quaternion.Euler(0f, angle, 0f) * SunAt(planet), Pitch = 22f,
                    Lens = 50f, Fill = 0.0f, At = new Vector2(0.62f, 0.5f), Rim = false,
                }, radius * 5.5f);
        }

        // The nebula as the player sees it: focused from the spawn (the game fits the view), turned by mouse like the D4
        // tour, a frame at each stop. Flying next to it hung; JumpTo inside it is clamped to the cloud.
        private static IEnumerator NebulaStill()
        {
            int nebula = IndexOf(t => t is Nebula);
            if (nebula < 0)
                throw new InvalidOperationException("No nebula in the home system.");
            yield return Flight();
            FieldOf(View, "_menuTarget").SetValue(View, nebula);
            Call(View, "OnFlightCommand", FlightCommand.Focus);
            yield return Wait(3f);
            yield return Aim(LitFrom(nebula, 60f), 15f, 2f);
            yield return Wait(2f);
            yield return AsIs("S_nebula_a");
            yield return Move(new Vector2(40f, 0f), 0.8f, 4f);
            yield return Wait(2f);
            yield return AsIs("S_nebula_b");
        }

        // The rift in a real jump (the J1 run: route to the next system, J), framed by the game's own jump camera; frames
        // while the hole is open and the ship is pulled in.
        private static IEnumerator RiftStill()
        {
            Vector3 here = _manager.Database.Get(HomeSystem).MapPosition;
            int next = Enumerable.Range(0, _manager.Database.Count).Where(i => i != HomeSystem)
                .OrderBy(i => Vector3.Distance(here, _manager.Database.Get(i).MapPosition)).First();
            yield return Flight(setup: route => route.ActiveRoute = new[] { HomeSystem, next });
            yield return Press(UnityEngine.InputSystem.Key.J);
            float limit = Time.realtimeSinceStartup + 60f;
            while (Get<JumpRift>(View, "_rift") == null && Time.realtimeSinceStartup < limit)
                yield return null;
            if (Get<JumpRift>(View, "_rift") == null)
                throw new InvalidOperationException("No rift opened within 60 s.");
            // A series through the jump; the best moment is picked by eye (the clip's timing is the game's, not ours).
            for (int i = 0; i < 14; i++)
            {
                yield return AsIs($"S_rift_t{i:00}");
                yield return Wait(0.3f);
            }
        }

        // Every hull at full thrust by the ringed planet, plumes toward the lens side; then the same ship in warp.
        private static IEnumerator ShipsStill()
        {
            int planet = IndexOf(t => t is Planet p && p.HasRing);
            double r = _world[planet].Radius;
            Vector3 view = Quaternion.Euler(0f, 100f, 0f) * SunAt(planet);
            double3 at = _world[planet].Position - Metres(view) * (r * 6d);
            try
            {
                foreach (string id in new[] { "SHIP_S01", "SHIP_S02", "SHIP_S03" })
                {
                    _shipId = id;
                    // Heading 35 deg off the lens axis, away from the camera: the burning nozzles face the lens.
                    yield return Flight(at, Quaternion.Euler(0f, 35f, 0f) * view);
                    ShipTransform.GetComponent<Ship>().Throttle = 1f;
                    yield return Wait(14f); // up to top speed: the plume is full at MaxSpeed
                    yield return Shoot(ShipBounds(), new Frame
                    {
                        Name = $"S_thrust_{id}_a", View = Quaternion.Euler(0f, 8f, 0f) * view, Pitch = 9f, Lens = 85f,
                        Fill = 0.85f, At = new Vector2(0.4f, 0.42f), Rim = true,
                    });
                    yield return Shoot(ShipBounds(), new Frame
                    {
                        Name = $"S_thrust_{id}_b", View = Quaternion.Euler(0f, -28f, 0f) * view, Pitch = -4f, Lens = 50f,
                        Fill = 0.7f, At = new Vector2(0.64f, 0.55f), Rim = true,
                    });
                    // Warp to the ringed planet: the blue rays and the full burn.
                    Call(View, "StartWarp", _world[planet]);
                    float limit = Time.realtimeSinceStartup + 20f;
                    while (!View.Warp.IsActive && Time.realtimeSinceStartup < limit)
                        yield return null;
                    for (int i = 0; i < 4; i++)
                    {
                        yield return Wait(1.5f);
                        yield return AsIs($"S_warp_{id}_t{i}");
                    }
                }
            }
            finally
            {
                _shipId = null;
            }
        }

        // Nebulae of every colour style, each from the system nearest home that has one: close, the dense core on a third.
        private static IEnumerator NebulaeStill()
        {
            int styles = Get<Material[]>(Object.FindAnyObjectByType<SolarSystemBuilder>(), "_nebulaMaterials").Length;
            Vector3 home = _manager.Database.Get(HomeSystem).MapPosition;
            var picks = new List<(int system, string name, int style)>();
            for (int style = 0; style < styles && picks.Count < 4; style++)
            {
                var found = Enumerable.Range(0, _manager.Database.Count)
                    .OrderBy(i => Vector3.Distance(home, _manager.Database.Get(i).MapPosition))
                    .SelectMany(i => (_manager.Database.Get(i).Star?.Nebulae ?? new List<NebulaData>())
                        .Where(n => NebulaLook.FromSeed(n.Seed).StyleIndex(styles) == style).Select(n => (i, n.Name)))
                    .FirstOrDefault();
                if (found.Name != null)
                    picks.Add((found.i, found.Name, style));
            }
            Debug.Log($"Showcase nebulae: {styles} styles, picks {string.Join("; ", picks)}");
            List<SpaceObject> homeWorld = _world;
            try
            {
                foreach ((int system, string name, int style) in picks)
                {
                    _system = system;
                    yield return Flight();
                    _world = Get<List<SpaceObject>>(View, "_targets").ToList();
                    int nebula = IndexOf(t => t is Nebula && t.Name == name);
                    FieldOf(View, "_menuTarget").SetValue(View, nebula);
                    Call(View, "OnFlightCommand", FlightCommand.Focus);
                    yield return Wait(4f);
                    float fit = ActiveCamera().Distance;
                    // Rule of thirds, the cloud larger than the frame: core on the left or right third, lit side.
                    (float yaw, float pitch, float lens, float near, Vector2 at)[] frames =
                    {
                        (60f, 12f, 50f, 0.55f, new Vector2(0.33f, 0.4f)),
                        (100f, 20f, 85f, 0.7f, new Vector2(0.67f, 0.62f)),
                        (20f, -8f, 35f, 0.45f, new Vector2(0.67f, 0.36f)),
                    };
                    for (int k = 0; k < frames.Length; k++)
                    {
                        var f = frames[k];
                        yield return Shoot(null, new Frame
                        {
                            Name = $"S_neb_s{style}_{k}", View = LitFrom(nebula, f.yaw), Pitch = f.pitch, Lens = f.lens,
                            At = f.at, Rim = false,
                        }, fit * f.near);
                    }
                }
            }
            finally
            {
                _system = null;
                _world = homeWorld;
            }
        }

        // One planet of every kind (Earth-like = rocky with water), each from the nearest system that has one: a 3/4-lit
        // wide frame on a third, then a close frame on the lit limb.
        private static IEnumerator PlanetsStill()
        {
            Vector3 home = _manager.Database.Get(HomeSystem).MapPosition;
            var kinds = new (string tag, Func<PlanetData, PlanetLook, bool> match)[]
            {
                ("earth", (p, l) => l.Biome == PlanetBiome.Rocky && l.HasWater),
                ("rocky", (p, l) => l.Biome == PlanetBiome.Rocky && !l.HasWater),
                ("desert", (p, l) => l.Biome == PlanetBiome.Desert),
                ("ice", (p, l) => l.Biome == PlanetBiome.Ice),
                ("lava", (p, l) => l.Biome == PlanetBiome.Lava),
                ("gas", (p, l) => l.Biome == PlanetBiome.Gas && !p.Ring),
            };
            int[] order = Enumerable.Range(0, _manager.Database.Count)
                .OrderBy(i => Vector3.Distance(home, _manager.Database.Get(i).MapPosition)).ToArray();
            var picks = new List<(string tag, int system, string name)>();
            foreach (var kind in kinds)
            {
                foreach (int i in order)
                {
                    StarData star = _manager.Database.Get(i).Star;
                    PlanetData hit = star?.Planets.FirstOrDefault(p => kind.match(p, PlanetLookGenerator.Generate(p.Seed,
                        CelestialKind.Planet, p.PlanetType == SystemLayout.GasPlanetType, p.Ring, p.OrbitAU, star.Class, p.HasWater)));
                    if (hit == null)
                        continue;
                    picks.Add((kind.tag, i, hit.Name));
                    break;
                }
            }
            Debug.Log($"Showcase planets: {string.Join("; ", picks)}");
            List<SpaceObject> homeWorld = _world;
            try
            {
                foreach ((string tag, int system, string name) in picks)
                {
                    if (File.Exists(Path.Combine(StillFolder, $"S_pl_{tag}_limb.png")))
                        continue; // shot on an earlier run
                    _system = system;
                    yield return Flight();
                    _world = Get<List<SpaceObject>>(View, "_targets").ToList();
                    int planet = IndexOf(t => t is Planet && t.Name == name);
                    if (planet < 0)
                    {
                        Debug.LogWarning($"Showcase planets: {name} not found in system {system}.");
                        continue;
                    }
                    yield return FocusTarget(planet, SunAt(planet));
                    float radius = (float)_world[planet].Radius;
                    yield return Shoot(null, new Frame
                    {
                        Name = $"S_pl_{tag}_wide", View = Quaternion.Euler(0f, 28f, 0f) * SunAt(planet), Pitch = 14f,
                        Lens = 50f, At = new Vector2(0.64f, 0.5f),
                    }, radius * 4.2f);
                    yield return Shoot(null, new Frame
                    {
                        Name = $"S_pl_{tag}_limb", View = Quaternion.Euler(0f, 45f, 0f) * SunAt(planet), Pitch = 8f,
                        Lens = 85f, At = new Vector2(0.32f, 0.3f),
                    }, radius * 3.6f);
                }
                // A moon from home, half lit, with its planet behind.
                _system = null;
                _world = homeWorld;
                int moon = IndexOf(t => t is Moon);
                if (moon >= 0)
                {
                    yield return FocusTarget(moon, SunAt(moon));
                    yield return Shoot(null, new Frame
                    {
                        Name = "S_pl_moon_wide", View = Quaternion.Euler(0f, 40f, 0f) * SunAt(moon), Pitch = 10f, Lens = 50f,
                        At = new Vector2(0.36f, 0.5f),
                    }, (float)_world[moon].Radius * 4f);
                }
            }
            finally
            {
                _system = null;
                _world = homeWorld;
            }
        }

        /// <summary>A frame of whatever the game shows now: HUD hidden, the grade on, nothing moved. Pause holds the moment.</summary>
        private static IEnumerator AsIs(string name, bool pause = false)
        {
            Camera local = ActiveCamera().GetComponent<Camera>();
            Camera scaled = Get<Camera>(View, "_scaledCamera");
            List<Behaviour> hidden = HideHud();
            Grade(local, scaled, null);
            float scale = Time.timeScale;
            if (pause)
                Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture(name);
            Time.timeScale = scale;
            Ungrade(scaled);
            foreach (Behaviour h in hidden)
                h.enabled = true;
        }

        private static IEnumerator FocusTarget(int target, Vector3 from)
        {
            yield return Flight(_world[target].Position - Metres(from) * (_world[target].Radius * 3d + 2000d), from);
            yield return Wait(4f); // stations stream in, planet LOD settles
            FieldOf(View, "_menuTarget").SetValue(View, target);
            Call(View, "OnFlightCommand", FlightCommand.Focus);
            yield return Wait(3f);
        }

        /// <summary>
        /// One frame. The subject's bounds (local scene) set the distance from Fill; a lens shift, the same on the local and the
        /// scaled-space camera so both layers stay registered, puts its centre at At. Without bounds, distance is given.
        /// </summary>
        private static IEnumerator Shoot(Func<Bounds> subject, Frame f, float distance = 0f)
        {
            OrbitCamera orbit = ActiveCamera();
            Camera local = orbit.GetComponent<Camera>();
            Camera scaled = Get<Camera>(View, "_scaledCamera");
            float fov = local.fieldOfView;
            float vfov = 2f * Mathf.Atan(12f / f.Lens);
            if (subject != null)
            {
                Bounds b = subject();
                distance = b.extents.magnitude / (f.Fill * Mathf.Tan(vfov * 0.5f));
            }
            orbit.JumpTo(distance, f.Pitch, Mathf.Atan2(f.View.x, f.View.z) * Mathf.Rad2Deg);
            local.fieldOfView = vfov * Mathf.Rad2Deg;
            SetShift(local, scaled, Vector2.zero);
            List<Behaviour> hidden = HideHud();
            Grade(local, scaled, f.Rim ? f.View : (Vector3?)null);
            yield return Wait(1f);
            // The pivot may sit off the subject (focus, floating origin): measure the picture and correct the distance.
            for (int pass = 0; subject != null && pass < 3; pass++)
            {
                float seen = ScreenHeight(local, subject());
                Debug.Log($"Showcase frame {f.Name} pass {pass}: seen {seen:0.000} want {f.Fill} distance {distance:0} cam-to-subject {(local.transform.position - subject().center).magnitude:0} extents {subject().extents.magnitude:0.0} fov {local.fieldOfView:0.0}");
                if (seen <= 0.001f || Mathf.Abs(seen / f.Fill - 1f) < 0.04f)
                    break;
                distance *= seen / f.Fill;
                orbit.JumpTo(distance, f.Pitch, Mathf.Atan2(f.View.x, f.View.z) * Mathf.Rad2Deg);
                yield return Wait(0.5f);
            }
            Vector3 centre = subject != null ? subject().center : orbit.PivotPosition;
            Vector3 v = local.WorldToViewportPoint(centre);
            SetShift(local, scaled, new Vector2(v.x - f.At.x, v.y - f.At.y));
            yield return Wait(1.5f); // LOD and bloom settle at the new framing
            yield return Capture(f.Name);
            Ungrade(scaled);
            foreach (Behaviour h in hidden)
                h.enabled = true;
            SetShift(local, scaled, Vector2.zero);
            local.fieldOfView = fov;
        }

        // Height of the subject's bounding sphere in the picture, as a share of frame height.
        private static float ScreenHeight(Camera camera, Bounds b)
        {
            float depth = Vector3.Dot(b.center - camera.transform.position, camera.transform.forward);
            if (depth <= b.extents.magnitude)
                return 1f;
            return b.extents.magnitude * 2f / (2f * depth * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
        }

        // Lens shift is in frame units: +x moves the picture left. Both cameras, or planets slide off the ship layer.
        private static void SetShift(Camera local, Camera scaled, Vector2 shift)
        {
            foreach (Camera c in new[] { local, scaled })
            {
                float keep = c.fieldOfView;
                c.usePhysicalProperties = shift != Vector2.zero;
                if (c.usePhysicalProperties)
                {
                    c.sensorSize = new Vector2(36f, 24f);
                    c.gateFit = Camera.GateFitMode.Vertical;
                }
                c.fieldOfView = keep;
                c.lensShift = shift;
            }
        }

        private static Func<Bounds> StationBounds(int station) => () =>
        {
            Vector3 at = View.Space.ToLocal(_world[station].Position);
            float reach = (float)_world[station].Radius * 4f + 500f;
            Transform ship = ShipTransform;
            int mask = ActiveCamera().GetComponent<Camera>().cullingMask;
            Renderer[] parts = Object.FindObjectsByType<Renderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && !r.transform.IsChildOf(ship) && r is MeshRenderer
                    && (mask & (1 << r.gameObject.layer)) != 0 // scaled-space planets share local coordinates
                    && (r.bounds.center - at).magnitude < reach && r.bounds.size.magnitude < reach)
                .ToArray();
            if (parts.Length == 0)
                throw new InvalidOperationException("The station has not streamed in.");
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts)
                b.Encapsulate(r.bounds);
            return b;
        };

        private static Func<Bounds> ShipBounds() => () =>
        {
            Renderer[] parts = ShipTransform.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer && r.enabled).ToArray();
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts)
                b.Encapsulate(r.bounds);
            return b;
        };

        private static List<Behaviour> HideHud()
        {
            List<Behaviour> hidden = Object.FindObjectsByType<Canvas>().Where(c => c.enabled).Cast<Behaviour>()
                .Concat(Object.FindObjectsByType<MonoBehaviour>().Where(b => b.enabled && b.GetType().Name.EndsWith("Gizmo")))
                .ToList();
            foreach (Behaviour b in hidden)
                b.enabled = false;
            return hidden;
        }

        // Showcase grade on top of the game's own volume; removed after the frame.
        private static void Grade(Camera camera, Camera scaled, Vector3? rimAlong)
        {
            _grade = new GameObject("ShowcaseGrade");
            var volume = _grade.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            VolumeProfile profile = volume.profile;
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.7f);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(14f);
            color.saturation.Override(-6f);
            profile.Add<WhiteBalance>(true).temperature.Override(-8f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);
            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            foreach (Camera c in Object.FindObjectsByType<Camera>().Where(c => c.isActiveAndEnabled))
            {
                UniversalAdditionalCameraData data = c.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.volumeLayerMask |= 1 << _grade.layer;
            }

            // Showcase-only starfield (make_starfield.py) behind everything: the base camera clears to it.
            if (_sky == null && File.Exists(StarfieldPath))
            {
                var stars = new Texture2D(2, 2, TextureFormat.RGB24, true);
                stars.LoadImage(File.ReadAllBytes(StarfieldPath));
                stars.wrapModeU = TextureWrapMode.Repeat;
                _sky = new Material(Shader.Find("Skybox/Panoramic"));
                _sky.SetTexture("_MainTex", stars);
                _sky.SetFloat("_Exposure", 1.0f);
            }
            if (_sky != null)
            {
                _savedSky = RenderSettings.skybox;
                _savedClear = scaled.clearFlags;
                RenderSettings.skybox = _sky;
                scaled.clearFlags = CameraClearFlags.Skybox;
            }

            if (rimAlong is Vector3 along)
            {
                // Rim at 160 deg from the lens axis, 9000 K against the star's warmer key.
                var go = new GameObject("ShowcaseRim");
                go.transform.SetParent(_grade.transform);
                go.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(-12f, 160f, 0f) * along);
                _rim = go.AddComponent<Light>();
                _rim.type = LightType.Directional;
                _rim.useColorTemperature = true;
                _rim.colorTemperature = 9000f;
                _rim.intensity = 1.6f;
                _rim.cullingMask = camera.cullingMask;
            }
        }

        private static void Ungrade(Camera scaled)
        {
            if (_savedClear.HasValue)
            {
                RenderSettings.skybox = _savedSky;
                scaled.clearFlags = _savedClear.Value;
                _savedClear = null;
            }
            if (_grade != null)
                Object.Destroy(_grade);
            _grade = null;
            _rim = null;
        }

        private static IEnumerator Capture(string name)
        {
            Directory.CreateDirectory(StillFolder);
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var image = ScriptableObject.CreateInstance<ImageRecorderSettings>();
            image.Enabled = true;
            image.OutputFormat = ImageRecorderSettings.ImageRecorderOutputFormat.PNG;
            image.imageInputSettings = new GameViewInputSettings { OutputWidth = StillWidth, OutputHeight = StillHeight };
            image.OutputFile = StillFolder + "/" + name + "_" + DefaultWildcard.Frame; // Path.Combine rejects the <Frame> wildcard
            settings.AddRecorderSettings(image);
            settings.SetRecordModeToManual();
            settings.FrameRate = Fps;
            var recorder = new RecorderController(settings);
            recorder.PrepareRecording();
            if (!recorder.StartRecording())
                throw new InvalidOperationException($"The Recorder did not start for {name}.");
            for (int i = 0; i < 4; i++) // the Game view resizes to the still size on the first frames
                yield return null;
            recorder.StopRecording();
            yield return null;
            // Keep the last frame under the plain name.
            string last = Directory.GetFiles(StillFolder, name + "_*.png").OrderBy(File.GetLastWriteTimeUtc).LastOrDefault();
            if (last == null)
                throw new InvalidOperationException($"No frame written for {name}.");
            string target = Path.Combine(StillFolder, name + ".png");
            File.Delete(target);
            File.Move(last, target);
            foreach (string extra in Directory.GetFiles(StillFolder, name + "_*.png"))
                File.Delete(extra);
            Debug.Log($"Showcase still {target}");
        }

        // Direction the star's light travels at a target (the star sits at the system origin).
        private static Vector3 SunAt(int target) => Direction(_world[target].Position);

        #endregion
    }
}
