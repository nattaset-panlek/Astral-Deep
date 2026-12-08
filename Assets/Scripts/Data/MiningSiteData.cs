namespace AstralDeep.Data
{
    public sealed class MiningSiteData
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public float Size { get; set; }
        public int Seed { get; set; }
        /// <summary>Distance from the star in astronomical units.</summary>
        public double OrbitAU { get; set; }
        /// <summary>Degrees around the star, on the system's level plane.</summary>
        public double OrbitAngle { get; set; }
    }
}
