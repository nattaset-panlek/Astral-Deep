using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>Reads and writes settings.json. A missing or broken file gives the defaults.</summary>
    public sealed class SettingsStore
    {
        #region State
        private readonly string _path;
        #endregion

        #region Properties
        public GameSettings Value { get; }
        #endregion

        #region Events
        /// <summary>A choice was made; apply it.</summary>
        public event Action Changed;
        #endregion

        #region Construction
        public SettingsStore(string path)
        {
            _path = path;
            Value = Load(path);
        }
        #endregion

        #region Public API
        /// <summary>Applies and writes what is in <see cref="Value"/>.</summary>
        public void Commit()
        {
            Changed?.Invoke();
            try
            {
                // shortcut: its own tmp-and-replace without a .bak; settings can be chosen again.
                string temporary = _path + ".tmp";
                File.WriteAllText(temporary, JsonConvert.SerializeObject(Value, Formatting.Indented));
                if (File.Exists(_path))
                    File.Replace(temporary, _path, null);
                else
                    File.Move(temporary, _path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not write '{_path}': {error.Message}");
            }
        }
        #endregion

        #region Private Methods
        private static GameSettings Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    GameSettings read = JsonConvert.DeserializeObject<GameSettings>(File.ReadAllText(path));
                    if (read != null)
                    {
                        read.Keys ??= new Dictionary<string, string>();
                        return read;
                    }
                }
            }
            catch (Exception error) when (error is JsonException || error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read '{path}', using the default settings: {error.Message}");
            }

            return new GameSettings();
        }
        #endregion
    }
}
