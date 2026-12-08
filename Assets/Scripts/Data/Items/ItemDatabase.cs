using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AstralDeep.Data
{
    /// <summary>
    /// Item.json, read into one class per kind of item. It keeps the document it read, so writing it back
    /// leaves everything it did not touch.
    /// </summary>
    public sealed class ItemDatabase
    {
        #region Constants
        /// <summary>Asset address of Item.json.</summary>
        public const string Address = "Data/Item.json";

        private const string AppearanceType = "appearance";
        #endregion

        #region State
        private readonly JObject _document;
        private readonly JArray _rows;
        private List<Item> _items;
        private Dictionary<string, Item> _byId;
        #endregion

        #region Properties
        public IReadOnlyList<Item> Items => _items ?? (_items = _rows.OfType<JObject>().Select(Read).ToList());
        #endregion

        #region Construction
        private ItemDatabase(JObject document)
        {
            _document = document;
            if (!(_document["items"] is JArray rows))
                _document["items"] = rows = new JArray();
            _rows = rows;
        }

        /// <summary>Reads Item.json; empty text has no items.</summary>
        public static ItemDatabase FromJson(string json) =>
            new ItemDatabase(string.IsNullOrWhiteSpace(json) ? new JObject() : JObject.Parse(json));
        #endregion

        #region Public API
        /// <summary>One item by id, or null. Two items with one id throw.</summary>
        public Item GetItem(string id)
        {
            if (_byId == null)
                _byId = Items.ToDictionary(item => item.Id);
            return id != null && _byId.TryGetValue(id, out Item found) ? found : null;
        }

        /// <summary>The look named "S01/RustRed", or null.</summary>
        public AppearanceItem FindAppearance(string key) =>
            Items.OfType<AppearanceItem>().FirstOrDefault(item => item.Key == key);

        /// <summary>Adds a texture folder as a new item. An item that exists keeps what was typed into it.</summary>
        public void RegisterAppearance(string ship, string variant, IEnumerable<string> files)
        {
            JObject row = _rows.OfType<JObject>().FirstOrDefault(item => (string)item["type"] == AppearanceType
                && (string)item[AppearanceType]?["ship"] == ship && (string)item[AppearanceType]?["variant"] == variant);
            if (row == null)
                _rows.Add(row = NewAppearance(ship, variant));

            row[AppearanceType]["files"] = new JArray(files.Cast<object>().ToArray());
            _items = null;
            _byId = null;
        }

        public string ToJson() => _document.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";
        #endregion

        #region Private Methods
        // The fields of the block named after the type ("module": { ... }) belong to the item itself.
        private static Item Read(JObject row)
        {
            var type = (string)row["type"];
            var flat = (JObject)row.DeepClone();
            if (type != null && row[type] is JObject details)
                flat.Merge(details);

            return (Item)flat.ToObject(ClassOf(type, (string)row["id"]));
        }

        private static Type ClassOf(string type, string id)
        {
            switch (type)
            {
                case "currency": return typeof(CurrencyItem);
                case "resource": return typeof(ResourceItem);
                case "consumable": return typeof(ConsumableItem);
                case "module": return typeof(ModuleItem);
                case "blueprint": return typeof(BlueprintItem);
                case "collectable": return typeof(CollectableItem);
                case "quest": return typeof(QuestItem);
                case "ship": return typeof(ShipItem);
                case AppearanceType: return typeof(AppearanceItem);
                default: throw new FormatException($"Item '{id}' has the unknown type '{type}'.");
            }
        }

        private static JObject NewAppearance(string ship, string variant) => new JObject
        {
            ["id"] = $"APP_{ship}_{variant}".ToUpperInvariant(),
            ["type"] = AppearanceType,
            ["name"] = variant,
            ["description"] = string.Empty,
            ["tier"] = 0,
            ["basePrice"] = 0,
            ["storage"] = "hangar",
            ["cargoUnits"] = 0,
            ["massT"] = 0,
            ["maxStack"] = 1,
            [AppearanceType] = new JObject
            {
                ["kind"] = variant == AppearanceItem.DefaultVariant ? "base" : "skin",
                ["ship"] = ship,
                ["variant"] = variant,
                ["tint"] = "#FFFFFF",
                ["files"] = new JArray()
            }
        };
        #endregion
    }
}
