// ItemTooltips.cs: item tooltips (Inventory 0x12 ItemTooltipReply): the tooltip data of a definition, and the answer to
// the client's tooltip requests (moved verbatim from Network/Handlers/InventoryHandler in rewrite step H3b;
// docs/refactor-plan.md "Handlers").

namespace LandmarkEmulator.WorldServer.Game.Inventory
{
    /// <summary>
    /// What an item's tooltip shows (Inventory 0x12 ItemTooltipReply, <see cref="InventoryTooltipReply"/>), made from its
    /// definition: the display data and blob, the keywords (Combat.WeaponCombat.ItemKeywordsOf, L158) and, for a gathering
    /// tool, the harvesting area, speed and damage lines (Combat.Abilities.ToolDisplayStats) with their stat names
    /// (Combat.StatNames, CalculatedStatDefinitions.txt).
    /// </summary>
    public static class ItemTooltips
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Tooltip requests (<see cref="TooltipRequest"/>, docs/request-variants.md): 0x11 by item definition (u32 id, then
        /// a flag byte); 0x0F by item instance {u32 owner type, u64 owner, u64 item, ...} — the requester's own item, an
        /// inspected player's equipped item (owner type 1 naming them, the Inspect window), or an item in the chest the
        /// requester has open (owner type 3); 0x10 by a mail attachment's item record (its definition and guid).
        /// </summary>
        public static void Answer(Player player, InventoryItemDefinitionTooltipRequest request)
        {
            if (request.Truncated)
                return;
            Reply(player, true, request.Full, request.DefinitionId, 0, 0);
        }

        /// <summary>
        /// 0x10, a mail attachment (ClientInventory.RequestDetailsForItemInMail): the record the mail window got, keyed by its
        /// guid (Mail.AttachmentItemGuid).
        /// </summary>
        public static void Answer(Player player, InventoryItemInstanceFullTooltipRequest request)
        {
            if (!request.TryGet(out TooltipRequest attachment))
            {
                log.Debug($"Unreadable mail tooltip request ({Convert.ToHexString(request.Tail)}).");
                return;
            }
            Reply(player, false, true, attachment.DefinitionId, attachment.ItemGuid, 0);
        }

        /// <summary>0x0F, an item the player, an inspected player or an open chest holds.</summary>
        public static void Answer(Player player, InventoryItemInstanceTooltipRequest request)
        {
            ulong fraudTimer = 0;
            uint definitionId;
            {
                if (!request.TryGet(out TooltipRequest wanted))
                    return;
                ulong guid = wanted.ItemGuid;
                uint? kind = null;
                if (wanted.OwnerType == TooltipRequest.ChestOwner)
                    // An item in a chest (ToolTipWidget "item|chest" → RequestDetailsForItemInChest): only the chest the
                    // requester has open.
                    kind = Game.Fixtures.Chests.ItemKindFor(player, wanted.OwnerGuid, guid);
                else if (player.Inventory.Get(guid) is CharacterItemModel item)
                {
                    kind = item.ItemDefinitionId;
                    // A store purchase still waiting out StoreTradeWaitHours: the tooltip's "Tradable in %TIME" (L184).
                    fraudTimer = InventoryTooltipReply.FraudTimerOf(item.TradeableAfter, GameClock.UtcNow);
                }
                // The Inspect window's gear (0.695, EquipmentItemRenderer → FUN_1435de7d0): the owner is the inspected
                // player; only their equipped items, which StartInspect showed (TASKS 3.22).
                else if (wanted.OwnerGuid != 0 && wanted.OwnerGuid != player.PlayerGuid
                    && Game.Sessions.PlayerManager.FindByGuid(wanted.OwnerGuid) is Player owner && owner.Inventory?.Get(guid) is { } theirs
                    && theirs.Container == Game.Inventory.Inventory.EquippedContainer)
                    kind = theirs.ItemDefinitionId;
                if (kind is not uint found)
                {
                    log.Debug($"Tooltip 0x{InventorySub.ItemInstanceTooltipRequest:X2} for unknown item {guid:X} (owner type {wanted.OwnerType}, owner {wanted.OwnerGuid:X}).");
                    return;
                }
                definitionId = found;
                Reply(player, false, false, definitionId, guid, fraudTimer);
            }
        }

        /// <summary>ItemTooltipReply (Inventory 0x12) for a definition that has its record; nothing for one without.</summary>
        private static void Reply(Player player, bool byDefinition, bool full, uint definitionId, ulong guid, ulong fraudTimer)
        {
            var definition = Game.Inventory.ItemDefinitionManager.Get(definitionId);
            if (definition?.RawData == null)
                return;
            player.Send(InventoryTooltipReply.Of(byDefinition, full, Game.Inventory.ItemTooltips.Of(definition), guid, fraudTimer));
        }

        /// <summary>The tooltip data of <paramref name="definition"/>.</summary>
        public static ItemTooltip Of(ItemDefinitionManager.ItemDefinition definition)
        {
            var tooltip = new ItemTooltip
            {
                Id = definition.Id,
                NameId = definition.NameId,
                DescriptionId = definition.DescriptionId,
                ImageSetId = definition.ImageSetId,
                Categories = definition.Categories,
                Keywords = Combat.WeaponCombat.ItemKeywordsOf(definition),
                RawData = definition.RawData,
                NoTrade = definition.NoTrade,
                UniqueEquip = definition.UniqueEquip,
            };
            // Stat ids 3 harvesting area, 13 harvesting speed, 12 harvesting damage.
            if (Combat.Abilities.ToolDisplayStats(definition.Id) is var (area, speed, damage))
                foreach ((uint stat, float value) in new[] { (3u, area), (13u, speed), (12u, damage) })
                    tooltip.Stats.Add(new ItemTooltip.Stat(stat, Combat.StatNames.NameText(stat), value));
            return tooltip;
        }
    }
}
