// PropBase 0xED sub 0x18 (C→S): the build tray's tint tab opened (Phase 4 lane L3; handled in Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AvailableTintsRequest, PropBase 0xED sub 0x18 (u8), C→S [P]. No body the server reads (<see cref="Tail"/>); answered with <see cref="PropAvailableTintsReply"/>, the tint palette.
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.AvailableTintsRequest, Direction.ToServer)]
    public sealed class PropAvailableTintsRequest : ZoneMessage
    {
        /// <summary>Any body (never read).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
