// PropBase 0xED sub 0x12 (C→S): a prop picked from the build palette (Phase 4 lane L3; read by hand in
// Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlacePropById, PropBase 0xED sub 0x12 (u8), C→S [P]. Layout: <c>{u32 prop id}</c> (from the build palette). The
    /// server spawns the prop for its owner and starts the client's placement session (<see cref="PropAccessReply"/>
    /// once the client has asked for the prop's full data); the client then sends <see cref="PropSave"/>.
    /// <para>Strict: a body shorter than the id does not read (the old reader threw on it). Bytes after the id were
    /// never read (<see cref="Tail"/>).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.PlacePropById, Direction.ToServer)]
    public sealed class PropPlacePropById : ZoneMessage
    {
        public uint PropId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            PropId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(PropId);
            writer.WriteBytes(Tail);
        }
    }
}
