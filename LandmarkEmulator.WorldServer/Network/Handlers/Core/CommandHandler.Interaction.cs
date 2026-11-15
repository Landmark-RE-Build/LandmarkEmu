// CommandHandler.Interaction.cs: part of the partial class CommandHandler (main file: Core/CommandHandler.cs).
//
// The Command 0x1E subs of interactions and items, one handler method per message, bound by the model's type (Phase 5,
// lane L13; docs/packets/recipe.md): using an entity or an item, selecting a player, ending an interaction, build mode
// and item definition requests. Moved unchanged out of HandleCommand's switch.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    public static partial class CommandHandler
    {
        /// <summary>
        /// InteractRequest (Command 0x1E sub 0x09, <see cref="CommandInteractRequest"/>): the player used an entity (a
        /// crafting station's window, a chest, a vault; Game/Fixtures/Interactions.cs).
        /// </summary>
        [ZoneMessageHandler]
        public static void Interact(WorldSession session, CommandInteractRequest request)
            => Game.Fixtures.Interactions.Interact(session.Player, request.Guid);

        /// <summary>PlayerSelect (Command 0x1E sub 0x16, <see cref="CommandPlayerSelect"/>): nothing to do, no answer.</summary>
        [ZoneMessageHandler]
        public static void PlayerSelect(WorldSession session, CommandPlayerSelect request)
        {
        }

        /// <summary>
        /// FreeInteractionNpc (Command 0x1E sub 0x17, <see cref="CommandFreeInteractionNpc"/>): the client let go of the
        /// entity it was interacting with (window closed, walked away). No reply; the server keeps no interaction lock.
        /// </summary>
        [ZoneMessageHandler]
        public static void FreeInteractionNpc(WorldSession session, CommandFreeInteractionNpc request)
            => log.Debug($"{session.Player.CharacterName} ended an interaction ({BitConverter.ToString(request.Tail)}).");

        /// <summary>
        /// BuilderMode (Command 0x1E sub 0x5A, <see cref="CommandBuilderMode"/>, FUN_1433bec40): the player entered or left
        /// build mode. The client wants no answer; the held item is put away and brought back (Game.Construction.BuildModeHolster).
        /// An empty body is skipped.
        /// </summary>
        [ZoneMessageHandler]
        public static void BuilderMode(WorldSession session, CommandBuilderMode request)
        {
            if (!request.Truncated)
                Game.Construction.BuildModeHolster.BuildMode(session.Player, request.On != 0);
        }

        /// <summary>
        /// ItemDefinitionRequest (Command 0x1E sub 0x49, <see cref="CommandItemDefinitionRequest"/>): the client lacks a
        /// definition (FUN_14335a2e0); answered with that one definition (0x4A), which drops it from its pending list.
        /// </summary>
        [ZoneMessageHandler]
        public static void ItemDefinition(WorldSession session, CommandItemDefinitionRequest request)
            => Game.Inventory.ItemDefinitionManager.SendDefinition(session.Player, request.Id);

        /// <summary>InteractionItem (Command 0x1E sub 0x4C, <see cref="CommandInteractionItem"/>): see <see cref="UseItem"/>.</summary>
        [ZoneMessageHandler]
        public static void InteractionItem(WorldSession session, CommandInteractionItem request)
            => UseItem(session.Player, request.Item);

        /// <summary>
        /// Command InteractionItem: using an item through its interaction (right-click). Only the Build Site Flag does
        /// something today: it starts build-site placement.
        /// </summary>
        private static void UseItem(Player player, ulong itemGuid)
        {
            var item = player.Inventory.Get(itemGuid);
            if (item == null)
            {
                log.Debug($"{player.CharacterName} used item 0x{itemGuid:X}, which they don't have.");
                return;
            }
            if (item.ItemDefinitionId == Game.Sites.Claims.BuildSiteFlagItem)
                Game.Sites.Claims.BeginPlacement(player);
            else
                log.Debug($"{player.CharacterName} used item {item.ItemDefinitionId}, which has no use yet.");
        }
    }
}
