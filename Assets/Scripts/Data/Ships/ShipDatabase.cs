using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace AstralDeep.Data
{
    /// <summary>Ship.json, looked up by ship item id.</summary>
    public sealed class ShipDatabase
    {
        #region Constants
        /// <summary>Asset address of Ship.json.</summary>
        public const string Address = "Data/Ship.json";
        /// <summary>The one material every ship is drawn with.</summary>
        public const string MaterialAddress = "Ships/Ship_Surface.mat";
        /// <summary>The one material every thruster plume is drawn with.</summary>
        public const string ThrusterMaterialAddress = "Ships/Ship_Thruster.mat";
        #endregion

        #region State
        private readonly Dictionary<string, ShipDefinition> _byId;
        #endregion

        #region Properties
        public IEnumerable<ShipDefinition> All => _byId.Values;
        #endregion

        #region Construction
        private ShipDatabase(Dictionary<string, ShipDefinition> byId) => _byId = byId;

        /// <summary>Two ships with one id throw.</summary>
        public static ShipDatabase FromJson(string json) =>
            new ShipDatabase(JObject.Parse(json)["ships"].ToObject<List<ShipDefinition>>().ToDictionary(ship => ship.Id));
        #endregion

        #region Public API
        /// <summary>One ship by item id, or null.</summary>
        public ShipDefinition Get(string id) => id != null && _byId.TryGetValue(id, out ShipDefinition found) ? found : null;
        #endregion
    }
}
