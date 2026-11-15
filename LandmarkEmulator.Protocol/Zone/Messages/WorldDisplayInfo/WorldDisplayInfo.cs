// WorldDisplayInfo 0x59 (S→C, no sub): one u32 at zone-in (rewrite Phase 4 lane L12; written by hand as a captured hex
// body in Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketWorldDisplayInfo, family 0x59 without a sub, S→C (the 0.695 client's reader) [P]. Layout <c>{u32}</c>: stored at
    /// game +0x32500 and read only as the "Player GUID" field of the client's crash-report metadata (docs/unknowns.md).
    /// The server sends 0, as live did. Sent once by Game/Sessions/ZoneIn at the first ClientIsReady.
    /// </summary>
    [ZoneMessage(ZoneBase.WorldDisplayInfo, Direction.ToClient)]
    public sealed class WorldDisplayInfo : ZoneMessage
    {
        /// <summary>The crash-report "Player GUID" value (0).</summary>
        public uint Value { get; set; }

        public override void Read(GamePacketReader reader) => Value = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(Value);
    }
}
