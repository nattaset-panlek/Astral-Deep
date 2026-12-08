namespace AstralDeep.Core
{
    /// <summary>What a mode needs to know when it is entered.</summary>
    public readonly struct ModeContext
    {
        public const int NoGalaxy = -1;

        public static ModeContext None => new ModeContext(NoGalaxy);

        public ModeContext(int galaxyIndex, bool isPreview = false)
        {
            GalaxyIndex = galaxyIndex;
            IsPreview = isPreview;
        }

        /// <summary>Galaxy to show, or <see cref="NoGalaxy"/>.</summary>
        public int GalaxyIndex { get; }

        /// <summary>Whether the system is displayed without moving the player ship.</summary>
        public bool IsPreview { get; }

        public bool HasGalaxy => GalaxyIndex >= 0;
    }
}
