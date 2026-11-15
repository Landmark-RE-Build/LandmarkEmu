// GameScripting 0x111: one Link of ListBindingsResponse (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.SendLinks wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A Link (binding) between two placed props (binding reader FUN_142ea38d0: <see cref="MinimumSize"/> bytes a link).
    /// Layout: <c>{u64 id, u64 source, u32 event, u64 target, u32 action, u32, u32, u32[4], u32[4]}</c>. The last two
    /// are two fixed arrays of 4 × u32, not two list counts: with 2 × u32 there every list holding a link ran the
    /// client's reader past the end and the whole list was dropped (s2cprobe, 2026-10-12). The two u32 before them and
    /// the arrays are not known; the client's add request carries no values for them, and the server sends zeros.
    /// </summary>
    public sealed class ObjectScriptingBinding : IZoneRecord
    {
        public const uint MinimumSize = 72;

        public ulong Id { get; set; }
        public ulong Source { get; set; }
        public uint EventId { get; set; }
        public ulong Target { get; set; }
        public uint ActionId { get; set; }
        public uint Unknown28 { get; set; }
        public uint Unknown32 { get; set; }
        /// <summary>The two fixed arrays of 4 × u32 (8 values on the wire; the server sends zeros).</summary>
        public uint[] Values { get; set; } = new uint[8];

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            Source = reader.ReadU64();
            EventId = reader.ReadU32();
            Target = reader.ReadU64();
            ActionId = reader.ReadU32();
            Unknown28 = reader.ReadU32();
            Unknown32 = reader.ReadU32();
            Values = new uint[8];
            for (int i = 0; i < Values.Length; i++)
                Values[i] = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU64(Source);
            writer.WriteU32(EventId);
            writer.WriteU64(Target);
            writer.WriteU32(ActionId);
            writer.WriteU32(Unknown28);
            writer.WriteU32(Unknown32);
            foreach (uint v in Values)
                writer.WriteU32(v);
        }
    }
}
