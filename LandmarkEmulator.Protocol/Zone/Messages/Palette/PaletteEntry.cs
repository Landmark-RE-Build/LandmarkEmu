// One slot of a build palette, PaletteBase 0xF5 (rewrite Phase 4 lane L7; a record of this family only, so it lives
// next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One palette slot of <see cref="PaletteUpdate"/> (0.695 readers FUN_142b9bf70 / FUN_142b8c560) [P]. Layout:
    /// <c>{u32 slot key, u32 slot, u32 type, u64 value}</c>. The server sends the slot number as the key too
    /// (Game/Construction/Palettes.Send); type and value are what the client's AddEntry put there.
    /// </summary>
    public sealed class PaletteEntry : IZoneRecord
    {
        /// <summary>The fixed size of one entry (the list read's count check).</summary>
        public const uint MinimumSize = 20;

        public uint SlotKey { get; set; }
        public uint Slot { get; set; }
        public uint Type { get; set; }
        public ulong Value { get; set; }

        public void Read(GamePacketReader reader)
        {
            SlotKey = reader.ReadU32();
            Slot = reader.ReadU32();
            Type = reader.ReadU32();
            Value = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(SlotKey);
            writer.WriteU32(Slot);
            writer.WriteU32(Type);
            writer.WriteU64(Value);
        }
    }
}
