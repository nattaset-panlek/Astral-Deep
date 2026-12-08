namespace AstralDeep.Core
{
    public enum GameModeId
    {
        /// <summary>Galaxy overview, used to pick a star system.</summary>
        GalaxyMap,

        /// <summary>Inside one star system. Main gameplay.</summary>
        SystemView,

        /// <summary>The mode of the MainMenu scene. Last, so serialized values keep their meaning.</summary>
        MainMenu,
    }
}
