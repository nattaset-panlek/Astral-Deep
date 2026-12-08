using System.Collections.Generic;
using System.IO;
using System.Linq;
using AstralDeep.Data;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    /// <summary>Item.json reads into item classes, keeps what was typed and matches the texture folders.</summary>
    public sealed class ItemDatabaseTests
    {
        private static string ItemsPath => Path.Combine(Application.dataPath, "Addressable", "Data", "Item.json");

        [Test]
        public void Every_item_reads_as_its_class_with_its_own_data()
        {
            ItemDatabase database = ItemDatabase.FromJson(File.ReadAllText(ItemsPath));

            CollectionAssert.AllItemsAreUnique(database.Items.Select(item => item.Id));
            Assert.AreEqual(180, database.Items.OfType<ModuleItem>().Single(item => item.Id == "MOD_SCANNER_MK1").BasePrice);
            Assert.IsNotEmpty(database.Items.OfType<ModuleItem>().First().Effects);
            Assert.AreEqual("MAT", database.Items.OfType<ResourceItem>().Single(item => item.Id == "MAT_T0").Family);
            Assert.AreEqual(AppearanceKind.Base, database.FindAppearance("S01/Default").Kind);
            Assert.AreEqual(AppearanceKind.Skin, database.FindAppearance("S01/Sample").Kind);
        }

        [Test]
        public void Registering_again_keeps_typed_values_and_refreshes_files()
        {
            ItemDatabase database = ItemDatabase.FromJson("{ \"items\": [ { \"id\": \"ORE\", \"type\": \"resource\" } ] }");
            database.RegisterAppearance("S01", "Red", new[] { "Decoration" });
            string typed = database.ToJson()
                .Replace("\"name\": \"Red\"", "\"name\": \"Rust Red\"")
                .Replace("\"basePrice\": 0", "\"basePrice\": 900")
                .Replace("#FFFFFF", "#FF0000");

            database = ItemDatabase.FromJson(typed);
            database.RegisterAppearance("S01", "Red", new[] { "Base", "Decoration" });

            AppearanceItem row = database.FindAppearance("S01/Red");
            Assert.AreEqual(2, database.Items.Count);
            Assert.AreEqual("Rust Red", row.Name);
            Assert.AreEqual(900, row.BasePrice);
            Assert.AreEqual("#FF0000", row.Tint);
            CollectionAssert.AreEqual(new[] { "Base", "Decoration" }, row.Files);
        }

        [Test]
        public void Every_skin_folder_has_an_item_and_every_item_a_folder()
        {
            var folders = new List<string>();
            foreach (string ship in Directory.GetDirectories(Path.Combine(Application.dataPath, "Addressable", "Skins")))
            {
                foreach (string skin in Directory.GetDirectories(ship))
                    folders.Add(Describe($"{Path.GetFileName(ship)}/{Path.GetFileName(skin)}",
                        new[] { AppearanceItem.BaseFile, AppearanceItem.DecorationFile }
                            .Where(file => File.Exists(Path.Combine(skin, file + ".png")))));
            }

            ItemDatabase database = ItemDatabase.FromJson(File.ReadAllText(ItemsPath));

            CollectionAssert.AreEquivalent(folders,
                database.Items.OfType<AppearanceItem>().Select(item => Describe(item.Key, item.Files)).ToList(),
                "Run Astral Deep/Sync Ship Skins, and delete appearance items whose folder is gone.");
        }

        private static string Describe(string key, IEnumerable<string> files) => $"{key}: {string.Join(",", files)}";
    }
}
