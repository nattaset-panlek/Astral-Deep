using Newtonsoft.Json;
using UnityEngine;

namespace AstralDeep.Data
{
    /// <summary>One galaxy entry from galaxies.json.</summary>
    public sealed class GalaxyData
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public string Seed { get; set; }
        public float SecurityLevel { get; set; }

        [JsonProperty("_Spheres")]
        public StarData Star { get; set; }

        /// <summary>Position on the galaxy map. The JSON stores height in Z, Unity uses Y.</summary>
        [JsonIgnore]
        public Vector3 MapPosition => new Vector3(X, Z, Y);
    }
}
