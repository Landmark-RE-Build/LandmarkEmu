// PaletteBase 0xF5 sub 5 (S→C): the player's build palette (rewrite Phase 4 lane L7; the layout
// Game/Construction/Palettes.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PaletteUpdate, 0xF5 sub 5, S→C [P] (0.695 handler FUN_142e74800, reader FUN_142b8c490). Layout:
    /// <c>{str name, u64 palette id, u32 n × entry, bool read only, u32}</c> (<see cref="PaletteEntry"/>). The client
    /// keeps the palettes the server sends; in build mode the radial menu lists them while none is chosen (HUD palette id
    /// -1, FUN_143397410) and picking one selects it (FUN_143393b50). The read-only flag (palette +0x54) must be false
    /// for the client to send AddEntry / DeleteEntry for it (FUN_142f14850 / FUN_142f14a10 test it). The last u32 is
    /// always 0 [?]. Sent whole at zone-in and after every change (Game/Construction/Palettes.Send).
    /// </summary>
    [ZoneMessage(ZoneBase.Palette, PaletteSub.Update, Direction.ToClient)]
    public sealed class PaletteUpdate : ZoneMessage
    {
        public string Name { get; set; } = "";
        public ulong PaletteId { get; set; }
        public List<PaletteEntry> Entries { get; set; } = new();
        /// <summary>The client edits only a palette with this false (sent true until 2026-10-18, so edits were lost).</summary>
        public bool ReadOnly { get; set; }
        /// <summary>Always 0 [?].</summary>
        public uint Unknown1 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            PaletteId = reader.ReadU64();
            Entries = reader.ReadRecords<PaletteEntry>(PaletteEntry.MinimumSize);
            ReadOnly = reader.ReadBool();
            Unknown1 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteU64(PaletteId);
            writer.WriteRecords(Entries);
            writer.WriteBool(ReadOnly);
            writer.WriteU32(Unknown1);
        }
    }
}
