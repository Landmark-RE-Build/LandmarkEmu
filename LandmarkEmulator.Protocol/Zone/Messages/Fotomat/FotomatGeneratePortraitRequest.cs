// Fotomat 0x98 sub 1 (C→S): the requester's appearance for a rendered portrait (rewrite Phase 5 wave D1, lane L8; before,
// the legacy FotomatRequest carried the body and Game/Characters/Portraits.cs only logged it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GeneratePortraitRequest, FotomatBase 0x98 sub 1 (the i16 sub's low byte), C→S [P] (FUN_142ebf000, Lua
    /// RequestPortrait, at most once a minute; a Zone-channel message): <c>{u8 sub high byte (0), the requester's
    /// appearance block (~7 KB)}</c> for a portrait service to render. The server has no renderer: the request is only
    /// logged (Game/Characters/Portraits, or the world's RemoteCommerceService).
    /// <para>Lenient: an empty body (not even the high byte) reads with <see cref="ZoneMessage.Truncated"/> set (nothing is
    /// done). A non-zero <see cref="SubHigh"/> is another i16 sub of the client's, which the server ignores. The appearance
    /// block is not decoded (<see cref="Appearance"/>).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Fotomat, FotomatSub.GeneratePortraitRequest, Direction.ToServer)]
    public sealed class FotomatGeneratePortraitRequest : ZoneMessage
    {
        /// <summary>The i16 sub's high byte (0 in everything the client sends); the header holds the low byte.</summary>
        public byte SubHigh { get; set; }

        /// <summary>The bytes after the i16 sub: the appearance block as the client wrote it (not decoded).</summary>
        public byte[] Appearance { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU8(out byte high))
            {
                Truncated = true;
                return;
            }
            SubHigh = high;
            Appearance = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing, so Write gives back nothing (docs/packets/recipe.md "Strict or lenient").
            if (Truncated)
                return;
            writer.WriteU8(SubHigh);
            writer.WriteBytes(Appearance);
        }
    }
}
