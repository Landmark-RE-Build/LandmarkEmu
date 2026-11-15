// QuickChat 0x46 (S→C, no sub): the quick-chat data the client gets at zone-in (rewrite Phase 4 lane L12; written by
// hand as a captured hex body in Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// QuickChatSendData, family 0x46 without a sub, S→C (the client's QuickChatSendChatPacketBase, read by the
    /// 0.695 and 0.589 clients) [P class and reader; layout not decoded]. The server supplies the quick-chat
    /// phrase list; live sent the same empty list the server sends (docs/unknowns.md, "QuickChat 0x46 SendData (empty
    /// list)"). The six bytes are kept whole in <see cref="Tail"/> until the reader's fields are named (OPEN-LEADS).
    /// Sent once by Game/Sessions/ZoneIn at the first ClientIsReady (<see cref="Live"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.QuickChat, Direction.ToClient)]
    public sealed class QuickChatSendData : ZoneMessage
    {
        /// <summary>The body as captured from live: <c>01 00 00 00 00 00</c>.</summary>
        private static readonly byte[] LiveBody = { 0x01, 0x00, 0x00, 0x00, 0x00, 0x00 };

        /// <summary>[?] the whole body (fields not decoded).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The empty phrase list live sent.</summary>
        public static QuickChatSendData Live() => new() { Tail = (byte[])LiveBody.Clone() };

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
