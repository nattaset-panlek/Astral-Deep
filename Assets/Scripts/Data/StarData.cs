using System.Collections.Generic;
using Newtonsoft.Json;

namespace AstralDeep.Data
{
    /// <summary>The star at the centre of a galaxy's system, with everything that orbits it.</summary>
    public sealed class StarData
    {
        public string Name { get; set; }
        public int Seed { get; set; }
        /// <summary>Spectral class: M, K, G, F, A, B or O.</summary>
        public string Class { get; set; }
        public double RadiusKm { get; set; }
        /// <summary>Hex colour such as "#fff4ea".</summary>
        public string Color { get; set; }

        [JsonProperty("_Planets")]
        public List<PlanetData> Planets { get; set; } = new List<PlanetData>();

        [JsonProperty("_MiningSites")]
        public List<MiningSiteData> MiningSites { get; set; } = new List<MiningSiteData>();

        [JsonProperty("_Nebulae")]
        public List<NebulaData> Nebulae { get; set; } = new List<NebulaData>();
    }
}
