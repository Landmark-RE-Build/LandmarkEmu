// Broadcast 0x4F (S→C, no sub): a broadcast line (rewrite Phase 4 lane L12; written by hand in Game/Operations/Broadcasts
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// BaseBroadcastPacket, family 0x4F without a sub, S→C [P class]. Layout <c>{i16 kind, NameBlock sender, str message,
    /// u32 text id}</c>: the kind chooses the client's format (Game/Operations/Broadcasts: 0 plain, 1 system, 2 zone,
    /// 3 world), the sender's name block carries the first name only (three u32 0, last name ""), a text id of 0 means the
    /// message is the text. The client keeps the message in a StringFixed&lt;256&gt;: Broadcasts cuts it to 255 bytes.
    /// </summary>
    [ZoneMessage(ZoneBase.Broadcast, Direction.ToClient)]
    public sealed class BaseBroadcast : ZoneMessage
    {
        /// <summary>The kind (an i16 on the wire).</summary>
        public short Kind { get; set; }

        public NameBlock Sender { get; set; } = new();
        public string Message { get; set; } = "";

        /// <summary>A client text id, or 0 when <see cref="Message"/> is the text.</summary>
        public uint TextId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Kind = (short)reader.ReadU16();
            Sender = reader.ReadRecord<NameBlock>();
            Message = reader.ReadStr();
            TextId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU16((ushort)Kind);
            writer.WriteRecord(Sender);
            writer.WriteStr(Message);
            writer.WriteU32(TextId);
        }
    }
}
