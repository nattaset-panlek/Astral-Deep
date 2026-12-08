using System.Collections.Generic;
using AstralDeep.Data;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class SolarSystemBuilderTests
    {
        private GameObject _root;
        private SolarSystemBuilder _builder;
        private GalaxyData _galaxy;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("SolarSystemBuilderTest");
            _builder = _root.AddComponent<SolarSystemBuilder>();
            _galaxy = GalaxyDatabaseTests.LoadDatabase().Get(0);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Build_CreatesOneVisualPerBody()
        {
            _builder.Build(_galaxy);

            Assert.IsTrue(_builder.IsBuilt);
            Assert.AreEqual(_builder.Bodies.Count, _builder.Visuals.Count);
            Assert.AreEqual(_galaxy.Star.Name, _builder.Visuals[0].name);
            Assert.AreEqual(_galaxy.Star.Planets[0].Name, _builder.Visuals[1].name);
        }

        [Test]
        public void Build_UsesOneCloudMaterialForWaterBearingPlanets()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanetModel>(
                "Assets/AstralDeep/SystemView/Prefabs/RockyPlanet.prefab");
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/AstralDeep/SystemView/Materials/Planet/PlanetCloud.mat");
            Assert.IsNotNull(material);
            using var settings = new UnityEditor.SerializedObject(_builder);
            settings.FindProperty("_rockyPrefab").objectReferenceValue = prefab;
            settings.FindProperty("_gasPrefab").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanetModel>(
                "Assets/AstralDeep/SystemView/Prefabs/GasPlanet.prefab");
            settings.FindProperty("_cloudMaterial").objectReferenceValue = material;
            settings.ApplyModifiedPropertiesWithoutUndo();

            GalaxyData galaxy = GalaxyDatabase.FromJson(@"[{""Index"":0,""_Spheres"":{""Name"":""Star"",""RadiusKm"":600000,""_Planets"":[
                {""Name"":""Wet A"",""Seed"":1,""HasWater"":true,""OrbitAU"":1,""RadiusKm"":6000,""_Moons"":[{""Name"":""Moon"",""RadiusKm"":1000}]},
                {""Name"":""Wet B"",""HasWater"":true,""OrbitAU"":2,""RadiusKm"":4500},
                {""Name"":""Dry"",""Seed"":3,""HasWater"":false,""OrbitAU"":1,""RadiusKm"":5000},
                {""Name"":""Gas"",""HasWater"":true,""PlanetType"":""Gas"",""OrbitAU"":4,""RadiusKm"":20000},
                {""Name"":""Seeded Wet"",""Seed"":3,""OrbitAU"":1,""RadiusKm"":5000},
                {""Name"":""Seeded Dry"",""Seed"":1,""OrbitAU"":1,""RadiusKm"":5000}
            ]}}]").Get(0);
            _builder.Build(galaxy);

            Assert.IsNull(_builder.Visuals[0].Find("CloudShell"));
            Assert.IsNull(_builder.Visuals[2].Find("CloudShell"));
            Assert.IsNull(_builder.Visuals[4].Find("CloudShell"));
            Assert.IsNull(_builder.Visuals[5].Find("CloudShell"));
            Assert.IsNull(_builder.Visuals[7].Find("CloudShell"));
            foreach (int index in new[] { 1, 3, 6 })
            {
                Transform body = _builder.Visuals[index];
                Transform shell = body.Find("CloudShell");
                Assert.IsNotNull(shell);
                Assert.Greater(shell.localScale.x, 1f);
                var renderer = shell.GetComponent<MeshRenderer>();
                Assert.AreSame(material, renderer.sharedMaterial);
                var model = body.GetComponent<PlanetModel>();
                model.ApplyLodState(new PlanetLodState(0, 6f, 0f, 1f, 200f, 1f, 1f), Vector3.zero, 6f);
                Assert.IsTrue(renderer.enabled);
                Assert.Less(shell.localScale.x, body.Find("Shell").localScale.x);
                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                Assert.IsFalse(properties.HasColor("_CloudColor"));
                Assert.IsFalse(properties.HasVector("_NoiseOffset"));
                Assert.IsTrue(properties.HasVector("_BodyParamsWS"));
                model.ApplyLodState(new PlanetLodState(3, 0f, 0f, 1f, 4f, 0f, 0f), Vector3.zero, 6f);
                Assert.IsFalse(renderer.enabled);
            }
        }

        [Test]
        public void Sync_PlacesBodiesRelativeToCamera_AtScale()
        {
            _builder.Build(_galaxy);
            CelestialBody planet = _builder.Bodies[1];
            double3 camera = planet.Position + new double3(0d, 0d, -5_000_000d);

            _builder.Sync(camera);

            // 5,000 km at 1 unit per 1,000 km.
            Assert.AreEqual(5f, _builder.Visuals[1].position.z, 0.001f);
            Assert.AreEqual((float)(planet.Radius * 2d * SolarSystemBuilder.Scale), _builder.Visuals[1].localScale.x, 0.001f);
        }

        [Test]
        public void OrbitLines_FormClosedRing_WithEachCornerPointingAtTheOtherEnd()
        {
            _builder.Build(_galaxy);
            Mesh mesh = _root.transform.Find("Orbits").GetChild(0).GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            var toOtherEnd = new List<Vector3>();
            mesh.GetUVs(0, toOtherEnd);

            for (int i = 0; i < points.Length; i += 4)
            {
                Assert.Less(Vector3.Distance(points[i + 2], points[i] + toOtherEnd[i]), 0.1f);
                Assert.Less(Vector3.Distance(points[i], points[i + 2] + toOtherEnd[i + 2]), 0.1f);
                Assert.AreEqual(points[(i + 4) % points.Length], points[i + 2]);
            }
        }

        [Test]
        public void ShowSatelliteOrbits_DrawsOneRingPerMoon_AroundThePlanet()
        {
            GalaxyData galaxy = null;
            foreach (GalaxyData candidate in GalaxyDatabaseTests.LoadDatabase().Galaxies)
            {
                if (candidate.Star != null && candidate.Star.Planets.Exists(p => p.Moons.Count > 1))
                {
                    galaxy = candidate;
                    break;
                }
            }
            _builder.Build(galaxy);
            PlanetData data = galaxy.Star.Planets.Find(p => p.Moons.Count > 1);
            CelestialBody planet = null;
            foreach (CelestialBody body in _builder.Bodies)
                planet = body.Name == data.Name ? body : planet;

            _builder.ShowSatelliteOrbits(planet, _builder.Bodies);
            _builder.Sync(planet.Position + new double3(0d, 0d, -5_000_000d));
            Transform rings = _root.transform.Find("SatelliteOrbits");

            Assert.AreEqual(data.Moons.Count, rings.childCount);
            Assert.AreEqual(5f, rings.position.z, 0.001f);

            _builder.ShowSatelliteOrbits(null, _builder.Bodies);
            Assert.AreEqual(0, rings.childCount);
        }

        [Test]
        public void SystemLineShader_Compiles()
        {
            Shader shader = Shader.Find("AstralDeep/SystemLine");

            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void Nebulae_AreDrawnAtTheirSites_AtDataSize()
        {
            GalaxyData galaxy = null;
            foreach (GalaxyData candidate in GalaxyDatabaseTests.LoadDatabase().Galaxies)
            {
                if (candidate.Star != null && candidate.Star.Nebulae.Count > 1)
                {
                    galaxy = candidate;
                    break;
                }
            }
            _builder.Build(galaxy);
            foreach (SpaceObject site in SystemLayout.CreateSites(galaxy.Star, _builder.Bodies))
            {
                if (site is not Nebula)
                    continue;
                _builder.Sync(site.Position + new double3(0d, 0d, -5_000_000d));
                Transform cloud = _root.transform.Find(site.Name);

                Assert.AreEqual(5f, cloud.position.z, 0.001f);
                Assert.Greater(site.FocusDistance * SolarSystemBuilder.Scale, cloud.localScale.x * 0.5f, "Focus shows the cloud from outside");
                Assert.AreEqual((float)(galaxy.Star.Nebulae.Find(n => n.Name == site.Name).RadiusKm / 500d), cloud.localScale.x, 0.01f);
            }
        }

        [Test]
        public void NebulaLook_ComesOnlyFromTheSeed()
        {
            NebulaLook look = NebulaLook.FromSeed(123456789);

            Assert.AreEqual(look, NebulaLook.FromSeed(123456789));
            Assert.AreNotEqual(look.Shape, NebulaLook.FromSeed(123456790).Shape);
            foreach (int seed in new[] { 0, 1, int.MaxValue - 1 })
                Assert.That(NebulaLook.FromSeed(seed).StyleRoll, Is.GreaterThanOrEqualTo(0d).And.LessThan(1d));
        }

        [Test]
        public void Clear_RemovesEverythingBuilt()
        {
            _builder.Build(_galaxy);
            _builder.Clear();

            Assert.IsFalse(_builder.IsBuilt);
            Assert.AreEqual(0, _builder.Visuals.Count);
            Assert.AreEqual(0, _root.transform.childCount);
        }
    }
}
