using System.Collections.Generic;
using Newtonsoft.Json;

namespace AstralDeep.Data
{
    public sealed class PlanetData
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public float SecurityLevel { get; set; }
        public float LifeRate { get; set; }
        public string PlanetType { get; set; }
        /// <summary>Whether this planet has water. Missing values use the seeded planet look.</summary>
        public bool? HasWater { get; set; }
        public bool Ring { get; set; }
        public bool StationOnGround { get; set; }
        public float Size { get; set; }
        public int Seed { get; set; }
        public double RadiusKm { get; set; }
        /// <summary>Distance from the star in astronomical units.</summary>
        public double OrbitAU { get; set; }
        /// <summary>Degrees around the star, on the system's level plane.</summary>
        public double OrbitAngle { get; set; }

        [JsonProperty("_Moons")]
        public List<MoonData> Moons { get; set; } = new List<MoonData>();

        [JsonProperty("_Stations")]
        public List<StationData> Stations { get; set; } = new List<StationData>();
    }
}
