// IgnoreBase 0x72 sub 1 (S→C): the whole ignore list (rewrite step W0.7, the second pilot family; the layout the world's
// Game/Social/Ignores.cs and the social service wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// IgnoreListPacket, 0x72 sub 1, S→C (built in the client's Ignore dispatcher) [P]. Layout:
    /// <c>{u32 n × {u64 guid, str name}}</c>. Sent on world entry; the client replaces its Blocked list with it (the list
    /// also feeds its requirement ClientRequirementIsOnIgnoreList).
    /// </summary>
    [ZoneMessage(ZoneBase.Ignore, IgnoreSub.List, Direction.ToClient)]
    public sealed class IgnoreList : ZoneMessage
    {
        public List<IgnoreListEntry> Entries { get; set; } = new();

        public override void Read(GamePacketReader reader) => Entries = reader.ReadRecords<IgnoreListEntry>(IgnoreListEntry.MinimumSize);

        public override void Write(GamePacketWriter writer) => writer.WriteRecords(Entries);
    }
}
