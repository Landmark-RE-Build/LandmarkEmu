// GroupsBase 0x2B sub 0xE (S→C): the answer to "/party getpartyinfo" (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Groups.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketGetGroupInfo, 0x2B sub 0xE, S→C (0.695 handler FUN_142deba20, always a system message) [P].
    /// Layout: <c>{u32, u32 code}</c>; codes (FUN_143c1c850): 0 Success, 1 ErrorFail, 2 ErrorGroupNotFound,
    /// 3 ErrorGroupNotLookingForMore. <see cref="Unknown0"/> is sent as 0 (meaning open). (GroupPacketGetGroupInfoReply,
    /// sub 0x19, is read and dropped by the client: FUN_142debaf0.)
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.GetGroupInfo, Direction.ToClient)]
    public sealed class GroupGetGroupInfo : ZoneMessage
    {
        /// <summary>Result codes: 0 the player's own party, 2 not found.</summary>
        public const uint Success = 0, GroupNotFound = 2;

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
