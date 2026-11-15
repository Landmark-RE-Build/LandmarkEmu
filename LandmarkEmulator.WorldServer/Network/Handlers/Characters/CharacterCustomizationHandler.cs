// CharacterCustomizationHandler.cs: the CharacterCustomizationBase 0x11C handlers (rewrite Phase 4 lane L10, the
// per-family recipe in docs/packets/recipe.md; a one-line forwarder to Game.Characters.Barbershop since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// CharacterCustomizationBase 0x11C (u8 sub): the barbershop (<see cref="Barbershop"/>). The family class: the two
    /// requests the client sends have their models; any other sub is logged in <see cref="Other"/>, as the old handler
    /// did.
    /// </summary>
    [ZoneFamily(ZoneBase.CharacterCustomization)]
    public static class CharacterCustomizationHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>PlayerSet (sub 1): the Parlor's purchase (<see cref="Barbershop.PlayerSet"/>).</summary>
        [ZoneMessageHandler]
        public static void PlayerSet(WorldSession session, CharacterCustomizationPlayerSet request)
            => Barbershop.PlayerSet(session.Player, request.Character, request.SlotsTruncated,
                request.Slots.Select(s => (s.Slot, s.Option, s.Tint)).ToList(), request.SkinTint,
                request.TextTruncated || request.RaceTruncated ? null : (request.Race, request.Gender));

        /// <summary>EquippedAttachmentRequest (sub 3): answered with what the character wears, whatever the body holds.</summary>
        [ZoneMessageHandler]
        public static void EquippedAttachmentRequest(WorldSession session, CharacterCustomizationEquippedAttachmentRequest request)
            => Barbershop.SendAttachments(session.Player);

        /// <summary>Every other sub: logged (the debug line the old handler logged), not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => log.Debug($"{session.Player.CharacterName}: unhandled customization sub {message.Sub}: {BitConverter.ToString(message.Body.ToArray())}");
    }
}
