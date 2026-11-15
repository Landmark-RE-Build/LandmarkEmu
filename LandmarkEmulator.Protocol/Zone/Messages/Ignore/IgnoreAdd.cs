// IgnoreBase 0x72 sub 2 (S→C): a character added to the ignore list (rewrite step W0.7, the second pilot family).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// IgnoreAddPacket, 0x72 sub 2, S→C (the 0.695 and 0.589 clients' readers) [P]. Layout:
    /// <c>{u64 guid, str name}</c>. The answer to an IgnoreRequest that adds (<see cref="CommandIgnoreRequest"/>); the
    /// client adds the row and prints its own IgnoreAdded line.
    /// </summary>
    [ZoneMessage(ZoneBase.Ignore, IgnoreSub.Add, Direction.ToClient)]
    public sealed class IgnoreAdd : ZoneMessage
    {
        public ulong Guid { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
        }
    }
}
