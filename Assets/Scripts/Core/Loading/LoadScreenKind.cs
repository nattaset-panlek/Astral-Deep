namespace AstralDeep.Core
{
    /// <summary>What the loading screen shows while a <see cref="LoadRequest"/> runs.</summary>
    public enum LoadScreenKind
    {
        Boot,       // wordmark + icon, before the first mode; starts fully covered
        Progress,   // icon + names + bar
        Waiting,    // icon + names, length unknown
    }
}
