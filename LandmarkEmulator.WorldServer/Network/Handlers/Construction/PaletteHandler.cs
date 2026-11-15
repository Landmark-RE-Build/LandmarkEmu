// PaletteHandler.cs: the PaletteBase 0xF5 handlers, one per client message (rewrite Phase 4 lane L7, the per-family
// recipe in docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// PaletteBase 0xF5 (u16 sub): the build palettes (<see cref="Palettes"/>). The family class: the subs without a
    /// model (Create, Delete, unknown ones) go to <see cref="Other"/>, which logs them as the old switch's default did; an
    /// AddEntry or DeleteEntry too short to read (<see cref="ZoneMessage.Truncated"/>) is logged the same way, as before.
    /// </summary>
    [ZoneFamily(ZoneBase.Palette)]
    public static class PaletteHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>A request the server does not act on: the Info line the old switch's default wrote.</summary>
        private static void Unhandled(WorldSession session, uint sub, ReadOnlyMemory<byte> body)
            => log.Info($"{session.Player.CharacterName}: palette sub {sub}: {BitConverter.ToString(body.ToArray())}");

        /// <summary>AddEntry (sub 3): a slot assigned.</summary>
        [ZoneMessageHandler]
        public static void AddEntry(WorldSession session, PaletteAddEntry request)
        {
            if (request.Truncated)
                Unhandled(session, PaletteSub.AddEntry, request.Source);
            else
                Palettes.AddEntry(session.Player, request.Palette, request.Slot, request.Type, request.Value);
        }

        /// <summary>DeleteEntry (sub 4): a slot cleared.</summary>
        [ZoneMessageHandler]
        public static void DeleteEntry(WorldSession session, PaletteDeleteEntry request)
        {
            if (request.Truncated)
                Unhandled(session, PaletteSub.DeleteEntry, request.Source);
            else
                Palettes.ClearSlot(session.Player, request.Palette, request.Slot);
        }

        /// <summary>SlotUpdates (sub 7): the palettes' radial-menu positions, logged.</summary>
        [ZoneMessageHandler]
        public static void SlotUpdates(WorldSession session, PaletteSlotUpdates request)
            => Palettes.SlotUpdates(session.Player, request.Source);

        /// <summary>Every other sub: logged, not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Unhandled(session, message.Sub, message.Body);
    }
}
