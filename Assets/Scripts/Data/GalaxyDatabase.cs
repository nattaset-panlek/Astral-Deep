using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AstralDeep.Data
{
    /// <summary>All galaxies, read once from JSON. Galaxies are addressed by their position in the list.</summary>
    public sealed class GalaxyDatabase
    {
        #region State
        private readonly List<GalaxyData> _galaxies;
        #endregion

        #region Properties
        public IReadOnlyList<GalaxyData> Galaxies => _galaxies;
        public int Count => _galaxies.Count;
        #endregion

        #region Construction
        private GalaxyDatabase(List<GalaxyData> galaxies)
        {
            _galaxies = galaxies;
        }

        /// <summary>Parses the galaxies.json format.</summary>
        public static GalaxyDatabase FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Galaxy JSON is empty.", nameof(json));

            List<GalaxyData> galaxies = JsonConvert.DeserializeObject<List<GalaxyData>>(json);
            if (galaxies == null)
                throw new FormatException("Galaxy JSON did not contain a list of galaxies.");

            return new GalaxyDatabase(galaxies);
        }
        #endregion

        #region Public API
        /// <summary>Returns the galaxy at the given list position.</summary>
        public GalaxyData Get(int index)
        {
            if (!IsValidIndex(index))
                throw new ArgumentOutOfRangeException(nameof(index), index, $"There are {Count} galaxies.");

            return _galaxies[index];
        }

        public bool IsValidIndex(int index) => index >= 0 && index < _galaxies.Count;
        #endregion
    }
}
