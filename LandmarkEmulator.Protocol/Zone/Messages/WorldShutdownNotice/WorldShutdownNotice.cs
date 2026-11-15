// WorldShutdownNotice 0x5F (S→C, no sub): a shutdown warning step (rewrite Phase 4 lane L12; written by hand in
// Game/Operations/Shutdown before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketWorldShutdownNotice, family 0x5F without a sub, S→C [P class]. Layout <c>{u32 seconds, str text, u32}</c>: the
    /// seconds left and the operator's text. Sent to everyone online at each of Game/Operations/Shutdown's warning steps
    /// (one packet built once).
    /// </summary>
    [ZoneMessage(ZoneBase.WorldShutdownNotice, Direction.ToClient)]
    public sealed class WorldShutdownNotice : ZoneMessage
    {
        public uint Seconds { get; set; }
        public string Text { get; set; } = "";

        /// <summary>[?] the closing u32; 0 from the server (OPEN-LEADS).</summary>
        public uint Unknown0 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Seconds = reader.ReadU32();
            Text = reader.ReadStr();
            Unknown0 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Seconds);
            writer.WriteStr(Text);
            writer.WriteU32(Unknown0);
        }
    }
}
