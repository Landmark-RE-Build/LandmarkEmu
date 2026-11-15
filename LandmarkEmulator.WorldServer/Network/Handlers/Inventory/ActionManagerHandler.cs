// ActionManagerHandler.cs: the ActionManagerBase 0x9A (hotbar) request handlers, one per sub (rewrite Phase 4 lane L5;
// before, ActionBarHandler.HandleActionManager read the legacy SubRequest8 body by hand).
namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Hotbar (ActionManager 0x9A, u8 sub) requests. Sub 1 clears a slot, sub 2 (a drag onto the bar, Lua Ui.SetSlot)
    /// sets one; the Player checks, saves and confirms the slot (<see cref="Player.SetActionSlot"/>, ActionManagerUpdateSlot).
    /// Sub 3 / 4 put one slot / every slot back to its default. A body too short for its sub, and every other sub, is
    /// counted unanswered ("ActionBar").
    /// </summary>
    [ZoneFamily(ZoneBase.ActionManager)]
    public static class ActionManagerHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>Sub 1: empties the slot (dragging a slot elsewhere sends set-new, then clear-old).</summary>
        [ZoneMessageHandler]
        public static void RequestClearSlot(WorldSession session, ActionManagerRequestClearSlot request)
        {
            if (request.Truncated)
                Unanswered(ActionManagerSub.RequestClearSlot, request.Tail.Length);
            else
                session.Player.SetActionSlot(request.BarId, request.SlotId, Player.ActionSlotEmpty, 0);
        }

        /// <summary>Sub 2: sets the slot to an item definition, an item or nothing.</summary>
        [ZoneMessageHandler]
        public static void RequestSetSlot(WorldSession session, ActionManagerRequestSetSlot request)
        {
            if (request.Truncated)
                Unanswered(ActionManagerSub.RequestSetSlot, request.Tail.Length);
            else
                session.Player.SetActionSlot(request.BarId, request.SlotId, request.Type, request.Value);
        }

        /// <summary>
        /// Sub 3: the client already put the slot back to ActionSlotDefinitions' default (FUN_14339f280); forget the saved
        /// choice so the default stays after a relog.
        /// </summary>
        [ZoneMessageHandler]
        public static void DefaultSlot(WorldSession session, ActionManagerDefaultSlot request)
        {
            if (request.Truncated)
                Unanswered(ActionManagerSub.DefaultSlot, request.Tail.Length);
            else
                session.Player.ForgetActionSlots(request.BarId, request.SlotId);
        }

        /// <summary>Sub 4: as sub 3 for every slot (FUN_14339f180).</summary>
        [ZoneMessageHandler]
        public static void DefaultAllSlots(WorldSession session, ActionManagerDefaultAllSlots request)
            => session.Player.ForgetActionSlots();

        /// <summary>Every other sub (none is known): counted unanswered.</summary>
        [ZoneSubFallback]
        public static void Unknown(WorldSession session, SubMessage message) => Unanswered(message.Sub, message.Body.Length);

        private static void Unanswered(uint sub, int length)
        {
            Network.OpcodeStats.Unanswered("ActionBar", sub);
            log.Debug($"Unhandled action bar request {sub} ({length} bytes).");
        }
    }
}
