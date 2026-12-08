using System.Collections.Generic;
using AstralDeep.Data;
using AstralDeep.SystemView;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class PlanetLookGeneratorTests
    {
        private static PlanetLook Rocky(int seed, double au = 1d, string cls = "G") =>
            PlanetLookGenerator.Generate(seed, CelestialKind.Planet, false, true, au, cls);

        [Test]
        public void Generate_SameInputs_GiveIdenticalLooks()
        {
            PlanetLook a = Rocky(1234);
            PlanetLook b = Rocky(1234);
            Assert.AreEqual(a.Biome, b.Biome);
            Assert.AreEqual(a.PaletteIndex, b.PaletteIndex);
            Assert.AreEqual(a.NoiseOffset, b.NoiseOffset);
            Assert.AreEqual(a.NoiseScale, b.NoiseScale);
            Assert.AreEqual(a.AtmoColor, b.AtmoColor);
            Assert.AreEqual(a.RingOuterRadius, b.RingOuterRadius);
        }

        [Test]
        public void Generate_DifferentSeeds_GiveDifferentNoise()
        {
            Assert.AreNotEqual(Rocky(1).NoiseOffset, Rocky(2).NoiseOffset);
        }

        // Golden values: these lock LookVersion 1. If one fails, do not edit the number, add a new LookVersion.
        [TestCase(1, PlanetBiome.Rocky, 0, 1.80860794f, -8.603828f)]
        [TestCase(42, PlanetBiome.Desert, 0, 2.02768779f, -30.3881378f)]
        [TestCase(1337, PlanetBiome.Rocky, 0, 1.94565356f, 58.9123f)]
        [TestCase(99999, PlanetBiome.Desert, 0, 2.212606f, -4.39612961f)]
        [TestCase(-7, PlanetBiome.Rocky, 2, 2.164912f, 22.54969f)]
        public void Generate_GoldenSeeds_AreLocked(int seed, PlanetBiome biome, int palette, float scale, float offsetX)
        {
            Assert.AreEqual(1, PlanetLookGenerator.LookVersion);
            PlanetLook look = Rocky(seed);
            Assert.AreEqual(biome, look.Biome);
            Assert.AreEqual(palette, look.PaletteIndex);
            Assert.AreEqual(scale, look.NoiseScale, 1e-5f);
            Assert.AreEqual(offsetX, look.NoiseOffset.x, 1e-4f);
        }

        [Test]
        public void Biome_MoonsAndGasGiants_AreFixed()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Assert.AreEqual(PlanetBiome.Moon, PlanetLookGenerator.Generate(seed, CelestialKind.Moon, false, false, 1d, "G").Biome);
                Assert.AreEqual(PlanetBiome.Gas, PlanetLookGenerator.Generate(seed, CelestialKind.Planet, true, false, 1d, "G").Biome);
            }
        }

        [Test]
        public void Biome_HotOrbitFavoursLava_ColdOrbitFavoursIce()
        {
            int hotLava = 0, coldIce = 0, hotIce = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                if (Rocky(seed, 0.3d).Biome == PlanetBiome.Lava) hotLava++;
                if (Rocky(seed, 8d).Biome == PlanetBiome.Ice) coldIce++;
                if (Rocky(seed, 0.3d).Biome == PlanetBiome.Ice) hotIce++;
            }
            Assert.Greater(hotLava, 300);
            Assert.Greater(coldIce, 400);
            Assert.AreEqual(0, hotIce);
        }

        [Test]
        public void Biome_AHotStarMakesTheSameOrbitHotter()
        {
            int sunLava = 0, bluStarLava = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                if (Rocky(seed, 3d, "G").Biome == PlanetBiome.Lava) sunLava++;
                if (Rocky(seed, 3d, "B").Biome == PlanetBiome.Lava) bluStarLava++;
            }
            Assert.Greater(bluStarLava, sunLava);
        }

        [Test]
        public void Generate_ValuesStayInTheirRanges()
        {
            var set = PlanetPaletteSet.CreateDefault();
            for (int seed = -200; seed < 800; seed++)
            {
                PlanetLook look = Rocky(seed, 0.2d + seed % 9);
                Assert.That(Mathf.Abs(look.NoiseOffset.x), Is.LessThanOrEqualTo(64f));
                Assert.That(Mathf.Abs(look.NoiseOffset.y), Is.LessThanOrEqualTo(64f));
                Assert.That(Mathf.Abs(look.NoiseOffset.z), Is.LessThanOrEqualTo(64f));
                Assert.That(look.AtmoScale, Is.InRange(1.03f, 1.08f));
                Assert.That(look.RingInnerRadius, Is.InRange(0.62f, 0.75f));
                Assert.That(look.RingOuterRadius, Is.InRange(1.10f, 1.45f));
                Assert.That(look.RingOpacity, Is.InRange(0.45f, 0.9f));
                Assert.That(look.PaletteIndex, Is.InRange(0, set.ForBiome(look.Biome).Length - 1));
                Assert.That(look.RingPaletteIndex, Is.InRange(0, set.Rings.Length - 1));
                if (look.Biome != PlanetBiome.Moon)
                    Assert.Greater(look.AtmoDensity, 0f);
            }
        }

        [Test]
        public void Generate_NoRing_HasZeroOpacity_Moon_HasNoAtmosphere()
        {
            Assert.AreEqual(0f, PlanetLookGenerator.Generate(5, CelestialKind.Planet, false, false, 1d, "G").RingOpacity);
            Assert.AreEqual(0f, PlanetLookGenerator.Generate(5, CelestialKind.Moon, false, false, 1d, "G").AtmoDensity);
        }

        [Test]
        public void GenerateStar_IsDeterministicAndFollowsTheClass()
        {
            StarLook a = PlanetLookGenerator.GenerateStar(77, "O", Color.cyan);
            StarLook b = PlanetLookGenerator.GenerateStar(77, "O", Color.cyan);
            Assert.AreEqual(a.NoiseOffset, b.NoiseOffset);
            Assert.AreEqual(0, a.ClassIndex);
            StarLook red = PlanetLookGenerator.GenerateStar(77, "M", Color.red);
            Assert.Greater(a.EmissiveBoost, red.EmissiveBoost);
            Assert.Greater(red.SunspotStrength, a.SunspotStrength);
        }

        [TestCase("O", 0)]
        [TestCase("g", 4)]
        [TestCase("M", 6)]
        [TestCase("", 4)]
        [TestCase(null, 4)]
        [TestCase("X", 4)]
        public void ClassIndex_MapsTheSpectralLetter(string cls, int expected)
        {
            Assert.AreEqual(expected, PlanetLookGenerator.ClassIndex(cls));
        }

        [Test]
        public void RampCache_SharesTexturesAndDisposeClearsThem()
        {
            var set = PlanetPaletteSet.CreateDefault();
            using var cache = new PlanetRampCache();
            PlanetLook look = Rocky(1);
            Texture2D first = cache.GetSurface(set, look);
            Assert.AreSame(first, cache.GetSurface(set, look));
            Assert.AreEqual(PlanetRampCache.Width, first.width);
            Assert.AreEqual(1, cache.Count);

            look.HueJitter += 0.03f;
            Assert.AreNotSame(first, cache.GetSurface(set, look));
            Assert.AreEqual(2, cache.Count);

            cache.Dispose();
            Assert.AreEqual(0, cache.Count);
        }

        [Test]
        public void DefaultPalettes_CoverEveryPaletteVersionOnePicks()
        {
            var set = PlanetPaletteSet.CreateDefault();
            Assert.GreaterOrEqual(set.ForBiome(PlanetBiome.Rocky).Length, 3);
            Assert.GreaterOrEqual(set.ForBiome(PlanetBiome.Desert).Length, 2);
            Assert.GreaterOrEqual(set.ForBiome(PlanetBiome.Ice).Length, 2);
            Assert.GreaterOrEqual(set.ForBiome(PlanetBiome.Lava).Length, 2);
            Assert.GreaterOrEqual(set.ForBiome(PlanetBiome.Gas).Length, 3);
            Assert.GreaterOrEqual(set.ForBiome(PlanetBiome.Moon).Length, 2);
            Assert.GreaterOrEqual(set.Rings.Length, 3);
            Assert.AreEqual(7, set.Stars.Length);
        }

        [Test]
        public void SystemLayout_PassesSeedClassAndOrbitToTheBodies()
        {
            var star = new StarData { Name = "S", Seed = 55, Class = "K", RadiusKm = 600000d, Color = "#ffb46b" };
            star.Planets.Add(new PlanetData { Name = "P", Seed = 9, PlanetType = "None", OrbitAU = 2.5, RadiusKm = 6000d, Ring = true });
            var bodies = SystemLayout.Create(star);
            Assert.AreEqual(55, bodies[0].Seed);
            Assert.AreEqual("K", bodies[0].StarClass);
            Assert.AreEqual(2.5d, bodies[1].OrbitAU, 1e-9);
            Assert.AreEqual("K", bodies[1].StarClass);
        }
    }
}
