using System;
using System.IO;
using AstralDeep.Data;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class GalaxyLanesTests
    {
        // A straight line 0-1-2, a detour 0-3-2, and 4 on its own.
        private const string Systems = "[{\"X\":0,\"Y\":0},{\"X\":1,\"Y\":0},{\"X\":2,\"Y\":0},{\"X\":1,\"Y\":5},{\"X\":9,\"Y\":9}]";
        private const string Lanes = "{\"systems\":5,\"lanes\":[[0,3],[3,2],[0,1],[1,2]]}";

        [Test]
        public void FindPath_TakesTheShortestWay_AndIsEmptyWithoutOne()
        {
            GalaxyDatabase database = GalaxyDatabase.FromJson(Systems);
            GalaxyLanes lanes = GalaxyLanes.FromJson(Lanes, database.Count);

            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, lanes.FindPath(database.Galaxies, 0, 2));
            CollectionAssert.AreEqual(new[] { 3 }, lanes.FindPath(database.Galaxies, 3, 3));
            CollectionAssert.IsEmpty(lanes.FindPath(database.Galaxies, 0, 4));
            CollectionAssert.AreEquivalent(new[] { 1, 3 }, lanes.Neighbours(0));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1, int.MaxValue }, lanes.JumpsFrom(0));
        }

        [Test]
        public void Drag_MovesTheMapWithTheMouse()
        {
            var camera = new GameObject("camera", typeof(Camera), typeof(AstralDeep.Core.OrbitCamera));
            var orbit = camera.GetComponent<AstralDeep.Core.OrbitCamera>();

            orbit.Drag(new Vector2(10f, 0f));

            // The mouse went right, so the view goes left.
            Assert.Less(orbit.PivotPosition.x, 0f);
            Assert.AreEqual(0f, orbit.PivotPosition.z, 1e-4f);
            UnityEngine.Object.DestroyImmediate(camera);
        }

        [Test]
        public void FromJson_RefusesAnotherMap() =>
            Assert.Throws<FormatException>(() => GalaxyLanes.FromJson(Lanes, 6));

        [Test]
        public void ShippedLanes_ReachEverySystem()
        {
            string folder = Path.Combine(Application.dataPath, "Addressable/Data");
            GalaxyDatabase database = GalaxyDatabase.FromJson(File.ReadAllText(Path.Combine(folder, "Galaxies.json")));
            GalaxyLanes lanes = GalaxyLanes.FromJson(File.ReadAllText(Path.Combine(folder, "GalaxyLanes.json")), database.Count);

            var seen = new bool[database.Count];
            seen[0] = true;
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (Vector2Int lane in lanes.Lanes)
                {
                    if (seen[lane.x] == seen[lane.y])
                        continue;

                    seen[lane.x] = seen[lane.y] = true;
                    grew = true;
                }
            }

            CollectionAssert.DoesNotContain(seen, false);
        }
    }
}
