namespace AstralDeep.Ships
{
    /// <summary>What a ship does when it reaches the point it was sent to.</summary>
    public enum ArrivalMode
    {
        /// <summary>Pass through the point and keep flying straight.</summary>
        FlyThrough,

        /// <summary>Circle the point at the ship's orbit radius until given a new order.</summary>
        Orbit,
    }
}
