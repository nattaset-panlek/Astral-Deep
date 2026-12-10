using System;
using System.Collections.Generic;
using System.Linq;
using AstralDeep.Data;

namespace AstralDeep.Core
{
    /// <summary>Everything that changes what the player has, with its rules.</summary>
    public sealed class PlayerCommands
    {
        #region Constants
        public const string StarterShipId = "SHIP_S01";
        internal const string WalletStorage = "wallet";

        /// <summary>A hold takes this much over its capacity (GDD 01, cargo overloading).</summary>
        private const double OverloadLimit = 1.5;
        private const string CargoStat = "cargoCap";
        private const string JumpStat = "maxJumpRange";
        #endregion

        #region State
        private readonly PlayerRuntimeData _player;
        private readonly ShipDatabase _ships;
        #endregion

        #region Properties
        internal ItemDatabase Database { get; }

        public int Credits => _player.Wallet.Credits;

        /// <summary>The ship being flown, or null.</summary>
        public ItemInstance Ship => Owned(_player.Loadout.ShipInstanceId);

        /// <summary>Ships, looks and blueprints.</summary>
        public ItemContainer Hangar => new ItemContainer(this, _player.Inventory.Items, true);

        /// <summary>The cargo hold of the ship being flown.</summary>
        public ItemContainer Inventory => CargoOf(_player.Loadout.ShipInstanceId)
            ?? throw new InvalidOperationException("The pilot has no ship, so there is no cargo hold.");
        #endregion

        #region Events
        /// <summary>Something the player has was added, moved, fitted or paid.</summary>
        public event Action Changed;
        #endregion

        #region Construction
        public PlayerCommands(PlayerRuntimeData player, ItemDatabase database, ShipDatabase ships)
        {
            _player = player;
            Database = database;
            _ships = ships;
        }
        #endregion

        #region Public API
        /// <summary>
        /// Gives the player an item where its kind is kept: money to the wallet, ships to the hangar, the rest
        /// into the flown ship's hold. Null: the hold has no room, and nothing was added.
        /// </summary>
        public ItemInstance AddItem(string itemId, int quantity = 1)
        {
            Item item = Database.GetItem(itemId)
                ?? throw new ArgumentException($"There is no item '{itemId}'.", nameof(itemId));
            if (item.Storage == WalletStorage)
            {
                AddCredits(quantity);
                return new ItemInstance { ItemId = itemId, Quantity = quantity };
            }

            return (IsHangarItem(item) ? Hangar : Inventory).AddItem(itemId, quantity);
        }

        /// <summary>What is kept at one station. It has no limit and stays there.</summary>
        public ItemContainer Storage(string stationId)
        {
            if (string.IsNullOrWhiteSpace(stationId))
                throw new ArgumentException("A station needs an id.", nameof(stationId));
            if (!_player.Inventory.Stations.TryGetValue(stationId, out List<ItemInstance> items) || items == null)
                _player.Inventory.Stations[stationId] = items = new List<ItemInstance>();
            return new ItemContainer(this, items);
        }

        /// <summary>One owned ship's cargo hold, or null.</summary>
        public ItemContainer CargoOf(int shipInstanceId)
        {
            ItemInstance ship = Owned(shipInstanceId);
            return ship?.Cargo == null
                ? null
                : new ItemContainer(this, ship.Cargo, false, () => (int)(CargoCapacity(shipInstanceId) * OverloadLimit));
        }

        /// <summary>Pays the player.</summary>
        public void AddCredits(int amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Pay at least one.");

            _player.Wallet.Credits = checked(_player.Wallet.Credits + amount);
            NotifyChanged();
        }

        /// <summary>False and nothing changes: not enough money.</summary>
        public bool TrySpendCredits(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "A price is never negative.");
            if (amount > _player.Wallet.Credits)
                return false;

            _player.Wallet.Credits -= amount;
            NotifyChanged();
            return true;
        }

        /// <summary>What a station asks and pays for one.</summary>
        // shortcut: the same flat base price both ways, replace with station market data (SYS-B).
        public int PriceOf(string itemId) => (int)Math.Round(Database.GetItem(itemId)?.BasePrice ?? 0d);

        /// <summary>False and nothing changes: no price, no room, or not enough money.</summary>
        public bool TryBuy(ItemContainer into, string itemId, int quantity)
        {
            long cost = (long)PriceOf(itemId) * quantity;
            if (cost <= 0 || cost > Credits || into == null || !into.CanAdd(itemId, quantity))
                return false;

            TrySpendCredits((int)cost);
            into.AddItem(itemId, quantity);
            return true;
        }

        /// <summary>False and nothing changes: not that many there, or nobody pays for it.</summary>
        public bool TrySell(ItemContainer from, int instanceId, int quantity)
        {
            ItemInstance held = from?.GetInstance(instanceId);
            long pay = held == null ? 0 : (long)PriceOf(held.ItemId) * quantity;
            if (pay <= 0 || pay > int.MaxValue - Credits || !from.RemoveItem(instanceId, quantity))
                return false;

            AddCredits((int)pay);
            return true;
        }

        /// <summary>
        /// Flies an owned ship. False: that instance is not a ship.
        /// The new hull appears the next time the Game scene loads.
        /// </summary>
        public bool UseShip(int instanceId)
        {
            ItemInstance ship = Owned(instanceId);
            if (ship == null || !(Database.GetItem(ship.ItemId) is ShipItem))
                return false;

            _player.Loadout.ShipId = ship.ItemId;
            _player.Loadout.ShipInstanceId = instanceId;
            NotifyChanged();
            return true;
        }

