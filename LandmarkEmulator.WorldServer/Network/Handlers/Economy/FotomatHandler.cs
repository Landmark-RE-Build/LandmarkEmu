// FotomatHandler.cs: the Fotomat 0x98 handlers (split out of MiscHandler in rewrite step H3a; one handler per client
// message since Phase 5 wave D1, lane L8, the per-family recipe in docs/packets/recipe.md: the legacy FotomatRequest
// carried every sub's bytes before).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// FotomatBase 0x98: portraits and headshots (<see cref="Game.Characters.Portraits"/>, the commerce back end's). The
    /// client's sub is an i16 and the family is declared u8: each model sits at the sub's low byte and carries the high
    /// byte (<c>SubHigh</c>); a non-zero high byte is another sub of the client's, ignored as the old handler ignored
    /// every sub it did not know. The family class: the other subs go to <see cref="Other"/>, which does nothing.
    /// </summary>
    [ZoneFamily(ZoneBase.Fotomat)]
    public static class FotomatHandler
    {
        /// <summary>
        /// PortraitDataRequest (sub 2): the character's stored image to the commerce back end, which answers with
        /// PlayerImageData 3 when there is one. A body without the character is not acted on, as before.
        /// </summary>
        [ZoneMessageHandler]
        public static void PortraitDataRequest(WorldSession session, FotomatPortraitDataRequest request)
        {
            if (request.Truncated || request.SubHigh != 0)
                return;
            Game.WorldChannel.WorldChannelServices.Commerce.PortraitRequest(session.Player, request);
        }

        /// <summary>GeneratePortraitRequest (sub 1): logged by the commerce back end (there is no renderer).</summary>
        [ZoneMessageHandler]
        public static void GeneratePortraitRequest(WorldSession session, FotomatGeneratePortraitRequest request)
        {
            if (request.Truncated || request.SubHigh != 0)
                return;
            Game.WorldChannel.WorldChannelServices.Commerce.PortraitRequest(session.Player, request);
        }

        /// <summary>Every other sub (PlayerImageData 3 or 4 from the client, unknown subs): nothing, as the old handler.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
        }
    }
}
