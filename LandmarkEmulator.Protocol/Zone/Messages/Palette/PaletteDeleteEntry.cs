// PaletteBase 0xF5 sub 4 (C→S): a palette slot cleared (rewrite Phase 4 lane L7; the layout
// Game/Construction/Palettes.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DeleteEntry, 0xF5 sub 4, C→S [P]: RadialMenu.RemovePaletteSlot (0.695 FUN_142e75f10), followed by
    /// <see cref="PaletteSlotUpdates"/>. Layout: <c>{u64 palette, u32 slot}</c>. The server clears the slot when the
    /// palette is the player's and sends the palette again (Game/Construction/Palettes.ClearSlot).
    /// <para>Lenient, as the server always read it: a body shorter than the 12 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server only logs it); bytes after the slot are
    /// <see cref="Tail"/>, which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Palette, PaletteSub.DeleteEntry, Direction.ToServer)]
    public sealed class PaletteDeleteEntry : ZoneMessage
    {
        /// <summary>The whole request's size: the server read it only when the body had all of it.</summary>
        private const uint Size = 12;

        public ulong Palette { get; set; }
        public uint Slot { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Palette = reader.ReadU64();
                Slot = reader.ReadU32();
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
            }
            writer.WriteBytes(Tail);
        }
    }
}