        /// <summary>A pilot with no ship gets one and flies it: the asked one, their loadout's, or the starter.</summary>
        public void GiveStarterShip(string shipId = null)
        {
            if (Ship != null)
            {
                // A ship saved before ships had hull, modules and a hold.
                if (Ship.Modules == null)
                    Outfit(Ship);
                return;
            }

            string wanted = new[] { shipId, _player.Loadout.ShipId }
                .FirstOrDefault(id => Database.GetItem(id) is ShipItem) ?? StarterShipId;
            UseShip((Hangar.GetItem(wanted) ?? Hangar.AddItem(wanted)).InstanceId);
        }

        /// <summary>The modules fitted to one ship.</summary>
        public IReadOnlyList<ItemInstance> ModulesOf(int shipInstanceId) =>
            (IReadOnlyList<ItemInstance>)Owned(shipInstanceId)?.Modules ?? Array.Empty<ItemInstance>();

        /// <summary>Cargo units the ship carries without overloading, from its modules.</summary>
        public int CargoCapacity(int shipInstanceId) => (int)Fitted(shipInstanceId, CargoStat, 0d);

        /// <summary>Longest lane the ship jumps with its modules and what it carries, in map units; 0 for no such ship.</summary>
        public float JumpRange(int shipInstanceId)
        {
            ItemInstance ship = Owned(shipInstanceId);
            ShipDefinition definition = ship == null ? null : _ships.Get(ship.ItemId);
            if (definition == null)
                return 0f;

            double cargo = ship.Cargo?.Sum(held => (Database.GetItem(held.ItemId)?.MassT ?? 0d) * held.Quantity) ?? 0d;
            return JumpMath.Range(Fitted(shipInstanceId, JumpStat, definition.JumpRange), definition.DryMassT, cargo);
        }

        /// <summary>
        /// Moves a module from a hold or a storage into a ship's slot. False and nothing changes: not a module,
        /// or no free slot of its kind.
        /// </summary>
        public bool FitModule(ItemContainer from, int moduleInstanceId, int shipInstanceId)
        {
            ItemInstance ship = Owned(shipInstanceId);
            ItemInstance module = from?.GetInstance(moduleInstanceId);
            if (ship?.Modules == null || module?.Quantity != 1 || !(Database.GetItem(module.ItemId) is ModuleItem kind))
                return false;

            int slots = 0;
            _ships.Get(ship.ItemId)?.Slots.TryGetValue(kind.Slot, out slots);
            if (ship.Modules.Count(fitted => (Database.GetItem(fitted.ItemId) as ModuleItem)?.Slot == kind.Slot) >= slots
                || !from.RemoveItem(moduleInstanceId))
                return false;

            ship.Modules.Add(module);
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// Takes a module off a ship into a hold or a storage. False and nothing changes: no room there, or the
        /// cargo on board would no longer fit without it.
        /// </summary>
        public bool UnfitModule(int shipInstanceId, int moduleInstanceId, ItemContainer to)
        {
            ItemInstance ship = Owned(shipInstanceId);
            ItemInstance module = ship?.Modules?.Find(fitted => fitted.InstanceId == moduleInstanceId);
            if (module == null || to == null)
                return false;

            // Off first, so the room is counted without what the module gave.
            ship.Modules.Remove(module);
            ItemContainer hold = CargoOf(shipInstanceId);
            if (hold.Used > hold.Limit || !to.CanAdd(module.ItemId))
            {
                ship.Modules.Add(module);
                return false;
            }

            to.Accept(module);
            NotifyChanged();
            return true;
        }
        #endregion

        #region Internal
        internal static bool IsHangarItem(Item item) => item.Storage == "hangar" || item.Storage == "knowledge";

        /// <summary>A new instance with its own id; a ship comes with its hull, starter modules and an empty hold.</summary>
        internal ItemInstance Create(Item item, int quantity)
        {
            var created = new ItemInstance { InstanceId = NewId(), ItemId = item.Id, Quantity = quantity };
            if (item is ShipItem)
                Outfit(created);
            return created;
        }

        internal void NotifyChanged() => Changed?.Invoke();
        #endregion

        #region Private Methods
        // A ship's own value with its modules on top: all adds first, then the multipliers.
        private double Fitted(int shipInstanceId, string stat, double value)
        {
            ModuleEffect[] effects = ModulesOf(shipInstanceId)
                .SelectMany(fitted => (Database.GetItem(fitted.ItemId) as ModuleItem)?.Effects
                    ?? Enumerable.Empty<ModuleEffect>())
                .Where(effect => effect.Stat == stat)
                .ToArray();
            value += effects.Where(effect => effect.Mode != "multiply").Sum(effect => effect.Value);
            foreach (ModuleEffect effect in effects.Where(effect => effect.Mode == "multiply"))
                value *= effect.Value;
            return value;
        }

        private ItemInstance Owned(int instanceId) =>
            _player.Inventory.Items.Find(held => held.InstanceId == instanceId);

        private int NewId() => _player.Inventory.NextInstanceId++;

        private void Outfit(ItemInstance ship)
        {
            ShipDefinition definition = _ships.Get(ship.ItemId)
                ?? throw new InvalidOperationException($"Ship.json has no ship '{ship.ItemId}'.");
            ship.HullPoints = definition.HullPoints;
            ship.Modules = definition.StarterModules
                .Select(id => new ItemInstance { InstanceId = NewId(), ItemId = id, Quantity = 1 })
                .ToList();
            ship.Cargo = ship.Cargo ?? new List<ItemInstance>();
        }
        #endregion
    }
}
