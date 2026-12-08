using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AstralDeep.Data;
using Newtonsoft.Json;
using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>
    /// Save files, one per pilot. A write never leaves a half file: the old one is kept as .bak.
    /// A file that cannot be read is skipped, never deleted.
    /// </summary>
    public sealed class SavePersistenceService
    {
        #region State
        // Dates stay the strings they are written as.
        private static readonly JsonSerializerSettings Format = new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
            Formatting = Formatting.Indented
        };

        private readonly string _folder;
        #endregion

        #region Construction
        public SavePersistenceService(string folder) => _folder = folder;
        #endregion

        #region Public API
        /// <summary>Every readable save, newest first.</summary>
        public IReadOnlyList<PlayerSaveState> LoadAll()
        {
            if (!Directory.Exists(_folder))
                return Array.Empty<PlayerSaveState>();

            return Directory.GetFiles(_folder)
                .Where(path => path.EndsWith(".json") || path.EndsWith(".bak"))
                .Select(Path.GetFileNameWithoutExtension)
                .Distinct()
                .Where(IsSaveId)
                .Select(Load)
                .Where(save => save != null)
                .OrderByDescending(save => save.LastSavedUtcIso, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Writes the pilot's file and stamps the time.</summary>
        public void Save(PlayerSaveState state)
        {
            RequireSaveId(state.SaveId);
            Directory.CreateDirectory(_folder);
            state.LastSavedUtcIso = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            string target = FileOf(state.SaveId, "json");
            string temporary = FileOf(state.SaveId, "tmp");
            File.WriteAllText(temporary, JsonConvert.SerializeObject(state, Format));
            if (File.Exists(target))
                File.Replace(temporary, target, FileOf(state.SaveId, "bak"));
            else
                File.Move(temporary, target);
        }

        /// <summary>Removes every file of one pilot.</summary>
        public void Delete(string saveId)
        {
            RequireSaveId(saveId);
            foreach (string extension in new[] { "json", "bak", "tmp" })
                File.Delete(FileOf(saveId, extension));
        }
        #endregion

        #region Private Methods
        // Ids become file names, so nothing but our own format is accepted.
        private static bool IsSaveId(string id) => Guid.TryParseExact(id, "N", out _);

        private static void RequireSaveId(string id)
        {
            if (!IsSaveId(id))
                throw new ArgumentException($"'{id}' is not a save id.", nameof(id));
        }

        private string FileOf(string saveId, string extension) => Path.Combine(_folder, $"{saveId}.{extension}");

        private PlayerSaveState Load(string saveId)
        {
            PlayerSaveState save = Read(FileOf(saveId, "json"), saveId) ?? Read(FileOf(saveId, "bak"), saveId);
            if (save == null)
                Debug.LogWarning($"Save '{saveId}' cannot be read; its files are left as they are.");
            else if (save.SaveVersion > PlayerSaveState.CurrentVersion)
            {
                // Not the .bak either: playing an older copy would overwrite what the newer game wrote.
                Debug.LogWarning($"Save '{saveId}' is from a newer version of the game.");
                return null;
            }

            return save;
        }

        private static PlayerSaveState Read(string path, string saveId)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                PlayerSaveState save = JsonConvert.DeserializeObject<PlayerSaveState>(File.ReadAllText(path), Format);
                PlayerRuntimeData player = save?.Player;
                if (save == null || save.SaveId != saveId || player?.Profile == null || player.Wallet == null
                    || player.Loadout == null || player.Route == null || player.Inventory?.Items == null
                    || player.Inventory.Stations == null)
                    return null;

                player.Inventory.Items.RemoveAll(held => held == null);
                foreach (ItemInstance held in player.Inventory.Items)
                {
                    held.Modules?.RemoveAll(fitted => fitted == null);
                    held.Cargo?.RemoveAll(loaded => loaded == null);
                }

                foreach (List<ItemInstance> station in player.Inventory.Stations.Values)
                    station?.RemoveAll(held => held == null);

                NavRouteState route = player.Route;
                if (route.ShipPosition != null && (route.ShipPosition.Length != 3
                    || route.ShipPosition.Any(value => double.IsNaN(value) || double.IsInfinity(value))))
                    route.ShipPosition = null;
                if (route.ShipRotation != null && (route.ShipRotation.Length != 4
                    || route.ShipRotation.Any(value => float.IsNaN(value) || float.IsInfinity(value))))
                    route.ShipRotation = null;
                route.Marked ??= new List<int>();
                route.Visited ??= new List<SystemVisit>();
                return save;
            }
            catch (Exception error) when (error is JsonException || error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read '{path}': {error.Message}");
                return null;
            }
        }
        #endregion
    }
}
