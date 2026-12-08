namespace AstralDeep.Data
{
    /// <summary>A gas cloud inside a star system: scenery or a place to harvest gas.</summary>
    public sealed class NebulaData
    {
        public int Index { get; set; }
        public string Name { get; set; }
        /// <summary>10 to 100; <see cref="RadiusKm"/> follows from it.</summary>
        public float Size { get; set; }
        public int Seed { get; set; }
        public double RadiusKm { get; set; }
        /// <summary>Distance from the star in astronomical units.</summary>
        public double OrbitAU { get; set; }
        /// <summary>Degrees around the star, on the system's level plane.</summary>
        public double OrbitAngle { get; set; }
    }
}
