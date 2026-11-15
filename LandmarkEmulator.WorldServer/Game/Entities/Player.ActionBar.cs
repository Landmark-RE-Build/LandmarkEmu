// Player.ActionBar.cs: part of the partial class Player (main file: Player.cs).
//
// The action bars as this client has them: defaults, slot reads and changes, placing an item on a free slot, forgetting
// slots, and the hotbars sent in SendSelfToClient. Moved whole from WorldSession.ActionBar.cs in rewrite step P3e
// (docs/refactor-plan.md "The Player entity"); the lock of the bars, an initialised field, is in Player.cs.

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// The client sizes its action bars only from SendSelfToClient (a bar it is not sent there has no slots, and
        /// later slot updates for it are rejected). Bars come from ActionBarDefinitions.txt, slots per bar from
        /// StringHashToValue's ActionSlotCount, and defaults from ActionSlotDefinitions.txt; a default of type 1 (item
        /// definition) is bound by the client to the matching inventory item.
        /// </summary>
        private const uint ActionBarCount = 2, ActionSlotsPerBar = 10;
        public const uint ActionSlotEmpty = 0, ActionSlotItemDefinition = 1, ActionSlotItem = 2;

        /// <summary>
        /// The action bars as this client has them: (bar, slot) → (type, value), filled when SendSelfToClient is built
        /// (<see cref="BuildHotbars"/>) and kept current by every slot change the server confirms. The server needs it
        /// to find a free slot on its own (<see cref="PlaceOnActionBar"/>) without reading the database back while
        /// earlier slot saves may still be on their way. Null before the bars are first sent.
        /// </summary>
        private Dictionary<(uint Bar, uint Slot), (uint Type, ulong Value)> actionSlots;

        /// <summary>ActionSlotDefinitions' default for one slot (empty when the table has no row for it).</summary>
        private static (uint Type, ulong Value) DefaultActionSlot(uint bar, uint slot)
        {
            ActionSlotDefinitionEntry entry = GameTableManager.Instance.ActionSlotDefinitions?.Entries
                .FirstOrDefault(e => e.BarId == bar && e.SlotId == slot);
            return entry == null ? (ActionSlotEmpty, 0ul) : (entry.DefaultType, entry.DefaultValue);
        }

        /// <summary>One slot as the client shows it (empty before the bars are sent).</summary>
        internal (uint Type, ulong Value) ActionSlot(uint bar, uint slot)
        {
            lock (actionSlotsLock)
                return actionSlots != null && actionSlots.TryGetValue((bar, slot), out var value) ? value : (ActionSlotEmpty, 0ul);
        }

        /// <summary>Sets the server's copy of the client's bars: what SendSelfToClient carried (tests seed it here).</summary>
        internal void SetActionSlotsSent(IEnumerable<((uint Bar, uint Slot) Key, (uint Type, ulong Value) Slot)> slots)
        {
            lock (actionSlotsLock)
                actionSlots = slots.ToDictionary(s => s.Key, s => s.Slot);
        }

        /// <summary>
        /// Sets an action bar slot the player chose (ActionManager sub 2): checked, saved, and confirmed to the client
        /// with ActionManagerUpdateSlot. An item slot must name one of the player's own items.
        /// </summary>
        public void SetActionSlot(uint bar, uint slot, uint type, ulong value)
        {
            bool valid = bar < ActionBarCount && slot < ActionSlotsPerBar && type switch
            {
                ActionSlotEmpty => true,
                ActionSlotItemDefinition => Game.Inventory.ItemDefinitionManager.Get((uint)value) != null,
                ActionSlotItem => Inventory.Get(value) != null,
                _ => false
            };
            if (!valid)
            {
                log.Debug($"{CharacterName} asked for action slot {bar}/{slot} = {type}:{value:X}, refused.");
                return;
            }
            lock (actionSlotsLock)
                if (actionSlots != null)
                    actionSlots[(bar, slot)] = (type, value);
            ulong characterId = Character.Id;
            Db.Characters.Save(c =>
            {
                var existing = c.CharacterActionSlot.Find(characterId, bar, slot);
                if (existing == null)
                    c.CharacterActionSlot.Add(new CharacterActionSlotModel
                    {
                        CharacterId = characterId, BarId = bar, SlotId = slot, Type = type, Value = value
                    });
                else
                {
                    existing.Type = type;
                    existing.Value = value;
                }
            });
            EnqueueMessage(new ActionManagerUpdateSlot { BarId = bar, SlotId = slot, Type = type, Value = value });
        }

        /// <summary>
        /// Puts an item on the action bar the way the 0.589 client did itself for a right-clicked tool (FUN_1433a0b80).
        /// The 0.695 copy of that routine (FUN_14344e300) is never called: re/tools/refscan.py finds no call, jump or
        /// pointer to it, and the 0.695 right-click sends only the equip (TransferItem bag → main hand), so the slot
        /// comes from the server. Same rule as the client's: nothing when a slot already holds the item (by guid, or by
        /// definition: a type-1 slot of a non-stacking item, which the client's bar builder FUN_14344daa0 shows as a guid
        /// slot of the player's copy — equipped first, then the bag, FUN_142f389f0 — when the definition's stack size
        /// (+0xe4) is 1, and that guid is what the routine compares), else the first empty slot, bar by bar, slot by slot.
        /// The client preferred its active bar (+0x78); the server is never told which bar is shown (Ui.SetActiveActionBar
        /// FUN_1435c8290 → FUN_14344eaa0 only stores +0x78; hotkey use FUN_14344e200 / FUN_14344c420 and every 0x9A request
        /// name their bar themselves), so bar 0 comes first — the bar every client shows until the player switches
        /// (ActionBar.lua OnWindowLoaded: SelectedBar 0) (trace/0695/phaseE2-building.md L193). The slot is saved and sent as
        /// a slot the player set (<see cref="SetActionSlot"/>; the client applies an unrequested ActionManagerUpdateSlot
        /// at once, FUN_142cd9040 → FUN_143458f00). Returns whether the item is on a bar afterwards.
        /// </summary>
        public bool PlaceOnActionBar(CharacterItemModel item)
        {
            if (item == null || Inventory?.Get(item.Id) == null)
                return false;
            (uint Bar, uint Slot)? free = null;
            // FUN_14344daa0 binds a definition slot to the player's item only for definitions that don't stack (+0xe4 == 1).
            bool bindsDefinition = Game.Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId)?.MaxStack is null or <= 1;
            lock (actionSlotsLock)
            {
                if (actionSlots == null)
                    return false;
                for (uint bar = 0; bar < ActionBarCount; bar++)
                    for (uint slot = 0; slot < ActionSlotsPerBar; slot++)
                    {
                        (uint type, ulong value) = actionSlots.TryGetValue((bar, slot), out var held) ? held : (ActionSlotEmpty, 0ul);
                        if ((type == ActionSlotItem && value == item.Id) || (type == ActionSlotItemDefinition && value == item.ItemDefinitionId && bindsDefinition))
                            return true;
                        if (type == ActionSlotEmpty && free == null)
                            free = (bar, slot);
                    }
            }
            if (free == null)
            {
                log.Debug($"{CharacterName}: no free action slot for item {item.ItemDefinitionId}.");
                return false;
            }
            SetActionSlot(free.Value.Bar, free.Value.Slot, ActionSlotItem, item.Id);
            log.Debug($"{CharacterName}: item {item.ItemDefinitionId} put on action slot {free.Value.Bar}/{free.Value.Slot}.");
            return true;
        }

        /// <summary>Drops the saved choice for one slot (or every slot) so it shows its default again.</summary>
        public void ForgetActionSlots(uint? bar = null, uint? slot = null)
        {
            // The client already put the slot(s) back to the default (FUN_14339f280 / FUN_14339f180): so does our copy.
            lock (actionSlotsLock)
                if (actionSlots != null)
                    foreach ((uint Bar, uint Slot) key in actionSlots.Keys.ToList())
                        if (bar == null || (key.Bar == bar && key.Slot == slot))
                            actionSlots[key] = DefaultActionSlot(key.Bar, key.Slot);
            ulong characterId = Character.Id;
            Db.Characters.Save(c => c.CharacterActionSlot.RemoveRange(c.CharacterActionSlot.Where(s =>
                s.CharacterId == characterId && (bar == null || (s.BarId == bar && s.SlotId == slot)))));
            log.Debug($"{CharacterName} reset action slot{(bar == null ? "s" : $" {bar}/{slot}")} to default.");
        }

        /// <summary>
        /// The action bars for SendSelfToClient: each slot's saved choice (an item slot only while the item is still
        /// owned), else its ActionSlotDefinitions default. What is sent becomes the server's copy (<see cref="actionSlots"/>).
        /// </summary>
        private List<SendSelfToClient.Hotbar> BuildHotbars()
        {
            const uint barCount = ActionBarCount;
            const uint slotsPerBar = ActionSlotsPerBar;

            var chosen = new Dictionary<(uint, uint), CharacterActionSlotModel>();
            foreach (CharacterActionSlotModel saved in Db.Characters.GetActionSlots(Character.Id))
                chosen[(saved.BarId, saved.SlotId)] = saved;
            var defaults = GameTableManager.Instance.ActionSlotDefinitions.Entries.ToDictionary(e => (e.BarId, e.SlotId));
            var hotbars = new List<SendSelfToClient.Hotbar>();
            var sent = new List<((uint, uint), (uint, ulong))>();
            for (uint bar = 0; bar < barCount; bar++)
            {
                var hotbar = new SendSelfToClient.Hotbar { HotbarId = bar };
                for (uint slot = 0; slot < slotsPerBar; slot++)
                {
                    defaults.TryGetValue((bar, slot), out var entry);
                    uint type;
                    ulong value;
                    if (chosen.TryGetValue((bar, slot), out CharacterActionSlotModel mine)
                        && (mine.Type != ActionSlotItem || Inventory.Get(mine.Value) != null))
                        (type, value) = (mine.Type, mine.Value);
                    else
                    {
                        if (mine != null)
                            log.Debug($"{CharacterName}: saved action slot {bar}/{slot} names item {mine.Value:X}, which is gone; using the default.");
                        (type, value) = (entry?.DefaultType ?? 0, entry?.DefaultValue ?? 0);
                    }
                    hotbar.HotbarButtons.Add(new SendSelfToClient.Hotbar.HotbarButton
                    {
                        HotbarId = bar, SlotId = slot, ButtonType = type, ItemId = value
                    });
                    sent.Add(((bar, slot), (type, value)));
                }
                hotbars.Add(hotbar);
            }
            SetActionSlotsSent(sent);
            return hotbars;
        }
    }
}
