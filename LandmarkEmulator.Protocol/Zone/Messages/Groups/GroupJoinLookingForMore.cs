// GroupsBase 0x2B sub 0x10 (S→C): the answer to "/party lfmjoin" (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Groups.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketJoinLookingForMore, 0x2B sub 0x10, S→C (0.695 handler FUN_142dec540) [P]. Layout: <c>{u32, u32
    /// code}</c>; codes: 0 Success, 1 Fail, 2 AlreadyInGroup, 3 GroupNotFound, 4 WrongFaction. <see cref="Unknown0"/> is
    /// sent as 0 (meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.JoinLookingForMore, Direction.ToClient)]
    public sealed class GroupJoinLookingForMore : ZoneMessage
    {
        /// <summary>Result codes: 2 already in a party, 3 party not found.</summary>
        public const uint AlreadyInGroup = 2, GroupNotFound = 3;

        public uint Unknown0 { get; set; }
        public uint Code { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Code = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Code);
        }
    }
}
