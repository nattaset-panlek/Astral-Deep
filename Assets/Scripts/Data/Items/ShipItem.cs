namespace AstralDeep.Data
{
    /// <summary>A ship the player can own. Its model and stats are in Ship.json, under the same id.</summary>
    public sealed class ShipItem : Item
    {
        #region Properties
        public string Hull { get; set; }
        public string Role { get; set; }
        public double LengthM { get; set; }
        #endregion
    }
}
