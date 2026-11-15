// TemplateBase 0xF0 sub 7 (S→C): the answer to a design delete (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The answer to DeleteTemplate, 0xF0 sub 7, S→C [P]. Layout: <c>{u64, u64 guid, bool ok, bool cannot delete}</c>:
    /// deleted, unknown (not ok), or a Starter Castle piece, which comes with the game and "cannot be deleted"
    /// (Game/Construction/Templates.Delete).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.DeleteResponse, Direction.ToClient)]
    public sealed class TemplateDeleteResponse : ZoneMessage
    {
        /// <summary>The u64 before the guid (0) [?].</summary>
        public ulong Unknown0 { get; set; }
        public ulong Guid { get; set; }
        public bool Ok { get; set; }
        public bool CannotDelete { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU64();
            Guid = reader.ReadU64();
            Ok = reader.ReadBool();
            CannotDelete = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Unknown0);
            writer.WriteU64(Guid);
            writer.WriteBool(Ok);
            writer.WriteBool(CannotDelete);
        }
    }
}
