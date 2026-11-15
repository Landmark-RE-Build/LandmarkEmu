// One stat line of an Inventory 0x2D sub 0x12 ItemTooltipReply (rewrite Phase 4 lane L5).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One stat line of an <see cref="InventoryTooltipReply"/> (record +0xc0, FUN_142e78ba0) [P]. Layout:
    /// <c>{u32 stat, u32 name text, f32 value, f32, f32 base value}</c>. The stat line (FUN_143466d50) prints the name text
    /// and the value, in another colour when value != base. The server sends the value in all three floats.
    /// </summary>
    public sealed class InventoryTooltipStat : IZoneRecord
    {
        public uint Id { get; set; }
        public uint NameText { get; set; }
        public float Value { get; set; }
        /// <summary>The middle float (the server sends the value).</summary>
        public float Unknown0 { get; set; }
        public float BaseValue { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            NameText = reader.ReadU32();
            Value = reader.ReadF32();
            Unknown0 = reader.ReadF32();
            BaseValue = reader.ReadF32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(NameText);
            writer.WriteF32(Value);
            writer.WriteF32(Unknown0);
            writer.WriteF32(BaseValue);
        }
    }
}
