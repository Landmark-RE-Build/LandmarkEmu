namespace LandmarkEmulator.WorldServer.Game.Operations
{
    /// <summary>
    /// The retail client's /item admin command (0.695 command function FUN_1433acb90; sub-commands add, delete,
    /// undelete, list, check, vault, unvault, random, collect, uncollect, vaultcollect, vaultuncollect, overflow,
    /// unoverflow, buyback, unbuyback). Each sends a Command 0x1E sub with the handler group "Item"; the client prints its
    /// own "Giving … / Deleting … / Requesting …" line first, and the server answers in chat. Layouts [P] from the 0.695
    /// writers (trace/0695/admin-commands-695.md, "Item commands"); the target is the typed name / guid, else the admin
    /// target, else the admin.
    /// </summary>
    public static partial class AdminCommands
    {
        /// <summary>Client ContainerId (soe.constants.ContainerId): 4 BUYBACK and 6 VAULT_COLLECTION have no 0.695 data source.</summary>
        private const uint BuybackContainer = 4, VaultCollectionContainer = 6;
        /// <summary>Overflow slots searched for a free one (Inventory's own limit).</summary>
        private const uint OverflowSlots = 500;

        /// <summary>Stacks removed by /item delete, kept for /item undelete while the world runs: guid → (owner, item, count).</summary>
        private static readonly ConcurrentDictionary<ulong, (ulong Owner, uint Item, uint Count)> deletedItems = new();

        /// <summary>
        /// The client's grief commands act on the admin (<see cref="CommandGriefBase"/>, sub 0x4DA, handler group "Grief"; the
        /// packet has no target): set the damage level (the client's
        /// "damagePoints", kept beside the grief points and sent as GriefBase 1), set the grief level (GriefBase 2: the
        /// client prints entered / left level, equipment lock at 4, suspension at 5), or reset (GriefBase 3). The state is
        /// saved with the character either way. See <see cref="Grief"/>.
        /// </summary>
        public static void GriefAdmin(Player admin, uint type, uint value)
        {
            switch (type)
            {
                case 1:
                    Grief.SetPoints(admin, -1, (int)value);
                    break;
                case 2:
                    Grief.SetLevel(admin, (int)value);
                    break;
                case 3:
                    Grief.Reset(admin);
                    break;
                default:
                    log.Info($"Admin {admin.CharacterName}: grief admin type {type} not known.");
                    break;
            }
        }

        /// <summary>The command's target: an online player by guid, else the admin (the client already put the admin
        /// target or the admin's own guid in the field).</summary>
        private static Player ItemTarget(Player admin, ulong guid, string what)
        {
            if (NoGuid(guid) || guid == admin.PlayerGuid)
                return admin;
            if (PlayerManager.FindByGuid(guid) is Player target && !target.Disconnected)
                return target;
            Chat.System(admin, $"{what}: no player online with guid {guid}.");
            return null;
        }

        private static string ItemName(uint item)
            => ItemDefinitionManager.Get(item) is { } d ? TextManager.Instance.GetTextForId(d.NameId) ?? $"item {item}" : $"item {item}";

        /// <summary>
        /// /item add &lt;item&gt; [count] [tint] [name/guid] — <see cref="CommandAddItem"/> 0x3EA (a count of 0 is 1). Tints are not kept on items here, so the
        /// tint is reported only.
        /// </summary>
        public static void AddItem(Player admin, uint item, uint tint, uint count, ulong guid)
        {
            count = Math.Max(1u, count);
            if (ItemTarget(admin, guid, "/item add") is not Player target)
                return;
            if (ItemDefinitionManager.Get(item) == null)
            {
                Chat.System(admin, $"/item add: there is no item {item}.");
                return;
            }
            target.GiveItem(item, count);
            Chat.System(admin, $"Gave {count} × {ItemName(item)} ({item}) to {target.CharacterName}." + (tint != 0 ? $" (Tint {tint} is not kept on items.)" : ""));
            log.Info($"Admin {admin.CharacterName}: /item add {item} ×{count} → {target.CharacterName}.");
        }

        /// <summary>
        /// /item delete|undelete &lt;item guid&gt; [name/guid] — <see cref="CommandDeleteItem"/> 0x3EB. A deleted stack is remembered until the world restarts so undelete can give it back.
        /// </summary>
        public static void DeleteItem(Player admin, ulong itemGuid, ulong guid, bool undelete)
        {
            if (ItemTarget(admin, guid, undelete ? "/item undelete" : "/item delete") is not Player target)
                return;
            if (undelete)
            {
                if (!deletedItems.TryRemove(itemGuid, out var gone) || gone.Owner != target.PlayerGuid)
                {
                    Chat.System(admin, $"/item undelete: no deleted item {itemGuid} of {target.CharacterName} to restore.");
                    return;
                }
                target.GiveItem(gone.Item, gone.Count);
                Chat.System(admin, $"Restored {gone.Count} × {ItemName(gone.Item)} to {target.CharacterName}.");
                log.Info($"Admin {admin.CharacterName}: /item undelete {itemGuid} → {target.CharacterName}.");
                return;
            }
            CharacterItemModel stack = target.Inventory.Get(itemGuid);
            if (stack == null)
            {
                Chat.System(admin, $"/item delete: {target.CharacterName} has no item with guid {itemGuid}.");
                return;
            }
            uint item = stack.ItemDefinitionId, count = stack.Count;
            target.TakeFromStack(itemGuid, count);
            deletedItems[itemGuid] = (target.PlayerGuid, item, count);
            Chat.System(admin, $"Deleted {count} × {ItemName(item)} (guid {itemGuid}) from {target.CharacterName}; /item undelete {itemGuid} gives it back.");
            log.Info($"Admin {admin.CharacterName}: /item delete {itemGuid} ({item} ×{count}) from {target.CharacterName}.");
        }

        /// <summary>
        /// <see cref="CommandDeleteItemById"/> 0x433 (no 0.695 command builds it), read as {item, count} [I] and taken like a
        /// quest-item removal (a count of 0 is 1).
        /// </summary>
        public static void DeleteItemById(Player admin, uint item, uint count, ulong guid)
        {
            count = Math.Max(1u, count);
            if (ItemTarget(admin, guid, "delete item by id") is not Player target)
                return;
            uint have = target.Inventory.CountOf(item);
            uint take = Math.Min(have, count);
            if (take == 0 || !target.TakeItem(item, take))
            {
                Chat.System(admin, $"{target.CharacterName} has no {ItemName(item)} ({item}).");
                return;
            }
            Chat.System(admin, $"Took {take} × {ItemName(item)} from {target.CharacterName}.");
            log.Info($"Admin {admin.CharacterName}: delete item {item} ×{take} from {target.CharacterName}.");
        }

        /// <summary>/item list [name/guid] — <see cref="CommandGetItemList"/> 0x434: every stack, by container.</summary>
        public static void ItemList(Player admin, ulong guid)
        {
            if (ItemTarget(admin, guid, "/item list") is not Player target)
                return;
            List<CharacterItemModel> items = target.Inventory.Items.OrderBy(i => i.Container).ThenBy(i => i.Slot).ToList();
            Chat.System(admin, $"{target.CharacterName}: {items.Count} stacks.");
            // Short lines: a long system line makes the client's notification window fail ("NotificationWindow,
            // ASInvoke, Failed to invoke,, ShowSystemMessage", seen in the 2026-10-17 test); the chat line still shows.
            foreach (var group in items.GroupBy(i => i.Container))
                foreach (var chunk in group.Chunk(6))
                    Chat.System(admin, $"Container {group.Key}: " + string.Join(", ",
                        chunk.Select(i => $"[{i.Slot}] {i.Count} × {ItemName(i.ItemDefinitionId)} ({i.ItemDefinitionId}, guid {i.Id})")));
        }

        /// <summary>/item check &lt;item&gt; [name/guid] — <see cref="CommandGetItemInfo"/> 0x48A.</summary>
        public static void ItemInfo(Player admin, ulong guid, uint item)
        {
            if (ItemTarget(admin, guid, "/item check") is not Player target)
                return;
            var stacks = target.Inventory.Items.Where(i => i.ItemDefinitionId == item).ToList();
            Chat.System(admin, $"{target.CharacterName} has {stacks.Sum(s => (long)s.Count)} × {ItemName(item)} ({item})"
                + (stacks.Count > 0 ? ": " + string.Join(", ", stacks.Select(s => $"{s.Count} in container {s.Container} slot {s.Slot} (guid {s.Id})")) : "."));
        }

        /// <summary>
        /// /item random &lt;item&gt; [catalyst -1] [count 1] — <see cref="CommandRandomItem"/> 0x4F3 (a count of 0 is 1).
        /// Live rolled a random version of the item (the catalyst picking the roll table); this build's items have no
        /// rolled variants, so the item itself is given to the admin [I].
        /// </summary>
        public static void RandomItem(Player admin, uint item, int catalyst, uint count)
        {
            count = Math.Max(1u, count);
            if (ItemDefinitionManager.Get(item) == null)
            {
                Chat.System(admin, $"/item random: there is no item {item}.");
                return;
            }
            admin.GiveItem(item, count);
            Chat.System(admin, $"Gave {count} × {ItemName(item)} ({item})" + (catalyst >= 0 ? $" (catalyst {catalyst} has no roll table here)." : "."));
        }

        /// <summary>
        /// vault / collect / vaultcollect / overflow / buyback and their un- forms — <see cref="CommandItemMoveById"/> (subs
        /// 0x4F2 / 0x4F4 / 0x4FA / 0x4FF / 0x500; the entry points below). "into" moves the item's bag stacks to that container,
        /// otherwise its stacks there come back to the bag. The item is a stack guid or an item id (the client prints
        /// "item id %d"). Buyback (4) and vault collection (6) have no data source in the 0.695 client, so nothing is
        /// moved there (refused with the reason).
        /// </summary>
        public static void VaultById(Player admin, ulong id, ulong guid, bool into) => MoveById(admin, id, guid, into, ItemUses.VaultContainer, "vault");

        public static void CollectionById(Player admin, ulong id, ulong guid, bool into)
            => MoveById(admin, id, guid, into, Inventory.Inventory.ResourceContainer, "collection");

        public static void OverflowById(Player admin, ulong id, ulong guid, bool into)
            => MoveById(admin, id, guid, into, Inventory.Inventory.OverflowContainer, "overflow");

        public static void VaultCollectionById(Player admin, ulong id, ulong guid, bool into)
            => MoveById(admin, id, guid, into, VaultCollectionContainer, "vault collection");

        public static void BuybackById(Player admin, ulong id, ulong guid, bool into) => MoveById(admin, id, guid, into, BuybackContainer, "buyback");

        private static void MoveById(Player admin, ulong id, ulong guid, bool into, uint container, string name)
        {
            if (ItemTarget(admin, guid, $"/item {name}") is not Player target)
                return;
            if (container is BuybackContainer or VaultCollectionContainer)
            {
                Chat.System(admin, $"/item {name}: the 0.695 client shows no {name} container (ContainerId {container}), nothing moved.");
                return;
            }
            Inventory.Inventory inventory = target.Inventory;
            uint from = into ? Inventory.Inventory.BagContainer : container, to = into ? container : Inventory.Inventory.BagContainer;
            List<CharacterItemModel> stacks = inventory.Items.Where(i => i.Container == from
                && (id == 0 || i.Id == id || i.ItemDefinitionId == id)).ToList();
            int moved = 0;
            if (container == Inventory.Inventory.ResourceContainer && into)
            {
                // Collections (the resource tab) keep one stack per resource in its fixed slot (InventoryDefinitions):
                // the stack is taken from the bag and added through the normal resource routing.
                foreach (CharacterItemModel stack in stacks.Where(i => Inventory.Inventory.IsResource(i.ItemDefinitionId)).ToList())
                {
                    uint item = stack.ItemDefinitionId, count = stack.Count;
                    target.TakeFromStack(stack.Id, count);
                    target.GiveItem(item, count);
                    moved++;
                }
                Chat.System(admin, $"Moved {moved} of {stacks.Count} stack(s) of {target.CharacterName} into the collection"
                    + (moved < stacks.Count ? " (only resources go there)." : "."));
                return;
            }
            uint capacity = to == Inventory.Inventory.OverflowContainer ? OverflowSlots : inventory.CapacityOf(to);
            foreach (CharacterItemModel stack in stacks)
            {
                uint? slot = null;
                for (uint s = 0; s < capacity && slot == null; s++)
                    if (inventory.At(to, s) == null)
                        slot = s;
                if (slot == null)
                    break;
                foreach (CharacterItemModel changed in inventory.Move(stack, to, slot.Value))
                    target.SendItem(changed, replace: true);
                moved++;
            }
            Chat.System(admin, $"Moved {moved} of {stacks.Count} stack(s) of {target.CharacterName} {(into ? "into" : "out of")} the {name}"
                + (moved < stacks.Count ? " (no free slot for the rest)." : "."));
            log.Info($"Admin {admin.CharacterName}: /item {(into ? "" : "un")}{name} {id} for {target.CharacterName}: {moved} moved.");
        }
    }
}
