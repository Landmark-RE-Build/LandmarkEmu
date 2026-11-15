// TemplateBase 0xF0 sub 0x11 (S→C): the "You have learned a new Design" notice (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EnvironmentAddOwnershipResponse, 0xF0 sub 0x11, S→C [P] (0.695 reader FUN_143058780, handler FUN_143061f90: the
    /// notice only, Learned.Template). Layout: <c>{u64 design, u64 owner, bool, u64, str name}</c>; the server sends the
    /// bool true and the second u64 0 (Game/Construction/Templates.SendLearned).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.AddOwnershipResponse, Direction.ToClient)]
    public sealed class TemplateAddOwnershipResponse : ZoneMessage
    {
        public ulong Design { get; set; }
        public ulong Owner { get; set; }
        /// <summary>The bool after the owner (true) [?].</summary>
        public bool Unknown0 { get; set; } = true;
        /// <summary>The u64 before the name (0) [?].</summary>
        public ulong Unknown1 { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Design = reader.ReadU64();
            Owner = reader.ReadU64();
            Unknown0 = reader.ReadBool();
            Unknown1 = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Design);
            writer.WriteU64(Owner);
            writer.WriteBool(Unknown0);
            writer.WriteU64(Unknown1);
            writer.WriteStr(Name);
        }
    }
}
