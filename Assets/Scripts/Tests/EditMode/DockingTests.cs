using System.Collections.Generic;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.SystemView;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class DockingTests
    {
        private static StationPool Pool() =>
            StationPool.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Addressable/Data/StationPool.json").text);

        [Test]
        public void Every_preset_takes_a_small_ship_and_never_in_an_outside_berth()
        {
            StationPool pool = Pool();
            foreach (StationLayout layout in pool.Presets)
            {
                DockBay[] bays = StationDocking.Bays(pool, layout);
                int bay = StationDocking.Pick(bays, "S", new HashSet<int>());
                Assert.GreaterOrEqual(bay, 0, layout.Name);
                Assert.IsTrue(bays[bay].Type != "BAY_L" || bays[bay].IsHangar, layout.Name);
            }
        }

        [Test]
        public void Taken_bays_are_skipped_until_none_is_left()
        {
            StationPool pool = Pool();
            DockBay[] bays = StationDocking.Bays(pool, pool.Presets[0]);
            var taken = new HashSet<int>();
            int bay;
            while ((bay = StationDocking.Pick(bays, "S", taken)) >= 0)
                Assert.IsTrue(taken.Add(bay));
            Assert.IsNotEmpty(taken);
            Assert.AreEqual(bays.Count(b => b.Type != "BAY_L" || b.IsHangar), taken.Count);
        }

        [Test]
        public void The_autopilot_ends_on_the_dock_in_its_attitude()
        {
            var rest = new Vector3(0f, 0f, 100f);
            Quaternion attitude = Quaternion.Euler(0f, 90f, 0f);
            var run = new DockingRun(Vector3.zero, Quaternion.identity, new[] { new Vector3(50f, 40f, 0f), rest }, attitude);
            for (int i = 0; i < 2000 && !run.IsDone; i++)
                run.Tick(0.02f);
            Assert.IsTrue(run.IsDone);
            Assert.AreEqual(0f, Vector3.Distance(rest, run.Position), 0.01f);
            Assert.AreEqual(0f, Quaternion.Angle(attitude, run.Rotation), 0.1f);
        }

        [Test]
        public void Docking_at_full_speed_close_up_still_comes_in_slowly()
        {
            var rest = new Vector3(300f, -80f, 0f);
            var run = new DockingRun(Vector3.zero, Quaternion.LookRotation(Vector3.right), new[] { new Vector3(300f, 0f, 0f), rest }, Quaternion.identity, 300f);
            float time = 0f;
            for (; time < 120f && !run.IsDone; time += 0.02f)
                run.Tick(0.02f);
            Assert.IsTrue(run.IsDone);
            Assert.Greater(time, 12f);
        }

        [Test]
        public void Leaving_rises_first_and_keeps_its_attitude()
        {
            Quaternion attitude = Quaternion.Euler(0f, 90f, 0f);
            var bay = new DockBay("S", new Pose(Vector3.zero, attitude), new Vector3(0f, 80f, 0f));
            var run = new DockingRun(Vector3.zero, attitude, DockingRun.RouteOut(new StationBox[0], bay, Vector3.zero), attitude, isLanding: false);
            for (int i = 0; i < 2000 && !run.IsDone; i++)
            {
                run.Tick(0.02f);
                Assert.Less(Quaternion.Angle(attitude, run.Rotation), 15f);
                if (run.Position.y < 50f)
                    Assert.Less(Mathf.Abs(run.Position.x), 8f, "up before ahead");
            }
            Assert.IsTrue(run.IsDone);
            Assert.Greater(run.Position.x, 70f);
            Assert.Greater(run.ForwardSpeed, 5f);
        }

        [Test]
        public void The_autopilot_wanders_differently_each_time_but_always_lands()
        {
            var halfway = new List<Vector3>();
            for (int seed = 1; seed <= 20; seed++)
            {
                var rest = new Vector3(0f, 0f, 600f);
                var run = new DockingRun(Vector3.zero, Quaternion.identity, new[] { new Vector3(0f, 80f, 600f), rest },
                    Quaternion.Euler(0f, 90f, 0f), 300f, seed);
                bool isHalfway = false;
                for (int i = 0; i < 4000 && !run.IsDone; i++)
                {
                    Vector3 before = run.Position;
                    run.Tick(0.02f);
                    Assert.Less(Vector3.Distance(before, run.Position), 8f, "no jumps");
                    if (isHalfway || run.Position.z < 300f)
                        continue;
                    isHalfway = true;
                    halfway.Add(run.Position);
                }
                Assert.IsTrue(run.IsDone, $"seed {seed}");
                Assert.AreEqual(rest, run.Position);
            }
            Assert.Greater(halfway.Select(point => point.x).Distinct().Count(), 10);
        }
    }
}
