// One entry of IgnoreBase 0x72's list (rewrite step W0.7; a record of this family only, so it lives next to its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One ignored character of <see cref="IgnoreList"/>: <c>{u64 guid, str name}</c>.</summary>
    public sealed class IgnoreListEntry : IZoneRecord
    {
        /// <summary>The smallest entry on the wire: the guid and an empty name.</summary>
        public const uint MinimumSize = 12;

        public ulong Guid { get; set; }
        public string Name { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
        }
    }
}
