// Player.Items.cs: part of the partial class Player (main file: Player.cs).
//
// The player's items: the inventory, hidden and withheld recipes, giving and taking items, item packets, currencies and
// coins. Moved whole from WorldSession.Items.cs in rewrite step P3d (docs/refactor-plan.md "The Player entity"); the
// learned recipes, an initialised property, are in Player.cs.

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// The character's items (null before a login; built by <see cref="Load"/>). The setter is internal on both sides
        /// for the session's test seams (WorldSession.TestSeams.cs).
        /// </summary>
        public Game.Inventory.Inventory Inventory { get; internal set; }

        /// <summary>The recipe ids the client was last told to hide (<see cref="Game.Production.RecipeBook.RefreshHidden"/>; null before SendSelf).</summary>
        public HashSet<uint> HiddenRecipes { get; set; }
        /// <summary>Hidden unlocks whose SendSelf recipe record was left out at login (bandwidth R1); an unhide of one
        /// shows nothing until the next login.</summary>
        public HashSet<uint> RecipeRecordsWithheld { get; set; }

        /// <summary>
        /// Gives the player items and tells the client about every stack that changed.
        /// </summary>
        public void GiveItem(uint definitionId, uint count)
        {
            foreach ((CharacterItemModel item, bool isNew) in Inventory.Add(definitionId, count))
                SendItem(item, replace: !isNew);
        }

        /// <summary>
        /// Gives the player items that keep their instance state (a traded, mailed or stored item keeps its wear,
        /// <see cref="Game.Inventory.ItemState"/>) and tells the client about every stack that changed.
        /// </summary>
        public void GiveItem(uint definitionId, uint count, Game.Inventory.ItemState state)
        {
            foreach ((CharacterItemModel item, bool isNew) in Inventory.Add(definitionId, count, state))
                SendItem(item, replace: !isNew);
        }

        /// <summary>
        /// Takes up to <paramref name="count"/> from one stack and tells the client (count update, or delete when the
        /// stack runs out). Returns the stack (its definition is still readable) or null when there is no such stack.
        /// </summary>
        public CharacterItemModel TakeFromStack(ulong guid, uint count)
        {
            if (Inventory.RemoveFrom(guid, count) is not { } removed)
                return null;
            if (removed.Deleted)
                EnqueueMessage(new ClientUpdateItemDelete { Guid = guid });
            else
                SendItem(removed.Item, replace: true);
            return removed.Item;
        }

        /// <summary>
        /// Takes items away and tells the client (count update, or delete when a stack runs out). False, and
        /// nothing taken, when the player doesn't have enough.
        /// </summary>
        public bool TakeItem(uint definitionId, uint count)
        {
            var changed = new List<(CharacterItemModel Item, bool Deleted)>();
            // TryRemove takes worn stacks last, but takes them when nothing else is left (a recipe or a use that needs the
            // tool in hand, the last stack of a held item): what the character visibly holds is compared after.
            bool worn = Inventory.Items.Any(i => i.ItemDefinitionId == definitionId && i.Container == Game.Inventory.Inventory.EquippedContainer);
            Dictionary<uint, CharacterItemModel> before = worn ? VisibleEquipment() : null;
            if (!Inventory.TryRemove(definitionId, count, changed))
                return false;
            foreach ((CharacterItemModel item, bool deleted) in changed)
            {
                if (deleted)
                    EnqueueMessage(new ClientUpdateItemDelete { Guid = item.Id });
                else
                    SendItem(item, replace: true);
            }
            // A worn item used up: the slot is unset for the player and everyone on the landscape (SendEquipmentChanges),
            // or every client kept drawing the attachment its SetCharacterEquipmentSlot put on the character (the
            // ItemDelete only removes the inventory row) — the others until they met the player again (audit 2026-10-21).
            if (before != null && changed.Any(c => c.Deleted && c.Item.Container == Game.Inventory.Inventory.EquippedContainer))
                SendEquipmentChanges(before);
            return true;
        }

        /// <summary>
        /// Shows an item's current state on the client: ItemAdd for a new item, ItemUpdate (count and location) for
        /// one the client already has.
        /// </summary>
        public void SendItem(CharacterItemModel item, bool replace)
        {
            if (replace)
            {
                // The item's own random blocks (quality, tool stats), as its ItemAdd had them: zeros reset them.
                InventoryItem record = Game.Inventory.Inventory.ToPacket(item);
                EnqueueMessage(new ClientUpdateItemUpdate
                {
                    Guid = item.Id,
                    Count = item.Count,
                    Slot = item.Slot,
                    Container = item.Container,
                    Wear = item.Wear,
                    Random = record.Definition.Random,
                    Random2 = record.Definition.Random2
                });
            }
            else
                EnqueueMessage(new ClientUpdateItemAdd { Item = Game.Inventory.Inventory.ToPacket(item) });
            if (item.ItemDefinitionId == Game.Inventory.Inventory.CurrencyItem)
                SendCurrencies();
        }

        /// <summary>Currency.txt 1 "Gold Coin": the coin currency the UI shows as Lumens.</summary>
        private const byte CoinCurrency = 1;

        /// <summary>
        /// PlayerUpdate 0x49 PacketPlayerCurrencyChange (reader FUN_142bb0d50; dispatcher case 0x48): u64 player guid,
        /// u32 n × (u8 currency id, u32 amount). Fills the player's currency table, which backs the UI's
        /// "Character.Currencies" data source (the HUD's Lumen counter, the barbershop, store windows); the client
        /// raises OnCurrencyReceived / OnCurrencySpent when an amount changes. Sent at login and whenever the coin
        /// stack changes. The coin count packet (ClientUpdate CoinCount) alone does not reach those widgets. One entry,
        /// the coins (the model <see cref="PlayerUpdateCurrencyChange"/>, rewrite step W3.6; written by hand before).
        /// </summary>
        public void SendCurrencies()
        {
            Send(new PlayerUpdateCurrencyChange
            {
                Guid = PlayerGuid,
                Currencies = { new PlayerUpdateCurrencyChangeEntry { Currency = CoinCurrency, Amount = Coins } },
            });
            // The commerce wallet carries the Lumens while the Player Studio listing fee is charged (the client checks
            // the fee against it): kept current with the coins.
            Game.Economy.Commerce.WalletChanged(this);
        }

        /// <summary>The character's coins: Lumens in the currency container (see Inventory.CurrencyItem).</summary>
        public uint Coins => Inventory?.CountOf(Game.Inventory.Inventory.CurrencyItem) ?? 0;

        /// <summary>
        /// Adds (positive) or takes (negative) coins; false, with nothing changed, if there aren't enough. The client
        /// hears of it as any item change (and through ClientUpdate 0x29 sub 0x13 CoinCount {u32}, player +0x72a38,
        /// Lua Player.GetPlayerCoinCount).
        /// </summary>
        public bool ChangeCoins(long delta)
        {
            if (Inventory == null || delta < int.MinValue || delta > int.MaxValue)
                return false;
            if (delta > 0)
                GiveItem(Game.Inventory.Inventory.CurrencyItem, (uint)delta);
            else if (delta < 0 && !TakeItem(Game.Inventory.Inventory.CurrencyItem, (uint)-delta))
                return false;
            Send(new ClientUpdateCoinCount { Coins = Coins });
            return true;
        }
    }
}
