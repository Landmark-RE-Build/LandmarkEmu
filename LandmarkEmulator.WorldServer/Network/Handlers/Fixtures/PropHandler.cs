// PropHandler.cs: the PropBase 0xED handlers, bound by their models (Phase 4 lane L3; one switch over the raw body
// before, docs/refactor-plan.md "Handlers"). The logic is in Game/Fixtures/Props and PropSettings.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Prop requests (PropBase 0xED, u8 sub): place from the palette (0x12), save the gizmo position (3), pick up (5),
    /// delete (7), duplicate (0x0F), sign text (0x13 set, 0x14 ask), name (0x19), on/off (0x1A), tint (0x16, 0x18),
    /// settings (0x1B), a question answered (0x1D). The logic is in <see cref="Props"/>.
    /// <para>A prop request means the build-mode prop menu is closed (a button was used, or the player went on to
    /// something else): its name label goes first (<see cref="Props.HideMenuName"/>, Game/Fixtures/Props.MenuName.cs),
    /// for every request but the prop tool's own state reports (0x0C), and also for one too short to act on. A body a
    /// model cannot read is dropped by the dispatcher before that.</para>
    /// <para>The family class: the subs without a model go to <see cref="Other"/>.</para>
    /// </summary>
    [ZoneFamily(ZoneBase.Prop)]
    public static class PropHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>Access (1): the prop tool picked a placed prop to move.</summary>
        [ZoneMessageHandler]
        public static void Access(WorldSession session, PropAccess m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.Access(session.Player, m.Prop);
        }

        /// <summary>Save (3): where the prop goes (a short body is logged as a short save).</summary>
        [ZoneMessageHandler]
        public static void Save(WorldSession session, PropSave m)
        {
            Props.HideMenuName(session.Player);
            Props.Save(session.Player, m);
        }

        /// <summary>PickUp (5): Send to Inventory, or Recycle when the mode byte says so.</summary>
        [ZoneMessageHandler]
        public static void PickUp(WorldSession session, PropPickUp m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.PickUp(session.Player, m.Prop, false, m.Recycle);
        }

        /// <summary>Delete (7).</summary>
        [ZoneMessageHandler]
        public static void Delete(WorldSession session, PropDelete m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.PickUp(session.Player, m.Prop, true);
        }

        /// <summary>
        /// RequestList (9, /queryprops): logged only. A developer query with no live answer found (see
        /// <see cref="PropRequestList"/>).
        /// </summary>
        [ZoneMessageHandler]
        public static void RequestList(WorldSession session, PropRequestList m)
        {
            Props.HideMenuName(session.Player);
            log.Debug($"{session.Player.CharacterName}: /queryprops {BitConverter.ToString(m.Tail)} (no reply).");
        }

        /// <summary>PropProcessorStateNotification (0x0C): the placement tool's state report; informational, no reply, and
        /// the menu label stays.</summary>
        [ZoneMessageHandler]
        public static void PropProcessorStateNotification(WorldSession session, PropProcessorStateNotification m)
        {
        }

        /// <summary>Duplicate (0x0F).</summary>
        [ZoneMessageHandler]
        public static void Duplicate(WorldSession session, PropDuplicate m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.Duplicate(session.Player, m.Prop);
        }

        /// <summary>PlacePropById (0x12): a prop from the build palette.</summary>
        [ZoneMessageHandler]
        public static void PlacePropById(WorldSession session, PropPlacePropById m)
        {
            Props.HideMenuName(session.Player);
            Props.PlaceFromPalette(session.Player, m.PropId);
        }

        /// <summary>UpdatePropTextRequest (0x13): new sign text.</summary>
        [ZoneMessageHandler]
        public static void UpdatePropText(WorldSession session, PropUpdatePropTextRequest m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.SetText(session.Player, m.Prop, m.Text);
        }

        /// <summary>EditPropTextRequest (0x14): the text editor asks for the text.</summary>
        [ZoneMessageHandler]
        public static void EditPropText(WorldSession session, PropEditPropTextRequest m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.SendText(session.Player, m.Prop);
        }

        /// <summary>SetTintRequest (0x16): the build tray's tint tab tints props.</summary>
        [ZoneMessageHandler]
        public static void SetTint(WorldSession session, PropSetTintRequest m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.SetTint(session.Player, m.Props, m.AliasHash);
        }

        /// <summary>AvailableTintsRequest (0x18): the build tray's tint tab opened.</summary>
        [ZoneMessageHandler]
        public static void AvailableTints(WorldSession session, PropAvailableTintsRequest m)
        {
            Props.HideMenuName(session.Player);
            Props.SendTintList(session.Player);
        }

        /// <summary>SetPropName (0x19).</summary>
        [ZoneMessageHandler]
        public static void SetPropName(WorldSession session, PropSetPropName m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.SetName(session.Player, m.Prop, m.Name);
        }

        /// <summary>SetPropEnable (0x1A): a light or effect switched on or off.</summary>
        [ZoneMessageHandler]
        public static void SetPropEnable(WorldSession session, PropSetPropEnable m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Props.SetEnabled(session.Player, m.Prop, m.Enabled);
        }

        /// <summary>EditSettingsRequest (0x1B): the settings window.</summary>
        [ZoneMessageHandler]
        public static void EditSettings(WorldSession session, PropEditSettingsRequest m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                PropSettings.SendSettings(session.Player, m.Prop);
        }

        /// <summary>NpcDialogResponse (0x1D): a Yes / No question answered.</summary>
        [ZoneMessageHandler]
        public static void NpcDialogResponse(WorldSession session, PropNpcDialogResponse m)
        {
            Props.HideMenuName(session.Player);
            if (!m.Truncated)
                Interactions.DialogResponse(session.Player, m.QuestionId, m.Accepted);
        }

        /// <summary>
        /// PropBase 0xED, every other sub (none the client is known to send): the menu label goes, the sub is counted
        /// unanswered and logged, as the retired legacy PropRequest handler did (PropProcessorStateNotification 0x0C has
        /// its model, so the check below only keeps that handler's rule).
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            if (message.Sub != PropSub.PropProcessorStateNotification)
                Props.HideMenuName(session.Player);
            Network.OpcodeStats.Unanswered("Prop 0xED", message.Sub);
            log.Debug($"Unhandled prop request 0x{message.Sub:X2}: {BitConverter.ToString(message.Body.ToArray())}");
        }
    }
}
