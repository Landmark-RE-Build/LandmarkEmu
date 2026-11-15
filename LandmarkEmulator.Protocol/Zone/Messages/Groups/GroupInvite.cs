// GroupsBase 0x2B sub 1 (S→C): an invitation popup or an inviter's result line (rewrite Phase 4, lane L1a; the layout
// the world and the social service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketInvite, 0x2B sub 1, S→C (0.589 reader FUN_142d45ad0, and the 0.695 client's; handler 0.589
    /// FUN_142d4da90) [P]. Layout: <c>{u32 type, u32 code, GroupInviteRecord invite}</c>. Type 1
    /// (<see cref="TypeIncoming"/>) shows the invited player the popup; any other type but 4 (the server sends 2,
    /// <see cref="TypeResult"/>) is a result line for the inviter with the client's own text for the code
    /// (FUN_143b5f4a0, UI.GroupPacketInvite*) and the invite's names as [*source*] / [*target*]. The popup's Accept /
    /// Decline answers with <see cref="GroupJoinRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Invite, Direction.ToClient)]
    public sealed class GroupInvite : ZoneMessage
    {
        /// <summary>Types: 1 an invitation for this player (the popup), 2 a result line for the inviter.</summary>
        public const uint TypeIncoming = 1, TypeResult = 2;

        /// <summary>
        /// Result codes (index into the client's table): 0 "[target] has been invited to your party.", 5 "... because it
        /// is full.", 9 "[target] was not found. Couldn't send party invitation.", 13 "[target] already has a pending party
        /// invitation.", 14 "[target] is already in a party.", 16 "[target] declined your party invitation."
        /// </summary>
        public const uint Success = 0, GroupFull = 5, BadInvitee = 9, AlreadyInvited = 13, AlreadyInGroup = 14, Declined = 16;

        public uint Type { get; set; }
        public uint Code { get; set; }
        public GroupInviteRecord Invite { get; set; } = new();

        /// <summary>The popup for an invited player (type 1, code 0).</summary>
        public static GroupInvite Invitation(ulong inviterGuid, string inviterName, ulong inviteeGuid, string inviteeName) => new()
        {
            Type = TypeIncoming,
            Invite = GroupInviteRecord.Of(inviterGuid, inviterName, inviteeGuid, inviteeName),
        };

        /// <summary>A result line for an inviter (type 2) with the invitee as [*target*].</summary>
        public static GroupInvite Result(uint code, ulong inviterGuid, string inviterName, ulong inviteeGuid, string inviteeName) => new()
        {
            Type = TypeResult,
            Code = code,
            Invite = GroupInviteRecord.Of(inviterGuid, inviterName, inviteeGuid, inviteeName),
        };

        public override void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            Code = reader.ReadU32();
            Invite = reader.ReadRecord<GroupInviteRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteU32(Code);
            writer.WriteRecord(Invite);
        }
    }
}
