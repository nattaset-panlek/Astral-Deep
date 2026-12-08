using System;
using System.Collections.Generic;
using System.Linq;
using AstralDeep.Data;

namespace AstralDeep.Core
{
    /// <summary>One place items are kept: a ship's cargo hold, a station's storage, or the hangar.</summary>
    public sealed class ItemContainer
    {
        #region State
        private readonly PlayerCommands _player;
        private readonly List<ItemInstance> _items;
        private readonly bool _isHangar;
        private readonly Func<int> _limit;
        #endregion

        #region Properties
        public IReadOnlyList<ItemInstance> All => _items;
        /// <summary>Cargo units taken.</summary>
        public int Used => _items.Sum(held => (_player.Database.GetItem(held.ItemId)?.CargoUnits ?? 0) * held.Quantity);
        /// <summary>The most cargo units it takes; int.MaxValue is no limit.</summary>
        public int Limit => _limit?.Invoke() ?? int.MaxValue;
        #endregion

        #region Construction
        internal ItemContainer(PlayerCommands player, List<ItemInstance> items, bool isHangar = false, Func<int> limit = null)
        {
            _player = player;
            _items = items;
            _isHangar = isHangar;
            _limit = limit;
        }
        #endregion

        #region Public API
        /// <summary>The first stack of this item, or null.</summary>
        public ItemInstance GetItem(string itemId) => _items.FirstOrDefault(held => held.ItemId == itemId);

        /// <summary>Every stack of this item.</summary>
        public IReadOnlyList<ItemInstance> GetItems(string itemId) => _items.Where(held => held.ItemId == itemId).ToList();

        /// <summary>How many of this item, over all its stacks.</summary>
        public int Count(string itemId) => _items.Where(held => held.ItemId == itemId).Sum(held => held.Quantity);

        /// <summary>One stack by its id, or null.</summary>
        public ItemInstance GetInstance(int instanceId) => _items.FirstOrDefault(held => held.InstanceId == instanceId);

        /// <summary>True when <see cref="AddItem"/> would take all of it; ask before taking the money.</summary>
        public bool CanAdd(string itemId, int quantity = 1)
        {
            Item item = _player.Database.GetItem(itemId);
            return item != null && quantity > 0 && Accepts(item)
                && (_limit == null || Used + (long)item.CargoUnits * quantity <= Limit);
        }

        /// <summary>
        /// Puts new items here and returns the last stack that received some. Null: no room, and nothing was added.
        /// </summary>
        public ItemInstance AddItem(string itemId, int quantity = 1)
        {
            Item item = _player.Database.GetItem(itemId)
                ?? throw new ArgumentException($"There is no item '{itemId}'.", nameof(itemId));
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Add at least one.");
            if (!Accepts(item))
                throw new ArgumentException($"'{itemId}' is kept in {item.Storage}, not here.", nameof(itemId));
            if (!CanAdd(itemId, quantity))
                return null;

            int stackSize = item.MaxStack > 0 ? item.MaxStack : int.MaxValue;
            ItemInstance last = null;
            foreach (ItemInstance stack in _items.Where(held => held.ItemId == itemId && held.Quantity < stackSize))
            {
                int taken = Math.Min(quantity, stackSize - stack.Quantity);
                stack.Quantity += taken;
                quantity -= taken;
                last = stack;
                if (quantity == 0)
                    break;
            }

            while (quantity > 0)
            {
                last = _player.Create(item, Math.Min(quantity, stackSize));
                _items.Add(last);
                quantity -= last.Quantity;
            }

            _player.NotifyChanged();
            return last;
        }

        /// <summary>
        /// Takes from one stack; an empty one is gone. False and nothing changes: no such stack, not that many,
        /// the ship being flown, or a ship that still holds cargo.
        /// </summary>
        public bool RemoveItem(int instanceId, int quantity = 1)
        {
            ItemInstance held = GetInstance(instanceId);
            if (held == null || quantity <= 0 || quantity > held.Quantity
                || held == _player.Ship || (held.Cargo != null && held.Cargo.Count > 0))
                return false;

            held.Quantity -= quantity;
            if (held.Quantity == 0)
                _items.Remove(held);
            _player.NotifyChanged();
            return true;
        }

        /// <summary>Moves part of a stack to another place. False and nothing changes: not there, or no room.</summary>
        public bool Move(int instanceId, ItemContainer to, int quantity = 1)
        {
            ItemInstance held = GetInstance(instanceId);
            if (held == null || to == null || to._items == _items || quantity <= 0 || quantity > held.Quantity
                || !to.CanAdd(held.ItemId, quantity))
                return false;

            // A single thing moves as itself, so what is its own stays with it.
            if (_player.Database.GetItem(held.ItemId).MaxStack == 1)
            {
                _items.Remove(held);
                to._items.Add(held);
                _player.NotifyChanged();
                return true;
            }

            to.AddItem(held.ItemId, quantity);
            return RemoveItem(instanceId, quantity);
        }
        #endregion

        #region Internal
        /// <summary>Puts an existing instance here; the caller has asked <see cref="CanAdd"/>.</summary>
        internal void Accept(ItemInstance instance) => _items.Add(instance);
        #endregion

        #region Private Methods
        private bool Accepts(Item item) => item.Storage != PlayerCommands.WalletStorage
            && PlayerCommands.IsHangarItem(item) == _isHangar;
        #endregion
    }
}
