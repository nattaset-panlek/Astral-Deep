using System;
using AstralDeep.Data;

namespace AstralDeep.Core
{
    /// <summary>
    /// The one place to ask for item data and for what the player has. It keeps nothing of its own: both come
    /// from the <see cref="GameModeManager"/>.
    /// </summary>
    public static class GameData
    {
        #region State
        private static GameModeManager _manager;
        #endregion

        #region Properties
        /// <summary>Every item definition, read once at boot.</summary>
        public static ItemDatabase Database => _manager != null && _manager.Items != null
            ? _manager.Items
            : throw new InvalidOperationException("Items are not loaded yet: play from the Boot scene.");

        /// <summary>Models and base stats of every ship, read once at boot.</summary>
        public static ShipDatabase Ships => _manager != null && _manager.Ships != null
            ? _manager.Ships
            : throw new InvalidOperationException("Ships are not loaded yet: play from the Boot scene.");

        /// <summary>The pilot being played; only while the Game scene is open.</summary>
        public static PlayerCommands Player => _manager != null && _manager.Session?.Commands != null
            ? _manager.Session.Commands
            : throw new InvalidOperationException("There is no player outside the Game scene.");
        #endregion

        #region Internal
        internal static void Bind(GameModeManager manager) => _manager = manager;
        #endregion
    }
}
