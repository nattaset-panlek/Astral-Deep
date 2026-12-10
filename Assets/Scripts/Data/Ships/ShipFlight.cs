namespace AstralDeep.Data
{
    /// <summary>Base flight stats; units are those of AstralDeep.Ships.ShipStats.</summary>
    public sealed class ShipFlight
    {
        #region Properties
        public float MaxSpeed { get; set; }
        public float Acceleration { get; set; }
        public float TurnRate { get; set; }
        public float TurnAcceleration { get; set; }
        public float MaxOrderRadius { get; set; }
        public float OrbitRadius { get; set; }
        public float CruiseSpeed { get; set; }
        public float CruiseAcceleration { get; set; }
        public float CruiseTurnRate { get; set; }
        public float CruiseChargeTime { get; set; }
        public float WarpSpeed { get; set; }
        public float WarpAcceleration { get; set; }
        public float WarpDeceleration { get; set; }
        #endregion
    }
}
