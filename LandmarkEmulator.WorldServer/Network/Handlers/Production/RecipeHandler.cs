// RecipeHandler.cs: the RecipeBase 0x42 request handlers (crafting, stations, repair, salvage), one per sub (rewrite
// Phase 4 lane L5; before, CraftingHandler.HandleRecipe read the legacy SubRequest32 body by hand).
namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Crafting requests (Recipe 0x42, u32 sub): start (1) and cancel (3) a craft, the station window closed (6) or opened
    /// from the client's own UI (0x23), the component image sets (0x1C, answered here with an empty list), a repair (0x21)
    /// and the two salvage requests (0x18 / 0x19). Every other sub is counted unanswered ("Recipe").
    /// </summary>
    [ZoneFamily(ZoneBase.Recipe)]
    public static class RecipeHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        [ZoneMessageHandler]
        public static void StartRequest(WorldSession session, RecipeStartRequest request)
            => Game.Production.Crafting.HandleStart(session.Player, request.RecipeId, request.Count);

        [ZoneMessageHandler]
        public static void CancelRequest(WorldSession session, RecipeCancelRequest request)
            => Game.Production.Crafting.Cancel(session.Player);

        [ZoneMessageHandler]
        public static void CraftWindowEnableRequest(WorldSession session, RecipeCraftWindowEnableRequest request)
            => Game.Production.Crafting.StationClosed(session.Player);

        [ZoneMessageHandler]
        public static void PlayerOpenCraftingWindow(WorldSession session, RecipePlayerOpenCraftingWindow request)
            => Game.Production.Crafting.UiStationOpened(session.Player, request.Station);

        /// <summary>
        /// RecipecComponentImageSetIdsRequest (empty): answered with the image set ids, a HashList&lt;int&gt; the client
        /// stores at its recipe manager +0x398. Empty for now.
        /// </summary>
        [ZoneMessageHandler]
        public static void ComponentImageSetIdsRequest(WorldSession session, RecipeComponentImageSetIdsRequest request)
            => session.Player.Send(new RecipeComponentImageSetIdsResponse());

        [ZoneMessageHandler]
        public static void RepairItemRequest(WorldSession session, RecipeRepairItemRequest request)
            => Game.Items.Durability.Repair(session.Player, request.Guid);

        [ZoneMessageHandler]
        public static void SalvagingAddItemRequest(WorldSession session, RecipeSalvagingAddItemRequest request)
            => Game.Items.Salvaging.AddItem(session.Player, request.RecipeId, request.Slot, request.Guid);

        [ZoneMessageHandler]
        public static void SalvagingStartRequest(WorldSession session, RecipeSalvagingStartRequest request)
            => Game.Items.Salvaging.Start(session.Player, request.RecipeId, request.Entries.Select(e => e.Guid).ToList());

        /// <summary>Every other sub: counted unanswered.</summary>
        [ZoneSubFallback]
        public static void Unknown(WorldSession session, SubMessage message)
        {
            Network.OpcodeStats.Unanswered("Recipe", message.Sub);
            log.Debug($"Unhandled recipe request 0x{message.Sub:X2}: {BitConverter.ToString(message.Body.ToArray())}");
        }
    }
}
