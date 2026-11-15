// TemplateBase 0xF0 sub 0x1E (S→C): "Get Resources Now", what a design is missing in Lumen Station bundles (rewrite
// Phase 4 lane L7; the layout Game/Construction/DesignMaterials.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The materials offer, 0xF0 sub 0x1E, S→C [P] (0.695 reader FUN_143100050, handler FUN_14310c290 →
    /// Character.Templates.PointOfSale). Layout: <c>{u64 design, u32 n ≤ 100 × {u32 recipe, u32 crafts, u32 lumens,
    /// u32 item, u32 items crafted, u32 items needed, u32 image set, u32 name text}, u32 total lumens}</c>. The
    /// TemplateConfirmationWidget lists "Nx Name" and compares the total with the player's currencies
    /// (Game/Construction/DesignMaterials.SendOffer).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.MaterialsDataResponse, Direction.ToClient)]
    public sealed class TemplateMaterialsDataResponse : ZoneMessage
    {
        public ulong Design { get; set; }
        public List<TemplateMaterialsOffer> Rows { get; set; } = new();
        public uint TotalLumens { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Design = reader.ReadU64();
            Rows = reader.ReadRecords<TemplateMaterialsOffer>(TemplateMaterialsOffer.MinimumSize);
            TotalLumens = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Design);
            writer.WriteRecords(Rows);
            writer.WriteU32(TotalLumens);
        }
    }
}
