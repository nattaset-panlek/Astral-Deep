using System;
using System.Collections.Generic;
using AstralDeep.Core;
using AstralDeep.Data;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Turns a star's data into bodies at their real size and place. The generator already rolled every size and orbit,
    /// so this only converts units (km, AU, degrees) and adds no randomness.
    /// </summary>
    public static class SystemLayout
    {
        /// <summary>PlanetType of gas giants in the data; every other value is a rocky planet.</summary>
        public const string GasPlanetType = "Gas";

        /// <summary>The star first, then each planet followed by its moons.</summary>
        public static List<CelestialBody> Create(StarData star)
        {
            if (star == null)
                throw new ArgumentNullException(nameof(star));

            var starBody = new Star(star.Name, star.RadiusKm * DistanceUnits.MetresPerKm, ParseColor(star.Color), star.Seed, star.Class);
            var bodies = new List<CelestialBody> { starBody };
            foreach (PlanetData planet in star.Planets)
            {
                double3 position = OnOrbit(double3.zero, planet.OrbitAU * DistanceUnits.MetresPerAU, planet.OrbitAngle);
                var planetBody = new Planet(planet.Name, position, planet.RadiusKm * DistanceUnits.MetresPerKm, starBody, planet.Seed,
                    planet.OrbitAU, planet.PlanetType == GasPlanetType, planet.Ring, planet.HasWater);
                bodies.Add(planetBody);

                foreach (MoonData moon in planet.Moons)
                {
                    double3 moonPosition = OnOrbit(position, moon.OrbitKm * DistanceUnits.MetresPerKm, moon.OrbitAngle);
                    bodies.Add(new Moon(moon.Name, moonPosition, moon.RadiusKm * DistanceUnits.MetresPerKm, planetBody, moon.Seed));
                }
            }
            return bodies;
        }

        /// <summary>The star's stations, planet by planet, then its mining sites and nebulae. bodies is what <see cref="Create"/> made from the same star.</summary>
        public static List<SpaceSite> CreateSites(StarData star, IReadOnlyList<CelestialBody> bodies, StationPool pool = null, int galaxy = 0)
        {
            var sites = new List<SpaceSite>();
            int next = 0;
            foreach (CelestialBody body in bodies)
            {
                if (body is not Planet)
                    continue;
                PlanetData planet = star.Planets[next];
                foreach (StationData station in planet.Stations)
                {
                    int seed = StationAssembly.SeedOf(planet.Seed, station.Index);
                    StationLayout layout = pool == null ? null : StationAssembly.Select(pool, seed, station.Size);
                    StationBox[] hull = layout == null ? null : StationAssembly.Hull(pool, layout);
                    sites.Add(new Station(station.Name, OnOrbit(body.Position, station.OrbitKm * DistanceUnits.MetresPerKm, station.OrbitAngle), body,
                        seed, station.Size, hull, $"{galaxy}:{next}:{station.Index}", station.Technology,
                        layout == null ? null : StationDocking.Bays(pool, layout)));
                }
                next++;
            }
            foreach (MiningSiteData site in star.MiningSites)
                sites.Add(new MiningSite(site.Name, OnOrbit(double3.zero, site.OrbitAU * DistanceUnits.MetresPerAU, site.OrbitAngle), bodies[0]));
            foreach (NebulaData nebula in star.Nebulae)
                sites.Add(new Nebula(nebula.Name, PositionOf(nebula), nebula.RadiusKm * 1000d, bodies[0]));
            return sites;
        }

        /// <summary>The middle of a nebula's cloud, in metres from the star.</summary>
        public static double3 PositionOf(NebulaData nebula) => OnOrbit(double3.zero, nebula.OrbitAU * DistanceUnits.MetresPerAU, nebula.OrbitAngle);

        /// <summary>A point on the level circle of the given radius around center, at angle degrees.</summary>
        public static double3 OnOrbit(double3 center, double radius, double angle)
        {
            double radians = math.radians(angle);
            return center + new double3(math.cos(radians) * radius, 0d, math.sin(radians) * radius);
        }

        private static Color ParseColor(string hex)
        {
            return hex != null && ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
        }
    }
}
