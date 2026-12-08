using System;
using System.Linq;
using AstralDeep.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class GalaxyDatabaseTests
    {
        private const string JsonPath = "Assets/Addressable/Data/galaxies.json";

        internal static GalaxyDatabase LoadDatabase()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            Assert.IsNotNull(json, $"Missing {JsonPath}");
            return GalaxyDatabase.FromJson(json.text);
        }

        [Test]
        public void FromJson_LoadsEveryGalaxyWithNestedData()
        {
            GalaxyDatabase database = LoadDatabase();
            GalaxyData first = database.Get(0);

            Assert.AreEqual(1000, database.Count);
            Assert.AreEqual("YVWD-493", first.Name);
            Assert.AreEqual(3, first.Star.Planets.Count);
            Assert.AreEqual(6, first.Star.MiningSites.Count);
            Assert.AreEqual(631, Enumerable.Range(0, database.Count).Sum(i => database.Get(i).Star.Nebulae.Count));
            Assert.AreEqual("M", first.Star.Class);
            Assert.AreEqual(331161d, first.Star.RadiusKm);
            Assert.AreEqual(0.369d, first.Star.Planets[0].OrbitAU);
            Assert.AreEqual(10372d, first.Star.Planets[0].RadiusKm);
        }

        [Test]
        public void MapPosition_UsesJsonZAsHeight()
        {
            GalaxyData first = LoadDatabase().Get(0);

            Assert.AreEqual(first.X, first.MapPosition.x);
            Assert.AreEqual(first.Z, first.MapPosition.y);
            Assert.AreEqual(first.Y, first.MapPosition.z);
        }

        [Test]
        public void Get_OutOfRange_Throws()
        {
            GalaxyDatabase database = LoadDatabase();

            Assert.Throws<ArgumentOutOfRangeException>(() => database.Get(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => database.Get(database.Count));
        }
    }
}
