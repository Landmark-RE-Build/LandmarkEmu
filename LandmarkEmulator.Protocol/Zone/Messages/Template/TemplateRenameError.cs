// TemplateBase 0xF0 sub 0xB (S→C): a design rename refused (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The rename failure, 0xF0 sub 0xB, S→C [P]. Layout: <c>{u32 error, u64 guid}</c>; error 1 not found, 2 not the
    /// author, 3 immutable (a game design). A rename that works is answered with <see cref="TemplateUpdateResponse"/>
    /// instead (Game/Construction/Templates.Rename).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.RenameError, Direction.ToClient)]
    public sealed class TemplateRenameError : ZoneMessage
    {
        /// <summary>Not found (the server also sends it for a name it cannot use).</summary>
        public const uint NotFound = 1;
        /// <summary>A game design: its name cannot change.</summary>
        public const uint Immutable = 3;

        public uint Error { get; set; }
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Error = reader.ReadU32();
            Guid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Error);
            writer.WriteU64(Guid);
        }
    }
}
