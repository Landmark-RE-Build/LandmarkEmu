// PlayerUpdate 0x26 sub 0x51 (S→C): entity state bits set and cleared on a character (rewrite Phase 4 lane L9;
// written by hand in Game/Combat/BlockStance.cs before, BlockStance.DeltaBody).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdateCharacterStateDelta, PlayerUpdate 0x26 sub 0x51, S→C (reader FUN_142c4fb90, which wants exactly these 36
    /// bytes) [P]. Layout: <c>{u64 guid, u64 source, u64 set, u64 clear, u32 time (server ms)}</c>. The bits in
    /// <see cref="Set"/> are switched on and those in <see cref="Clear"/> off on the client's copy of the character: the
    /// block stance (Game/Combat/BlockStance) and the knocked-out body (Game/Combat/DeadBodies, bit 7 State_Dead). The
    /// server always sends source 0.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.UpdateCharacterStateDelta, Direction.ToClient)]
    public sealed class PlayerUpdateUpdateCharacterStateDelta : ZoneMessage
    {
        public ulong Guid { get; set; }
        public ulong SourceGuid { get; set; }
        public ulong Set { get; set; }
        public ulong Clear { get; set; }
        public uint Time { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            SourceGuid = reader.ReadU64();
            Set = reader.ReadU64();
            Clear = reader.ReadU64();
            Time = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteU64(SourceGuid);
            writer.WriteU64(Set);
            writer.WriteU64(Clear);
            writer.WriteU32(Time);
        }
    }
}
