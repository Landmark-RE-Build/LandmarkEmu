// GroupsBase 0x2B sub 9 (S→C): the party description, applied or refused (rewrite Phase 4, lane L1a; the layout the
// world's Game/Social/Groups.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketSetGroupDescription, 0x2B sub 9, S→C (0.695 reader FUN_142de4320, handler FUN_142ded700, and the 0.589
    /// client's reader) [P]. Layout: <c>{u32 mode, u32 code, string description}</c>. Mode 2
    /// (<see cref="GroupAutoGroup.ModeApplied"/>) stores the text in the client's current group record (+0x28, a
    /// StringFixed&lt;128&gt;, so the server cuts it to 127 characters); mode 3 (<see cref="GroupAutoGroup.ModeMessage"/>)
    /// shows the code's text (FUN_143c1c990; the codes of <see cref="GroupSetGroupFlags"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.SetGroupDescription, Direction.ToClient)]
    public sealed class GroupSetGroupDescription : ZoneMessage
    {
        /// <summary>The longest description the client's group record holds.</summary>
        public const int MaxLength = 127;

        public uint Mode { get; set; }
        public uint Code { get; set; }
        public string Description { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Mode = reader.ReadU32();
            Code = reader.ReadU32();
            Description = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Mode);
            writer.WriteU32(Code);
            writer.WriteStr(Description);
        }
    }
}
