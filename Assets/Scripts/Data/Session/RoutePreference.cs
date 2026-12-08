namespace AstralDeep.Data
{
    /// <summary>Which way to a destination is best (GDD 01, Auto-Route). Saved as a number: add new ones at the end.</summary>
    public enum RoutePreference
    {
        Shortest,
        Safer,
        LessSecure,
    }
}
