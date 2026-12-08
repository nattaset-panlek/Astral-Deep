namespace AstralDeep.Data
{
    /// <summary>One engine nozzle in the ship mesh's own space (metres, +Z forward). The plume leaves it backwards.</summary>
    public sealed class ShipThruster
    {
        #region Properties
        /// <summary>Centre of the nozzle face: x, y, z.</summary>
        public float[] Position { get; set; }
        /// <summary>Size of the nozzle opening.</summary>
        public float Width { get; set; }
        /// <summary>Height of the nozzle opening.</summary>
        public float Height { get; set; }
        /// <summary>How far the plume reaches.</summary>
        public float Length { get; set; }
        #endregion
    }
}
