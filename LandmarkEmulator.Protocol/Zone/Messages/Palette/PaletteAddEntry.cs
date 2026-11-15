// PaletteBase 0xF5 sub 3 (C→S): a palette slot assigned (rewrite Phase 4 lane L7; the layout
// Game/Construction/Palettes.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AddEntry, 0xF5 sub 3, C→S [P]: RadialMenu.AssignPaletteSlot (0.695 FUN_14354aca0 → FUN_142e75cc0), sent only for
    /// a chosen palette with an id above 0 that is not read only. Layout: <c>{u64 palette, u32 slot, u32 type,
    /// u64 value}</c>. The server saves the slot when the palette is the player's and sends the palette again
    /// (Game/Construction/Palettes.SetSlot).
    /// <para>Lenient, as the server always read it: a body shorter than the 24 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server only logs it); bytes after the value are
    /// <see cref="Tail"/>, which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Palette, PaletteSub.AddEntry, Direction.ToServer)]
    public sealed class PaletteAddEntry : ZoneMessage
    {
        /// <summary>The whole entry's size: the server read it only when the body had all of it.</summary>
        private const uint Size = 24;

        public ulong Palette { get; set; }
        public uint Slot { get; set; }
        public uint Type { get; set; }
        public ulong Value { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Palette = reader.ReadU64();
                Slot = reader.ReadU32();
                Type = reader.ReadU32();
                Value = reader.ReadU64();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Palette);
                writer.WriteU32(Slot);
                writer.WriteU32(Type);
                writer.WriteU64(Value);
            }
            writer.WriteBytes(Tail);
        }
    }
}
