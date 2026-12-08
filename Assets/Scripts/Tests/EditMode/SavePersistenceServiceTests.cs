using System;
using System.Collections.Generic;
using System.IO;
using AstralDeep.Core;
using AstralDeep.Data;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    /// <summary>A save comes back as it was written, and a bad file never costs the player theirs.</summary>
    public sealed class SavePersistenceServiceTests
    {
        private string _folder;
        private SavePersistenceService _saves;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "astraldeep-saves-" + Guid.NewGuid().ToString("N"));
            _saves = new SavePersistenceService(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
        }

        [Test]
        public void What_is_written_comes_back()
        {
            PlayerSaveState save = Pilot("Nara", 40);
            save.PlayedSeconds = 12.5;
            save.Player.Route.CurrentGalaxyIndex = 7;
            save.Player.Route.ShipPosition = new[] { 1e11, -2.5, 3 };
            save.Player.Route.ActiveRoute = new[] { 7, 8 };
            save.Player.Route.Preference = RoutePreference.Safer;
            save.Player.Route.Marked.Add(5);
            save.Player.Route.Visited.Add(new SystemVisit { System = 7, LastUtcIso = "2026-12-06T14:32:00.0000000Z" });

            _saves.Save(save);
            PlayerSaveState read = _saves.LoadAll()[0];
            CollectionAssert.AreEqual(new[] { 7, 8 }, read.Player.Route.ActiveRoute);
            Assert.AreEqual(RoutePreference.Safer, read.Player.Route.Preference);
            CollectionAssert.AreEqual(new[] { 5 }, read.Player.Route.Marked);
            Assert.AreEqual(7, read.Player.Route.Visited[0].System);
            Assert.AreEqual("2026-12-06T14:32:00.0000000Z", read.Player.Route.Visited[0].LastUtcIso);

            Assert.AreEqual(save.SaveId, read.SaveId);
            Assert.AreEqual(save.LastSavedUtcIso, read.LastSavedUtcIso);
            Assert.AreEqual(12.5, read.PlayedSeconds);
            Assert.AreEqual("Nara", read.Player.Profile.PilotName);
            Assert.AreEqual(40, read.Player.Wallet.Credits);
            Assert.AreEqual(7, read.Player.Route.CurrentGalaxyIndex);
            CollectionAssert.AreEqual(save.Player.Route.ShipPosition, read.Player.Route.ShipPosition);
        }

        [Test]
        public void The_inventory_comes_back_and_an_older_save_gets_an_empty_one()
        {
            PlayerSaveState save = Pilot("Nara", 40);
            save.Player.Inventory.Items.Add(new ItemInstance { InstanceId = 3, ItemId = "MAT_T0", Quantity = 2 });
            save.Player.Inventory.Items[0].Modules = new List<ItemInstance> { new ItemInstance { InstanceId = 1, ItemId = "MOD_SCANNER_MK1", Quantity = 1 } };
            save.Player.Inventory.Items[0].Cargo = new List<ItemInstance> { new ItemInstance { InstanceId = 2, ItemId = "GAS_T0", Quantity = 4 } };
            save.Player.Inventory.Items[0].HullPoints = 73;
            save.Player.Inventory.Stations["A"] = new List<ItemInstance> { new ItemInstance { InstanceId = 5, ItemId = "MAT_T1", Quantity = 9 } };
            save.Player.Inventory.NextInstanceId = 4;
            save.Player.Loadout.ShipInstanceId = 3;
            _saves.Save(save);

            PlayerRuntimeData read = _saves.LoadAll()[0].Player;
            Assert.AreEqual(3, read.Inventory.Items[0].InstanceId);
            Assert.AreEqual(2, read.Inventory.Items[0].Quantity);
            Assert.AreEqual("MOD_SCANNER_MK1", read.Inventory.Items[0].Modules[0].ItemId);
            Assert.AreEqual(4, read.Inventory.Items[0].Cargo[0].Quantity);
            Assert.AreEqual(73, read.Inventory.Items[0].HullPoints);
            Assert.AreEqual(9, read.Inventory.Stations["A"][0].Quantity);
            Assert.AreEqual(4, read.Inventory.NextInstanceId);
            Assert.AreEqual(3, read.Loadout.ShipInstanceId);

            string path = Path.Combine(_folder, save.SaveId + ".json");
            // Renamed, so the reader sees a file with no inventory, as an older game wrote it.
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"Inventory\":", "\"Unknown\":"));

            Assert.IsEmpty(_saves.LoadAll()[0].Player.Inventory.Items);
        }

        [Test]
        public void A_broken_file_falls_back_to_the_previous_write()
        {
            PlayerSaveState save = Pilot("Nara", 40);
            _saves.Save(save);
            save.Player.Wallet.Credits = 110;
            _saves.Save(save);
            Assert.AreEqual(110, _saves.LoadAll()[0].Player.Wallet.Credits);

            File.WriteAllText(Path.Combine(_folder, save.SaveId + ".json"), "{ broken");

            Assert.AreEqual(40, _saves.LoadAll()[0].Player.Wallet.Credits);
        }

        [Test]
        public void A_save_from_a_newer_game_is_skipped_and_kept()
        {
            PlayerSaveState save = Pilot("Nara", 40);
            save.SaveVersion = PlayerSaveState.CurrentVersion + 1;
            _saves.Save(save);

            Assert.IsEmpty(_saves.LoadAll());
            FileAssert.Exists(Path.Combine(_folder, save.SaveId + ".json"));
        }

        [Test]
        public void Delete_leaves_nothing_and_refuses_other_names()
        {
            PlayerSaveState save = Pilot("Nara", 40);
            _saves.Save(save);
            _saves.Save(save);

            _saves.Delete(save.SaveId);

            Assert.IsEmpty(Directory.GetFiles(_folder));
            Assert.Throws<ArgumentException>(() => _saves.Delete("../settings"));
        }

        private static PlayerSaveState Pilot(string name, int credits)
        {
            var save = new PlayerSaveState();
            save.Player.Profile.PilotName = name;
            save.Player.Wallet.Credits = credits;
            return save;
        }
    }
}
