// PaletteBase 0xF5 sub 7 (C→S): the radial-menu positions of the client's palettes (rewrite Phase 4 lane L7; the
// server never read its body, Game/Construction/Palettes.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SlotUpdates, 0xF5 sub 7, C→S [P] (0.695 FUN_142e74ee0, sent after a <see cref="PaletteDeleteEntry"/>): the
    /// client re-packs its palettes (not their entries) into radial-menu positions, an array of PaletteIdToSlot. Each
    /// player has one server palette, so its position never changes: the server only logs the body, kept whole as
    /// <see cref="Tail"/> (its layout is not decoded [?]).
    /// </summary>
    [ZoneMessage(ZoneBase.Palette, PaletteSub.SlotUpdates, Direction.ToServer)]
    public sealed class PaletteSlotUpdates : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
