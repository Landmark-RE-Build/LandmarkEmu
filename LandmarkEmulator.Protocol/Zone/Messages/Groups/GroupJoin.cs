// GroupsBase 0x2B sub 2 (S→C): the joiner's result line (rewrite Phase 4, lane L1a; the layout the world and the social
// service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketJoin, 0x2B sub 2, S→C (0.695 reader FUN_142de3e50, 0.589 FUN_142d45bf0; handler 0.589
    /// FUN_142d4df30) [P]. Layout: <c>{u32 type, u32 code, u32 response, GroupInviteRecord invite}</c>. The client always
    /// prints the code's text (FUN_143b5f4d0) with the inviter as [*source*]: 0 "You have joined the party.", 2 "Party
    /// invitation is no longer valid.", 13 "Could not join because the party is full." The server sends type 2 and
    /// response 1 (accepted) on success, else 0. One u32 too many before the record until the 2026-10-17 wire audit.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Join, Direction.ToClient)]
    public sealed class GroupJoin : ZoneMessage
    {
        /// <summary>Result codes: 0 joined, 2 the invitation is no longer valid, 13 the party is full.</summary>
        public const uint Success = 0, BadInvitation = 2, GroupFull = 13;

        public uint Type { get; set; }
        public uint Code { get; set; }
        public uint Response { get; set; }
        public GroupInviteRecord Invite { get; set; } = new();

        /// <summary>The joiner's result: type 2, response 1 on success; the inviter (null name = empty) as [*source*].</summary>
        public static GroupJoin Result(uint code, ulong inviterGuid, string inviterName, ulong joinerGuid, string joinerName) => new()
        {
            Type = GroupInvite.TypeResult,
            Code = code,
            Response = code == Success ? 1u : 0u,
            Invite = GroupInviteRecord.Of(inviterGuid, inviterName, joinerGuid, joinerName),
        };

        public override void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            Code = reader.ReadU32();
            Response = reader.ReadU32();
            Invite = reader.ReadRecord<GroupInviteRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteU32(Code);
            writer.WriteU32(Response);
            writer.WriteRecord(Invite);
        }
    }
}
