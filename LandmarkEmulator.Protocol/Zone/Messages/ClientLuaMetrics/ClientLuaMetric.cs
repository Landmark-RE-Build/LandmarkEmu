// One counter of ClientLuaMetrics 0x8B (rewrite Phase 5 wave D1, lane L12; a record of this family only, so it lives
// next to its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One Lua metric of <see cref="ClientLuaMetrics"/>: <c>{u32 key, str name, u32 value}</c> [P].</summary>
    public sealed class ClientLuaMetric : IZoneRecord
    {
        /// <summary>The smallest entry on the wire: the key, an empty name and the value.</summary>
        public const uint MinimumSize = 12;

        public uint Key { get; set; }
        public string Name { get; set; } = "";
        public uint Value { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadU32();
            Name = reader.ReadStr();
            Value = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Key);
            writer.WriteStr(Name);
            writer.WriteU32(Value);
        }
    }
}
