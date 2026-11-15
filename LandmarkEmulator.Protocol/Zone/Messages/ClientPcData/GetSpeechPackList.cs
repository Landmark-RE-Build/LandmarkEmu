// ClientPcData 0xDD sub 2 (C→S): the client asks for the speech packs (rewrite Phase 5 wave D2, lane L12; a case of the
// legacy ClientPcDataRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GetSpeechPackListPacket, ClientPcData 0xDD sub 2 (u8), client → server [P] (Lua RequestSpeechPackList;
    /// FUN_142fc56b0). Layout after the sub: <c>{}</c>. The client's answer would be SpeechPackListPacket (sub 3), which
    /// the server does not send yet: it logs the request (Network/Handlers/ClientUi/ClientPcDataHandler).
    /// <para>Any bytes the client sends are the <see cref="Tail"/> (the legacy handler read none).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientPcData, ClientPcDataSub.GetSpeechPackList, Direction.ToServer)]
    public sealed class GetSpeechPackList : ZoneMessage
    {
        /// <summary>The body's bytes (none from the client).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
