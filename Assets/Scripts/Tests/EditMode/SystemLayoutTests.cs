using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;

namespace AstralDeep.Tests
{
    public sealed class SystemLayoutTests
    {
        [Test]
        public void Create_StarAtOrigin_ThenPlanetsWithTheirMoons()
        {
            StarData star = GalaxyDatabaseTests.LoadDatabase().Get(0).Star;

            var bodies = SystemLayout.Create(star);

            int moons = star.Planets.Sum(p => p.Moons.Count);
            Assert.AreEqual(1 + star.Planets.Count + moons, bodies.Count);
            Assert.AreEqual(CelestialKind.Star, bodies[0].Kind);
            Assert.AreEqual(double3.zero, bodies[0].Position);
            Assert.AreEqual(star.RadiusKm * 1000d, bodies[0].Radius);

            PlanetData first = star.Planets[0];
            Assert.AreEqual(first.OrbitAU * DistanceUnits.MetresPerAU, math.length(bodies[1].Position), 1d);
            Assert.AreEqual(first.RadiusKm * 1000d, bodies[1].Radius);
        }

        [Test]
        public void Create_EveryMoonClearsItsPlanet_InEverySystem()
        {
            GalaxyDatabase database = GalaxyDatabaseTests.LoadDatabase();
            for (int g = 0; g < database.Count; g++)
            {
                CelestialBody planet = null;
                foreach (CelestialBody body in SystemLayout.Create(database.Get(g).Star))
                {
                    if (body.Kind == CelestialKind.Planet)
                        planet = body;
                    else if (body.Kind == CelestialKind.Moon)
                        Assert.Greater(math.length(body.Position - planet.Position), planet.Radius + body.Radius, body.Name);
                }
            }
        }

        [Test]
        public void CreateSites_GivesEverySiteItsParent_InEverySystem()
        {
            GalaxyDatabase database = GalaxyDatabaseTests.LoadDatabase();
            for (int g = 0; g < database.Count; g++)
            {
                StarData star = database.Get(g).Star;
                var bodies = SystemLayout.Create(star);
                var sites = SystemLayout.CreateSites(star, bodies);

                Assert.AreEqual(star.Planets.Sum(p => p.Stations.Count) + star.MiningSites.Count + star.Nebulae.Count, sites.Count);
                foreach (PlanetData planet in star.Planets)
                {
                    foreach (StationData station in planet.Stations)
                        Assert.IsTrue(sites.Any(s => s is Station && s.Name == station.Name && s.Parent.Name == planet.Name), station.Name);
                }
                Assert.IsTrue(sites.OfType<MiningSite>().All(s => s.Parent == bodies[0]));
                foreach (NebulaData nebula in star.Nebulae)
                {
                    SpaceSite site = sites.Single(s => s is Nebula && s.Name == nebula.Name);
                    Assert.AreEqual(bodies[0], site.Parent);
                    Assert.AreEqual(nebula.OrbitAU * DistanceUnits.MetresPerAU, math.length(site.Position), 1d);
                    foreach (CelestialBody body in bodies)
                        Assert.Greater(math.length(site.Position - body.Position), nebula.RadiusKm * DistanceUnits.MetresPerKm + body.Radius, $"{nebula.Name} covers {body.Name}");
                }
            }
        }

        [Test]
        public void FlightDistances_PerKind()
        {
            var star = new Star("S", 1e9, UnityEngine.Color.white);
            var planet = new Planet("P", new double3(1e11, 0d, 0d), 6e6, star);
            SpaceObject[] objects = { star, planet, new Moon("M", planet.Position, 1e6, planet), new Station("T", planet.Position, planet), new MiningSite("A", planet.Position, star) };

            CollectionAssert.AreEqual(new[] { 1.5e9, 7e6, 2e6, 100d, 1000d }, objects.Select(o => o.LandingRadius));
            CollectionAssert.AreEqual(new[] { 1.25e9, 6.05e6, 1.05e6, 50d, 500d }, objects.Select(o => o.KeepOutRadius));
        }

        [Test]
        public void OnOrbit_ZeroDegrees_IsAlongX()
        {
            double3 point = SystemLayout.OnOrbit(new double3(1d, 2d, 3d), 10d, 0d);

            Assert.AreEqual(11d, point.x, 1e-9);
            Assert.AreEqual(2d, point.y, 1e-9);
            Assert.AreEqual(3d, point.z, 1e-9);
        }
    }
}
