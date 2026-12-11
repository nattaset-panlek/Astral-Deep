using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.GalaxyMap;
using AstralDeep.SystemView;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace AstralDeep.Showcase
{
    /// <summary>The shot list of Docs/Showcase/plan.md. Each shot sets itself up off camera, then records.</summary>
    public static partial class ShowcaseDirector
    {
        #region Constants
        private const int HomeSystem = 862;
        private static readonly string[] ShotNames =
        {
            "A1", "A2", "B1", "B2", "B3", "C1", "C2", "C3", "C4", "D1", "D2", "D3", "D4", "D5",
            "E1", "E2", "E3", "E4", "E5", "J1", "F1", "F2", "F3", "G1", "G2",
        };
        #endregion

        #region State
        // Plain data of the home system, read once at boot: where to put the ship for each shot.
        private static List<SpaceObject> _world;
        private static double3 _spawn;
        private static int? _system;   // stills only: start in this system instead of HomeSystem
        private static string _shipId; // stills only: fly this ship instead of the save's
        private static GameModeManager _manager;
        private static string _templateId;
        #endregion

        #region Properties
        private static SystemViewMode View => (SystemViewMode)Find(nameof(SystemViewMode));
        private static Transform ShipTransform => Get<Component>(View, "_ship").transform;
        #endregion

        #region Shots
        private static IEnumerator Shot(string name) => name switch
        {
            "A1" => A1(), "A2" => A2(), "B1" => B1(), "B2" => B2(), "B3" => B3(),
            "C1" => C1(), "C2" => C2(), "C3" => C3(), "C4" => C4(),
            "D1" => D1(), "D2" => D2(), "D3" => D3(), "D4" => D4(), "D5" => D5(),
            "E1" => E1(), "E2" => E2(), "E3" => E3(), "E4" => E4(), "E5" => E5(), "J1" => J1(),
            "F1" => F1(), "F2" => F2(), "F3" => F3(), "G1" => G1(), "G2" => G2(),
            _ when StillNames.Contains(name) => Still(name),
            _ => throw new ArgumentException($"No shot called {name}."),
        };

        private static IEnumerator Boot()
        {
            // CurrentMode is set only once the boot load is over; the cap in Step keeps a wrong state from hanging.
            while ((_manager = Object.FindAnyObjectByType<GameModeManager>()) == null || !_manager.CurrentMode.HasValue
                   || _manager.Loading.IsLoading)
                yield return null;

            _templateId = _manager.Saves.LoadAll().FirstOrDefault(s => s.SaveId != ScratchSaveId)?.SaveId
                ?? throw new InvalidOperationException("Make one save with New Game first.");
            yield return Flight();
            _world = Get<List<SpaceObject>>(View, "_targets").ToList();
            _spawn = View.Space.ToSystem(ShipTransform.position);
        }

        private static IEnumerator A1()
        {
            yield return OpenMainMenu();
            StartClip("A1_main_menu");
            _cursor = new Vector2(1300f, 400f);
            yield return Wait(3f);
            yield return ClickOn(ButtonLabelled("New game"), 1.4f);
            yield return Wait(2.5f);
            StopClip();
        }

        private static IEnumerator A2()
        {
            // Never press Start: that would write a real save.
            yield return OpenMainMenu();
            ButtonLabelled("New game").onClick.Invoke();
            yield return Wait(1.5f);
            var cards = ((IEnumerable)Get<object>(Find("NewGameWindow"), "_views")).Cast<Component>().ToList();
            StartClip("A2_ship_select");
            yield return Wait(1.5f);
            foreach (Component card in cards.Skip(1).Concat(cards.Take(1)))
            {
                yield return ClickOn(card);
                yield return Wait(2f);
            }
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator B1()
        {
            yield return Flight();
            yield return ZoomTo(45f, 2f);
            double fit = Get<double>(View, "_fitDistance");
            float notches = -Mathf.Log((float)(fit / ActiveCamera().Distance)) / FlightZoomStep;
            float up = ActiveCamera().Pitch - 55f;
            StartClip("B1_zoom_ship_to_system");
            yield return Wait(1.5f);
            yield return Move(new Vector2(35f, up), notches, 20f);
            yield return Wait(3.5f);
            StopClip();
        }

        private static IEnumerator B2()
        {
            yield return Map();
            StartClip("B2_map_all_systems");
            yield return Wait(1.5f);
            yield return Move(new Vector2(60f, -10f), -220f, 18f);
            yield return Wait(2f);
            StopClip();
        }

        private static IEnumerator B3()
        {
            yield return Map();
            yield return Move(Vector2.zero, -60f, 2f);
            yield return Wait(1f);
            StartClip("B3_map_jump_lanes");
            yield return Wait(1.5f);
            yield return Move(new Vector2(25f, 0f), 75f, 10f);
            yield return Wait(2f);
            StopClip();
        }

        private static IEnumerator C1()
        {
            yield return Map();
            StartClip("C1_map_select");
            yield return Wait(1.5f);
            yield return MoveCursor(StarNear(new Vector2(1160f, 620f)), 1.2f);
            yield return Wait(0.5f);
            yield return Click();
            yield return Wait(3f);
            yield return Move(new Vector2(25f, 0f), 0f, 4f);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator C2()
        {
            // A pilot who has been around, so Marked and Visited have something to list.
            yield return Map(route =>
            {
                route.Marked.AddRange(new[] { 324, 17, 503 });
                int[] visited = { 324, 91, 640, 12 };
                for (int i = 0; i < visited.Length; i++)
                    route.Visited.Add(new SystemVisit
                    {
                        System = visited[i],
                        LastUtcIso = DateTime.UtcNow.AddHours(-3 * (i + 1)).ToString("o"),
                    });
            });
            MonoBehaviour navigator = Find("NavigatorWindow");
            var search = Get<TMP_InputField>(navigator, "_search");
            var tabs = Get<Button[]>(Get<object>(navigator, "_tabs"), "_options");
            string query = _manager.Database.Get(324).Name.Substring(0, 3);
            StartClip("C2_navigator");
            yield return Wait(1.5f);
            yield return ClickOn(search);
            yield return Wait(0.5f);
            // The text field reads IMGUI events, which a virtual keyboard cannot send, so the letters are put in directly.
            foreach (char letter in query)
            {
                search.text += letter;
                search.caretPosition = search.text.Length;
                yield return Wait(0.3f);
            }
            yield return Wait(2f);
            yield return ClickOn(tabs[1]);
            yield return Wait(2f);
            yield return ClickOn(tabs[2]);
            yield return Wait(2f);
            yield return ClickOn(tabs[0]);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator C3()
        {
            yield return Map();
            yield return Move(Vector2.zero, -45f, 2f);
            yield return Wait(1.5f);
            StartClip("C3_map_long_route");
            yield return Wait(1.5f);
            yield return MoveCursor(FarStar(), 1.4f);
            yield return Wait(0.4f);
            yield return Click(right: true);
            yield return Wait(1.2f);
            yield return ClickOn(Get<Button>(Find("GalaxyMapMenu"), "_setDestination"));
            yield return Wait(3f);
            yield return MoveCursor(new Vector2(960f, 540f), 0.8f);
            yield return Move(new Vector2(30f, 0f), -90f, 7f); // out, so the whole route fits
            yield return Wait(2f);
            StopClip();
        }

        private static IEnumerator C4()
        {
            yield return Map();
            StartClip("C4_map_view_system");
            yield return Wait(1.5f);
            yield return MoveCursor(RichStar(), 1.2f);
            yield return Wait(0.4f);
            yield return Click();
            yield return Wait(2f);
            yield return Press(Key.F);
            yield return Wait(4f);
            yield return Move(new Vector2(30f, 0f), 3f, 4f);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator D1() => Tour("D1_star", 0, Vector3.right, 10f, new Vector2(60f, 0f), 0f);

        private static IEnumerator D2()
        {
            int ringed = IndexOf(t => t is Planet p && p.HasRing && p.IsGas);
            if (ringed < 0)
                ringed = IndexOf(t => t is Planet p && p.HasRing);
            return Tour("D2_ringed_planet", ringed, LitFrom(ringed, 40f), 28f, new Vector2(45f, -8f), 1.2f);
        }

        private static IEnumerator D3()
        {
            int planet = Enumerable.Range(0, _world.Count).Where(i => _world[i] is Planet p && !p.HasRing)
                .OrderByDescending(i => _world.Count(m => m is Moon && m.Parent == _world[i])).First();
            double reach = _world.Where(m => m is Moon && m.Parent == _world[planet])
                .Select(m => math.distance(m.Position, _world[planet].Position))
                .DefaultIfEmpty(_world[planet].Radius * 8d).Max();
            // Out far enough that the moon orbits fit.
            float notches = -Mathf.Log(Mathf.Max(1f, (float)(reach * 2.2d / _world[planet].FocusDistance))) / FlightZoomStep;
            return Tour("D3_planet_and_moons", planet, LitFrom(planet, 35f), 35f, new Vector2(30f, 0f), notches);
        }

        private static IEnumerator D4()
        {
            int nebula = IndexOf(t => t is Nebula);
            return Tour("D4_nebula", nebula, LitFrom(nebula, 60f), 15f, new Vector2(55f, 0f), 0.8f);
        }

        private static IEnumerator D5()
        {
            yield return Flight();
            foreach (string classes in new[] { "OB", "AF", "K", "M" })
            {
                int system = Enumerable.Range(0, _manager.Database.Count)
                    .Where(i => _manager.Database.Get(i).Star?.Class is string c && c.Length > 0 && classes.Contains(c[0]))
                    .OrderByDescending(i => _manager.Database.Get(i).Star.Planets.Count).First();
                _manager.EnterSystem(system);
                yield return Wait(2f);
                // Focus the star (target 0): from the whole-system view its colour cannot be seen.
                FieldOf(View, "_menuTarget").SetValue(View, 0);
                Call(View, "OnFlightCommand", FlightCommand.Focus);
                yield return Wait(2f);
                yield return Aim(Vector3.right, 10f, 1.5f);
                yield return Wait(3f);
                StartClip($"D5_variety_{classes}_{_manager.Database.Get(system).Name}");
                yield return Wait(1.5f);
                yield return Move(new Vector2(18f, 0f), 0f, 5f);
                yield return Wait(1.5f);
                StopClip();
            }
        }

        private static IEnumerator E1()
        {
            yield return Flight();
            yield return ZoomTo(45f, 2f);
            StartClip("E1_flight_orbit");
            yield return Wait(1.5f);
            yield return Move(new Vector2(75f, 12f), 0f, 15f);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator E2()
        {
            yield return Flight();
            yield return Aim(Quaternion.Euler(0f, 70f, 0f) * Direction(_spawn - _world[1].Position), 25f, 1.5f);
            yield return ZoomTo(450f, 2f);
            yield return Wait(1f);
            StartClip("E2_move_order");
            yield return Wait(1.5f);
            yield return Press(Key.A);
            yield return MoveCursor(new Vector2(1350f, 470f), 2f);
            yield return Wait(0.6f);
            yield return Click();
            yield return MoveCursor(new Vector2(1350f, 300f), 2f);
            yield return Wait(0.6f);
            yield return Click();
            yield return Wait(4f);
            yield return Move(new Vector2(20f, 0f), 2.5f, 5f);
            yield return Wait(2f);
            StopClip();
        }

        private static IEnumerator E3()
        {
            yield return Flight();
            yield return ZoomTo(2500f, 2f);
            yield return Wait(1f);
            StartClip("E3_orbit_order");
            yield return Wait(1.5f);
            yield return MoveCursor(new Vector2(1180f, 480f), 1f);
            yield return Click(right: true);
            yield return Wait(1f);
            yield return ClickOn(Get<Button>(Find(nameof(FlightCommandMenu)), "_orbit"));
            yield return Wait(2f);
            yield return MoveCursor(new Vector2(1150f, 540f), 1.5f);
            yield return Wait(0.8f);
            yield return Click();
            yield return Wait(1.5f);
            yield return Move(new Vector2(35f, 0f), Mathf.Log(ActiveCamera().Distance / 130f) / FlightZoomStep, 7f);
            yield return Wait(4f);
            StopClip();
        }

        private static IEnumerator E4()
        {
            // Nose away from the planet, or cruise ends at once.
            Vector3 away = Quaternion.Euler(0f, 70f, 0f) * Direction(_spawn - _world[1].Position);
            yield return Flight(_spawn, away);
            yield return Aim(away + Quaternion.Euler(0f, 90f, 0f) * away * 0.45f, 12f, 1.5f);
            yield return ZoomTo(90f, 2f);
            StartClip("E4_cruise");
            yield return Wait(2f);
            yield return Press(Key.C);
            yield return Wait(9f);
            yield return Move(new Vector2(25f, 0f), 0f, 3f);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator E5()
        {
            int planet = IndexOf(t => t is Planet p && p.HasRing);
            Vector3 toPlanet = Direction(_world[planet].Position - _spawn);
            yield return Flight(_spawn, Quaternion.Euler(0f, 55f, 0f) * toPlanet);
            yield return Aim(Quaternion.Euler(0f, 12f, 0f) * toPlanet, 12f, 2f);
            yield return ZoomTo(120f, 2f);
            yield return Wait(1f);
            StartClip("E5_warp_to_planet");
            yield return Wait(1.5f);
            yield return RightClickTarget(planet);
            yield return Wait(1f);
            yield return ClickOn(Get<Button>(Find(nameof(FlightCommandMenu)), "_warp"));
            yield return MoveCursor(new Vector2(1500f, 300f), 0.6f);
            yield return Wait(1f);
            int limit = _frame + 60 * Fps;
            while (View.Warp.IsActive && _frame < limit)
                yield return Wait(0.1f);
            Note("warp-ended");
            yield return Wait(1f);
            yield return Aim(Quaternion.Euler(0f, 100f, 0f) * toPlanet, 15f, 6f);
            yield return Wait(2f);
            StopClip();
        }

        // Warp to the jump point, then through the rift to the next system (the JumpRift shader in real use).
        private static IEnumerator J1()
        {
            Vector3 here = _manager.Database.Get(HomeSystem).MapPosition;
            int next = Enumerable.Range(0, _manager.Database.Count).Where(i => i != HomeSystem)
                .OrderBy(i => Vector3.Distance(here, _manager.Database.Get(i).MapPosition)).First();
            yield return Flight(setup: route => route.ActiveRoute = new[] { HomeSystem, next });
            yield return ZoomTo(120f, 2f);
            StartClip("J1_jump_through_rift");
            yield return Wait(1.5f);
            yield return Press(Key.J);
            yield return Wait(40f); // warp to the point, rift in, flash, arrival
            Note("jump-end");
            yield return Wait(4f);
            StopClip();
        }

        private static IEnumerator F1()
        {
            int station = BigStation();
            Vector3 from = StationSide(station);
            yield return Flight(_world[station].Position + Metres(from) * (_world[station].Radius + 3500d), -from);
            yield return Wait(4f); // station parts load
            yield return Aim(-from, 8f, 1.5f);
            yield return ZoomTo(110f, 2f);
            yield return Wait(1f);
            StartClip("F1_station_approach");
            yield return Wait(2f);
            yield return RightClickTarget(station);
            yield return Wait(1f);
            yield return ClickOn(Get<Button>(Find(nameof(FlightCommandMenu)), "_approach"));
            yield return MoveCursor(new Vector2(1550f, 250f), 0.6f);
            yield return Wait(18f);
            StopClip();
        }

        private static IEnumerator F2()
        {
            int station = BigStation();
            Vector3 from = StationSide(station);
            yield return Flight(_world[station].Position + Metres(from) * (_world[station].Radius + 300d),
                Vector3.Cross(Vector3.up, from));
            yield return Wait(4f);
            yield return Aim(-from, 10f, 1.5f);
            yield return ZoomTo(160f, 2f);
            Call(View, "SelectTarget", station);
            yield return Wait(1f);
            StartClip("F2_station_orbit");
            yield return Wait(1.5f);
            yield return Press(Key.O);
            yield return Wait(2.5f);
            yield return Click();
            yield return Wait(0.5f);
            yield return Track(station, 28f);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator F3()
        {
            int station = BigStation();
            Vector3 from = StationSide(station);
            yield return Flight(_world[station].Position + Metres(from) * (_world[station].Radius + 20d),
                Vector3.Cross(Vector3.up, from));
            yield return Wait(4f);
            // Camera outside the ship looking in at the station, then swinging round so parts pass in front.
            yield return Aim(Quaternion.Euler(0f, 85f, 0f) * -from, -14f, 1.5f);
            yield return ZoomTo(170f, 2f);
            yield return Wait(1f);
            StartClip("F3_station_close");
            yield return Wait(1.5f);
            yield return Move(new Vector2(160f, 0f), -0.6f, 11f);
            yield return Wait(1.5f);
            StopClip();
        }

        private static IEnumerator G1()
        {
            yield return Flight();
            int planet = IndexOf(t => t is Planet p && p.HasRing);
            // Towards the inner system, where markers of several kinds are on screen.
            yield return Aim(Quaternion.Euler(0f, 12f, 0f) * Direction(_world[planet].Position - _spawn), 12f, 2f);
            yield return ZoomTo(120f, 2f);
            yield return Wait(1f);
            StartClip("G1_targets_and_menu");
            yield return Wait(1.5f);
            var icons = Get<List<Image>>(Find(nameof(FlightContextHud)), "_systemIcons");
            List<int> picks = Enumerable.Range(0, _world.Count).Where(i => icons[i].gameObject.activeInHierarchy)
                .GroupBy(i => _world[i].Kind).Select(g => g.First()).Take(3).ToList();
            Debug.Log($"Showcase G1: {string.Join(", ", picks.Select(i => _world[i].Name))}");
            foreach (int pick in picks)
            {
                if (!icons[pick].gameObject.activeInHierarchy)
                    continue;
                yield return MoveCursor(ScreenOf(icons[pick]), 1f);
                yield return Wait(0.3f);
                yield return Click();
                yield return Wait(1.5f);
            }
            yield return RightClickTarget(Get<int>(View, "_targetIndex"));
            yield return Wait(2.5f);
            yield return Press(Key.Escape);
            yield return Wait(1f);
            foreach (Key key in new[] { Key.RightBracket, Key.RightBracket, Key.LeftBracket })
            {
                yield return Press(key);
                yield return Wait(1.2f);
            }
            yield return Wait(1f);
            StopClip();
        }

        private static IEnumerator G2()
        {
            // Only pages are opened; nothing is changed, so settings.json stays as it is.
            yield return Flight();
            yield return ZoomTo(70f, 2f);
            StartClip("G2_menu_settings");
            yield return Wait(1.5f);
            yield return Press(Key.Escape);
            yield return Wait(1.5f);
            yield return ClickOn(Get<Button>(Find("GameMenuWindow"), "_settings"));
            yield return Wait(1.5f);
            var tabs = Get<Button[]>(Get<object>(Find("SettingsWindow"), "_tabs"), "_options");
            yield return ClickOn(tabs[1]);
            yield return Wait(1.5f);
            yield return ClickOn(tabs[2]);
            yield return Wait(1f);
            yield return MoveCursor(new Vector2(960f, 520f), 0.6f);
            yield return Move(Vector2.zero, -25f, 2.5f);
            yield return Wait(1f);
            yield return ClickOn(tabs[3]);
            yield return Wait(1.5f);
            yield return ClickOn(tabs[0]);
            yield return Wait(1.5f);
            yield return Press(Key.Escape);
            yield return Wait(0.5f);
            yield return Press(Key.Escape);
            yield return Wait(1.5f);
            StopClip();
        }
        #endregion

        #region Shot Helpers
        private static IEnumerator OpenMainMenu()
        {
            var opening = _manager.OpenSceneAsync(ContentScene.MainMenu, ModeContext.None);
            while (!opening.IsCompleted || _manager.Loading.IsLoading)
                yield return null;
            if (!opening.Result)
                throw new InvalidOperationException("The main menu did not open.");
            yield return Wait(2f);
        }

        /// <summary>A fresh pilot in the home system; no position means the game's own spawn above the first planet.</summary>
        private static IEnumerator Flight(double3? position = null, Vector3? facing = null, Action<NavRouteState> setup = null)
        {
            PlayerSaveState save = _manager.Saves.LoadAll().First(s => s.SaveId == _templateId);
            save.SaveId = ScratchSaveId;
            save.Player.Profile.PilotName = "Pilot";
            NavRouteState route = save.Player.Route;
            route.CurrentGalaxyIndex = _system ?? HomeSystem;
            if (_shipId != null)
            {
                // Fly another hull: the saved ship item becomes that ship, refitted on load (GiveStarterShip).
                ItemInstance ship = save.Player.Inventory.Items.First(i => i.InstanceId == save.Player.Loadout.ShipInstanceId);
                ship.ItemId = _shipId;
                ship.Modules = null;
                save.Player.Loadout.ShipId = _shipId;
            }
            route.ShipPosition = null;
            route.ShipRotation = null;
            route.ActiveRoute = null;
            route.Marked.Clear();
            route.Visited.Clear();
            setup?.Invoke(route);
            if (position is double3 at)
            {
                Quaternion rotation = Quaternion.LookRotation(facing ?? Vector3.forward);
                route.ShipPosition = new[] { at.x, at.y, at.z };
                route.ShipRotation = new[] { rotation.x, rotation.y, rotation.z, rotation.w };
            }
            Random.InitState(HomeSystem); // same spawn bearing on every take
            _cursor = new Vector2(960f, 540f);
            var started = _manager.StartGame(save);
            while (!started.IsCompleted || _manager.Loading.IsLoading)
                yield return null;
            if (!started.Result)
                throw new InvalidOperationException("The game did not start.");
            yield return Wait(2f);
        }

        private static IEnumerator Map(Action<NavRouteState> setup = null)
        {
            yield return Flight(setup: setup);
            yield return Press(Key.M);
            yield return Wait(3f);
        }

        private static IEnumerator ZoomTo(float metres, float seconds)
        {
            yield return Move(Vector2.zero, Mathf.Log(ActiveCamera().Distance / metres) / FlightZoomStep, seconds);
            yield return Wait(1.5f);
        }

        /// <summary>Turns the flight camera to look along a direction; pitch is positive looking down.</summary>
        private static IEnumerator Aim(Vector3 forward, float pitch, float seconds)
        {
            OrbitCamera camera = ActiveCamera();
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            var degrees = new Vector2(Mathf.DeltaAngle(camera.transform.eulerAngles.y, yaw), camera.Pitch - pitch);
            // The game ignores the first 10 pixels of a right-drag.
            yield return Move(degrees + degrees.normalized * 5.5f, 0f, seconds);
        }

        /// <summary>Focuses a target as the context menu's Focus would, off camera, then records a slow move around it.</summary>
        private static IEnumerator Tour(string clip, int target, Vector3 look, float pitch, Vector2 turn, float notches)
        {
            yield return Flight();
            FieldOf(View, "_menuTarget").SetValue(View, target);
            Call(View, "OnFlightCommand", FlightCommand.Focus);
            yield return Wait(2f);
            yield return Aim(look, pitch, 2f);
            yield return Wait(3f);
            Debug.Log($"Showcase {clip}: {_world[target].Name}");
            StartClip(clip);
            yield return Wait(1.5f);
            yield return Move(turn, notches, 12f);
            yield return Wait(2f);
            StopClip();
        }

        // Keeps right-dragging towards a target, as a player watching it while the ship circles would.
        private static IEnumerator Track(int target, float seconds)
        {
            Note("camera-follows-target");
            Vector2 start = _cursor;
            OrbitCamera camera = ActiveCamera();
            Send(right: true);
            yield return null;
            for (int i = 0; i < Mathf.RoundToInt(seconds * Fps); i++)
            {
                Vector3 to = Direction(_world[target].Position - View.Space.ToSystem(ShipTransform.position));
                float error = Mathf.DeltaAngle(camera.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                var delta = new Vector2(Mathf.Clamp(error * 0.05f, -0.6f, 0.6f) / DegreesPerPixel, 0f);
                _cursor += delta;
                Send(delta, right: true);
                yield return null;
            }
            Send();
            yield return null;
            _cursor = start;
            Send();
            yield return null;
        }

        private static IEnumerator RightClickTarget(int index)
        {
            var hud = (FlightContextHud)Find(nameof(FlightContextHud));
            var icons = Get<List<Image>>(hud, "_systemIcons");
            Image icon = icons[index].gameObject.activeInHierarchy ? icons[index] : Get<Image>(hud, "_trackedIcon");
            if (!icon.gameObject.activeInHierarchy)
                throw new InvalidOperationException($"The marker of {_world[index].Name} is not on screen.");
            yield return MoveCursor(ScreenOf(icon), 1.2f);
            yield return Wait(0.4f);
            yield return Click(right: true);
            yield return Wait(0.2f);
            if (Get<int>(View, "_targetIndex") != index)
                Debug.LogWarning($"Showcase {_shot}: picked another target than {_world[index].Name}.");
        }

        private static Button ButtonLabelled(string label) =>
            Object.FindObjectsByType<Button>().FirstOrDefault(b => b.isActiveAndEnabled
                && b.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Trim() == label))
            ?? throw new InvalidOperationException($"No button labelled {label}.");

        private static IEnumerable<(GalaxyMarker marker, Vector2 screen)> StarsOnScreen()
        {
            Camera view = ActiveCamera().GetComponent<Camera>();
            return Object.FindObjectsByType<GalaxyMarker>().Where(m => m.GalaxyIndex != HomeSystem)
                .Select(m => (marker: m, point: view.WorldToScreenPoint(m.transform.position)))
                .Where(s => s.point.z > 0f)
                .Select(s => (s.marker, (Vector2)s.point));
        }

        private static Vector2 StarNear(Vector2 aim) => StarsOnScreen().OrderBy(s => (s.screen - aim).sqrMagnitude).First().screen;

        // The farthest system that is on screen and clear of the Navigator window and the edges.
        private static Vector2 FarStar()
        {
            Vector3 home = _manager.Database.Get(HomeSystem).MapPosition;
            return StarsOnScreen().Where(s => new Rect(520f, 180f, 1100f, 700f).Contains(s.screen))
                .OrderByDescending(s => (s.marker.transform.position - home).sqrMagnitude).First().screen;
        }

        // A neighbour with many planets, so its preview is worth looking at.
        private static Vector2 RichStar() => StarsOnScreen().Where(s => new Rect(520f, 180f, 1100f, 700f).Contains(s.screen))
            .OrderByDescending(s => _manager.Database.Get(s.marker.GalaxyIndex).Star?.Planets.Count ?? 0).First().screen;

        private static int IndexOf(Predicate<SpaceObject> match) => _world.FindIndex(match);

        private static int BigStation() => Enumerable.Range(0, _world.Count).Where(i => _world[i] is Station)
            .OrderByDescending(i => ((Station)_world[i]).Size).ThenByDescending(i => _world[i].Radius).First();

        // The side of the station the ship starts on: sunward, a little round, so the station is lit.
        private static Vector3 StationSide(int station) => Quaternion.Euler(0f, 35f, 0f) * Direction(-_world[station].Position);

        // View direction from the star's side, swung round so the terminator shows.
        private static Vector3 LitFrom(int target, float swing) =>
            Quaternion.Euler(0f, swing, 0f) * Direction(_world[target].Position);

        private static Vector3 Direction(double3 along)
        {
            double3 unit = math.normalize(along);
            return new Vector3((float)unit.x, (float)unit.y, (float)unit.z);
        }

        private static double3 Metres(Vector3 direction) => new double3(direction.x, direction.y, direction.z);
        #endregion
    }
}
