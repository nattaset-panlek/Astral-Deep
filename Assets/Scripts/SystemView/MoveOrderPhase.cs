namespace AstralDeep.SystemView
{
    /// <summary>Steps of placing a move order: A starts it, a click locks the radius, a click locks the height.</summary>
    public enum MoveOrderPhase
    {
        None,
        Radius,
        Height,
    }
}
