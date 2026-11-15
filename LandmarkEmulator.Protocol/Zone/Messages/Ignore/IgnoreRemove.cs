// IgnoreBase 0x72 sub 3 (S→C): a character taken off the ignore list (rewrite step W0.7, the second pilot family).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// IgnoreRemovePacket, 0x72 sub 3, S→C (built in the client's Ignore dispatcher) [P]. Layout:
    /// <c>{u64 guid}</c>. The answer to an IgnoreRequest that stops ignoring (<see cref="CommandIgnoreRequest"/>); the
    /// client drops the row and prints its own IgnoreRemoved line.
    /// </summary>
    [ZoneMessage(ZoneBase.Ignore, IgnoreSub.Remove, Direction.ToClient)]
    public sealed class IgnoreRemove : ZoneMessage
    {
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader) => Guid = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Guid);
    }
}
