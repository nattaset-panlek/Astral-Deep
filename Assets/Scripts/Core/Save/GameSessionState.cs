using AstralDeep.Data;

namespace AstralDeep.Core
{
    /// <summary>The pilot being played. Exists only while the Game scene is open.</summary>
    public sealed class GameSessionState
    {
        #region Properties
        public PlayerSaveState Save { get; }
        public PlayerRuntimeData Player => Save.Player;

        /// <summary>The rules over <see cref="Player"/>; one for the whole session, so its events last.</summary>
        public PlayerCommands Commands { get; internal set; }

        /// <summary>The rules over <see cref="PlayerRuntimeData.Route"/>.</summary>
        public NavCommands Navigation { get; internal set; }

        /// <summary>False for the developer shortcut into flight: nothing is written.</summary>
        public bool IsPersistent { get; }
        #endregion

        #region Construction
        public GameSessionState(PlayerSaveState save, bool isPersistent)
        {
            Save = save;
            IsPersistent = isPersistent;
        }
        #endregion
    }
}
