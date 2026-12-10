using System;
using AstralDeep.Core;
using AstralDeep.Data;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    /// <summary>Holds, storages, money and modules keep their rules.</summary>
    public sealed class PlayerCommandsTests
    {
        private const string Items = @"{ ""items"": [
            { ""id"": ""CUR_CREDIT"", ""type"": ""currency"", ""storage"": ""wallet"" },
            { ""id"": ""ORE"", ""basePrice"": 10, ""type"": ""resource"", ""storage"": ""cargo"", ""cargoUnits"": 1 },
            { ""id"": ""CELL"", ""type"": ""consumable"", ""storage"": ""cargo"", ""maxStack"": 5 },
            { ""id"": ""HOLD"", ""type"": ""module"", ""storage"": ""cargo"", ""cargoUnits"": 1, ""maxStack"": 1,
              ""module"": { ""slot"": ""cargo"", ""effects"": [ { ""stat"": ""cargoCap"", ""mode"": ""set"", ""value"": 3 } ] } },
            { ""id"": ""RACK"", ""type"": ""module"", ""storage"": ""cargo"", ""cargoUnits"": 1, ""maxStack"": 1,
              ""module"": { ""slot"": ""cargo"", ""effects"": [ { ""stat"": ""cargoCap"", ""mode"": ""set"", ""value"": 10 } ] } },
            { ""id"": ""SHIP_S01"", ""type"": ""ship"", ""storage"": ""hangar"", ""maxStack"": 1 },
            { ""id"": ""SHIP_BIG"", ""type"": ""ship"", ""storage"": ""hangar"", ""maxStack"": 1 }
        ] }";

        private const string Ships = @"{ ""ships"": [
            { ""id"": ""SHIP_S01"", ""hullPoints"": 100, ""slots"": { ""cargo"": 1 }, ""starterModules"": [ ""HOLD"" ] },
            { ""id"": ""SHIP_BIG"", ""hullPoints"": 200, ""slots"": { ""cargo"": 1 }, ""starterModules"": [ ""RACK"" ] }
        ] }";

        private PlayerCommands _player;

        [SetUp]
        public void SetUp()
        {
            _player = Pilot(new PlayerRuntimeData());
            _player.GiveStarterShip();
        }

        [Test]
        public void A_new_ship_comes_with_hull_modules_and_a_hold()
        {
            _player.GiveStarterShip();

            Assert.AreEqual(1, _player.Hangar.All.Count);
            Assert.AreEqual(100, _player.Ship.HullPoints);
            Assert.AreEqual("HOLD", _player.ModulesOf(_player.Ship.InstanceId)[0].ItemId);
            Assert.AreEqual(4, _player.Inventory.Limit);
        }

        [Test]
        public void Buying_and_selling_move_money_and_items_together_or_not_at_all()
        {
            _player.AddCredits(25);

            Assert.IsFalse(_player.TryBuy(_player.Inventory, "ORE", 3), "30 costs more than 25");
            Assert.IsTrue(_player.TryBuy(_player.Inventory, "ORE", 2));
            Assert.AreEqual(5, _player.Credits);

            ItemInstance ore = _player.Inventory.GetItem("ORE");
            Assert.IsFalse(_player.TrySell(_player.Inventory, ore.InstanceId, 3));
            Assert.IsTrue(_player.TrySell(_player.Inventory, ore.InstanceId, 2));
            Assert.AreEqual(25, _player.Credits);
            Assert.AreEqual(0, _player.Inventory.Count("ORE"));
        }

        [Test]
        public void Stacks_fill_before_a_new_one_opens()
        {
            ItemInstance first = _player.Storage("A").AddItem("CELL", 3);
            ItemInstance last = _player.Storage("A").AddItem("CELL", 4);

            Assert.AreEqual(5, first.Quantity);
            Assert.AreEqual(2, last.Quantity);
            Assert.AreSame(first, _player.Storage("A").GetItem("CELL"));
            Assert.AreEqual(2, _player.Storage("A").GetItems("CELL").Count);
            Assert.AreEqual(7, _player.Storage("A").Count("CELL"));
        }

        [Test]
        public void A_hold_refuses_everything_past_its_overload_and_a_storage_takes_it()
        {
            Assert.IsNotNull(_player.AddItem("ORE", 4));
            Assert.IsNull(_player.AddItem("ORE"));
            Assert.IsFalse(_player.Inventory.CanAdd("ORE"));
            Assert.IsNotNull(_player.Storage("A").AddItem("ORE", 5000));
            Assert.AreEqual(0, _player.Storage("B").Count("ORE"));
        }

        [Test]
        public void Moving_takes_from_one_place_and_puts_into_the_other()
        {
            ItemInstance ore = _player.Storage("A").AddItem("ORE", 10);

            Assert.IsFalse(_player.Storage("A").Move(ore.InstanceId, _player.Inventory, 5));
            Assert.IsTrue(_player.Storage("A").Move(ore.InstanceId, _player.Inventory, 4));
            Assert.AreEqual(6, _player.Storage("A").Count("ORE"));
            Assert.AreEqual(4, _player.Inventory.Count("ORE"));
        }

        [Test]
        public void Each_ship_keeps_its_own_cargo()
        {
            int first = _player.Ship.InstanceId;
            _player.AddItem("ORE", 2);
            _player.UseShip(_player.AddItem("SHIP_BIG").InstanceId);

            Assert.AreEqual(0, _player.Inventory.Count("ORE"));
            Assert.AreEqual(15, _player.Inventory.Limit);
            Assert.AreEqual(2, _player.CargoOf(first).Count("ORE"));
            Assert.IsFalse(_player.Hangar.RemoveItem(first), "a ship with cargo stays");
        }

        [Test]
        public void A_module_swaps_through_a_storage()
        {
            int ship = _player.Ship.InstanceId;
            int hold = _player.ModulesOf(ship)[0].InstanceId;
            ItemContainer station = _player.Storage("A");
            ItemInstance rack = station.AddItem("RACK");

            Assert.IsFalse(_player.FitModule(station, rack.InstanceId, ship), "the slot is taken");
            Assert.IsTrue(_player.UnfitModule(ship, hold, station));
            Assert.IsTrue(_player.FitModule(station, rack.InstanceId, ship));

            Assert.AreEqual(15, _player.Inventory.Limit);
            Assert.AreEqual(hold, station.GetItem("HOLD").InstanceId);
            Assert.IsNull(station.GetItem("RACK"));
        }

        [Test]
        public void A_module_that_carries_the_cargo_cannot_come_off()
        {
            int ship = _player.Ship.InstanceId;
            _player.AddItem("ORE");

            Assert.IsFalse(_player.UnfitModule(ship, _player.ModulesOf(ship)[0].InstanceId, _player.Storage("A")));
            Assert.AreEqual(1, _player.ModulesOf(ship).Count);
        }

        [Test]
        public void Money_is_never_spent_below_zero()
        {
            int changes = 0;
            _player.Changed += () => changes++;
            _player.AddItem("CUR_CREDIT", 70);

            Assert.IsFalse(_player.TrySpendCredits(71));
            Assert.IsTrue(_player.TrySpendCredits(70));
            Assert.AreEqual(0, _player.Credits);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Taking_more_than_there_is_changes_nothing()
        {
            ItemInstance cell = _player.AddItem("CELL", 2);

            Assert.IsFalse(_player.Inventory.RemoveItem(cell.InstanceId, 3));
            Assert.AreEqual(2, cell.Quantity);
            Assert.IsTrue(_player.Inventory.RemoveItem(cell.InstanceId, 2));
            Assert.IsEmpty(_player.Inventory.All);
            Assert.IsFalse(_player.Hangar.RemoveItem(_player.Ship.InstanceId), "the flown ship stays");
        }

        [Test]
        public void The_ship_named_in_the_loadout_is_the_one_given()
        {
            var data = new PlayerRuntimeData();
            data.Loadout.ShipId = "SHIP_BIG";
            PlayerCommands player = Pilot(data);
            player.GiveStarterShip();

            Assert.AreEqual("SHIP_BIG", player.Ship.ItemId);
        }

        [Test]
        public void Wrong_requests_throw()
        {
            Assert.Throws<ArgumentException>(() => _player.AddItem("NOPE"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.AddItem("CELL", 0));
            Assert.Throws<ArgumentException>(() => _player.Storage("A").AddItem("SHIP_BIG"));
        }

        private static PlayerCommands Pilot(PlayerRuntimeData data) =>
            new PlayerCommands(data, ItemDatabase.FromJson(Items), ShipDatabase.FromJson(Ships));
    }
}
