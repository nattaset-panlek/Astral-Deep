using System;

namespace AstralDeep.Data
{
    /// <summary>One save file: one pilot. A field added later gets its default in older files.</summary>
    public sealed class PlayerSaveState
    {
        #region Properties
        /// <summary>Raise only when a field is renamed, removed or changes meaning.</summary>
        public const int CurrentVersion = 1;

        public int SaveVersion { get; set; } = CurrentVersion;
        /// <summary>Guid "N", also the file name.</summary>
        public string SaveId { get; set; } = Guid.NewGuid().ToString("N");
        /// <summary>Written by the save service, format "o".</summary>
        public string LastSavedUtcIso { get; set; }
        public double PlayedSeconds { get; set; }
        public PlayerRuntimeData Player { get; set; } = new PlayerRuntimeData();
        #endregion
    }
}
