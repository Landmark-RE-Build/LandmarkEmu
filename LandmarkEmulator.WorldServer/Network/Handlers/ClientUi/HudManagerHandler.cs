// HudManagerHandler.cs: the HudManager 0xDC handler; split out of MiscHandler unchanged (rewrite step H3a,
// docs/refactor-plan.md "Handlers"). Sub 1 moved onto its new-form model in Phase 4 lane L12 (docs/packets/recipe.md);
// the legacy HudRequest of the other subs is retired since Phase 5 wave D1 (the family class's fallback logs them).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// HudManagerBase 0xDC (u8 sub): right-click menus. The family class: the subs without a model go to
    /// <see cref="Other"/>; a packet too short for its sub is dropped by the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.HudManager)]
    public static class HudManagerHandler
    {
        /// <summary>
        /// Sub 1 (<see cref="HudManagerRadialMenuRequest"/>): the right-click menu for a target
        /// (<see cref="Game.ClientUi.RightClickMenus.Handle"/>); a request too short for its target and type is logged.
        /// </summary>
        [ZoneMessageHandler]
        public static void RadialMenuRequest(WorldSession session, HudManagerRadialMenuRequest request)
        {
            if (request.Truncated)
                Game.ClientUi.RightClickMenus.NotHandled(session.Player, (byte)HudManagerSub.RadialMenuRequest, request.Tail);
            else
                Game.ClientUi.RightClickMenus.Handle(session.Player, request.Target, request.RequestType);
        }

        /// <summary>Every other sub: logged only (as the legacy HudRequest's handler did).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.ClientUi.RightClickMenus.NotHandled(session.Player, (byte)message.Sub, message.Body.ToArray());
    }
}
