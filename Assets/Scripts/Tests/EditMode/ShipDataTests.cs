using System.IO;
using System.Linq;
using AstralDeep.Data;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    /// <summary>Ship.json and Item.json agree, and everything a ship names is there.</summary>
    public sealed class ShipDataTests
    {
        private static string Read(string name) => File.ReadAllText(Path.Combine(Application.dataPath, "Addressable", "Data", name));

        [Test]
        public void Every_ship_item_has_data_that_exists()
        {
            ItemDatabase items = ItemDatabase.FromJson(Read("Item.json"));
            ShipDatabase ships = ShipDatabase.FromJson(Read("Ship.json"));

            CollectionAssert.AreEquivalent(items.Items.OfType<ShipItem>().Select(item => item.Id), ships.All.Select(ship => ship.Id));
            foreach (ShipDefinition ship in ships.All)
            {
                foreach (string address in new[] { ship.Mesh, ship.Textures.Base, ship.Textures.Skin1, ship.Textures.Skin2,
                             ship.Textures.Glow, ShipDatabase.MaterialAddress })
                    FileAssert.Exists(Path.Combine(Application.dataPath, "Addressable", address));
                FileAssert.Exists(Path.Combine(Application.dataPath, "Addressable", ShipDatabase.ThrusterMaterialAddress));

                Assert.IsNotEmpty(ship.Thrusters, ship.Id);
                foreach (ShipThruster thruster in ship.Thrusters)
                {
                    Assert.AreEqual(3, thruster.Position.Length, ship.Id);
                    Assert.Less(thruster.Position[2], 0f, $"{ship.Id}: a thruster sits aft");
                    Assert.Greater(Mathf.Min(thruster.Width, thruster.Height, thruster.Length), 0f, ship.Id);
                }

                Assert.Greater(ship.HullPoints, 0, ship.Id);
                Assert.Greater(ship.Flight.MaxSpeed, 0f, ship.Id);
                var modules = ship.StarterModules.Select(id => (ModuleItem)items.GetItem(id)).ToList();
                foreach (var slot in modules.GroupBy(module => module.Slot))
                    Assert.LessOrEqual(slot.Count(), ship.Slots[slot.Key], $"{ship.Id} {slot.Key}");
            }
        }
    }
}
