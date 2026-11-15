// TemplateBase 0xF0 sub 2 (S→C): every design the player owns (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EnvironmentListResponse, 0xF0 sub 2, S→C [P]. Layout: <c>{u32 n × TemplateBasicData, u64}</c>: the player's
    /// designs and the Starter Castle pieces they have, sent on zone-in (and for a ClientListRequest); the client's
    /// Designs window shows only the designs these packets give it (Game/Construction/Templates.SendList).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.ListResponse, Direction.ToClient)]
    public sealed class TemplateListResponse : ZoneMessage
    {
        public List<TemplateBasicData> Designs { get; set; } = new();
        /// <summary>The u64 after the list (0) [?].</summary>
        public ulong Unknown0 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Designs = reader.ReadRecords<TemplateBasicData>(1);
            Unknown0 = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Designs);
            writer.WriteU64(Unknown0);
        }
    }
}
