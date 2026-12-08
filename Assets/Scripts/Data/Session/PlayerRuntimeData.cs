namespace AstralDeep.Data
{
    /// <summary>Everything about the pilot that a save keeps, one section per system.</summary>
    public sealed class PlayerRuntimeData
    {
        #region Properties
        public PilotProfile Profile { get; set; } = new PilotProfile();
        public PlayerWallet Wallet { get; set; } = new PlayerWallet();
        public Inventory Inventory { get; set; } = new Inventory();
        public ShipLoadoutData Loadout { get; set; } = new ShipLoadoutData();
        public NavRouteState Route { get; set; } = new NavRouteState();
        #endregion
    }
}
