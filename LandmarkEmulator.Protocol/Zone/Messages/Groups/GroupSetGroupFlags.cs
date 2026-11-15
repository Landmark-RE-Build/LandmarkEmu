// GroupsBase 0x2B sub 7 (S→C): the party flags, applied or refused (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Groups.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketSetGroupFlags, 0x2B sub 7, S→C (0.695 handler FUN_142ded840) [P]. Layout: <c>{u32 mode, u32
    /// code, u8 flags}</c>. Mode 2 (<see cref="GroupAutoGroup.ModeApplied"/>) stores the flags in the client's current
    /// group record (+0x20); mode 3 (<see cref="GroupAutoGroup.ModeMessage"/>) shows the code's text (FUN_143c1c9b0):
    /// 0 Success ("…flags successfully set."), 1 ErrorFail, 2 ErrorBadPlayerGroup, 3 ErrorPlayerNotGroupOwner.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.SetGroupFlags, Direction.ToClient)]
    public sealed class GroupSetGroupFlags : ZoneMessage
    {
        /// <summary>Result codes of SetGroupFlags and SetGroupDescription: 0 success, 2 not in a party, 3 not the leader.</summary>
        public const uint Success = 0, BadPlayerGroup = 2, NotGroupOwner = 3;

        public uint Mode { get; set; }
        public uint Code { get; set; }
        public byte Flags { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Mode = reader.ReadU32();
            Code = reader.ReadU32();
            Flags = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Mode);
            writer.WriteU32(Code);
            writer.WriteU8(Flags);
        }
    }
}
