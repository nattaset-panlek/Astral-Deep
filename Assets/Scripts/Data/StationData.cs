namespace AstralDeep.Data
{
    public sealed class StationData
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Size { get; set; }
        public int Factions { get; set; }
        public int Technology { get; set; }
        /// <summary>Kilometres from the parent planet's centre.</summary>
        public double OrbitKm { get; set; }
        /// <summary>Degrees around the parent, on the system's level plane.</summary>
        public double OrbitAngle { get; set; }
    }
}
