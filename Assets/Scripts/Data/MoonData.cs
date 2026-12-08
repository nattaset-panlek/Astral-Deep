namespace AstralDeep.Data
{
    public sealed class MoonData
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public float Size { get; set; }
        public bool StationOnGround { get; set; }
        public int Seed { get; set; }
        public double RadiusKm { get; set; }
        /// <summary>Kilometres from the parent planet's centre.</summary>
        public double OrbitKm { get; set; }
        /// <summary>Degrees around the parent, on the system's level plane.</summary>
        public double OrbitAngle { get; set; }
    }
}
