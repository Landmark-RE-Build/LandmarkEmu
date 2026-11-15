// ClientPcData 0xDD sub 1 (C→S): the speech pack the player picked (rewrite Phase 5 wave D2, lane L12; a case of the
// legacy ClientPcDataRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetSpeechPackPacket, ClientPcData 0xDD sub 1 (u8), client → server [P] (Lua RequestSpeechPack; send helper
    /// FUN_142fc59f0). Layout after the sub: <c>{u32 speech pack}</c>. Not handled yet: the server logs it
    /// (Network/Handlers/ClientUi/ClientPcDataHandler) and answers nothing.
    /// <para>Lenient, as the server always took it (the legacy handler read no field): a body shorter than the u32 is kept
    /// whole as <see cref="Tail"/> with <see cref="ZoneMessage.Truncated"/> set; bytes after the u32 are the Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientPcData, ClientPcDataSub.SetSpeechPack, Direction.ToServer)]
    public sealed class SetSpeechPack : ZoneMessage
    {
        /// <summary>The speech pack's id (0 when the body was too short).</summary>
        public uint SpeechPack { get; set; }

        /// <summary>The bytes after the speech pack, or the whole short body.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                Truncated = true;
            else
                SpeechPack = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (docs/packets/recipe.md).
            if (!Truncated)
                writer.WriteU32(SpeechPack);
            writer.WriteBytes(Tail);
        }
    }
}
