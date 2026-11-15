// PaletteBase 0xF5: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not list
// the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>The sub-opcodes of PaletteBase 0xF5 (u16), named after the client's palette packets.</summary>
    public static class PaletteSub
    {
        /// <summary>C→S Create: a new extra palette (not offered by the server; logged).</summary>
        public const uint Create = 1;
        /// <summary>C→S Delete: an extra palette removed (not offered by the server; logged).</summary>
        public const uint Delete = 2;
        /// <summary>C→S <see cref="PaletteAddEntry"/>.</summary>
        public const uint AddEntry = 3;
        /// <summary>C→S <see cref="PaletteDeleteEntry"/>.</summary>
        public const uint DeleteEntry = 4;
        /// <summary>S→C <see cref="PaletteUpdate"/>.</summary>
        public const uint Update = 5;
        /// <summary>C→S <see cref="PaletteSlotUpdates"/>.</summary>
        public const uint SlotUpdates = 7;
    }
}
