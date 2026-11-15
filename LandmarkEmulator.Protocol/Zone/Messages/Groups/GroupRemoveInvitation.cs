// GroupsBase 0x2B sub 0x17 (S→C): an invitation lapsed (rewrite Phase 4, lane L1a; the layout the world and the social
// service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketRemoveInvitation, 0x2B sub 0x17, S→C (0.695 reader FUN_142de4220, and the 0.589 client's; handler
    /// 0.589 FUN_142d4ea30) [P]. Layout: <c>{u32 code, GroupInviteRecord invite}</c>: only the code before the record
    /// (the reader takes the code at +0x18 and the record at +0x20). Until the 2026-10-17 wire audit the server wrote a
    /// type before the code, which broke the record's key: expired invite popups were never cleared. Codes
    /// (FUN_143b5f570): 3 "Your party invitation to [target] has expired." (the inviter), 4 "Your party invitation from
    /// [source] has expired." (the invitee, whose pending popup, matched by the key, is dropped).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.RemoveInvitation, Direction.ToClient)]
    public sealed class GroupRemoveInvitation : ZoneMessage
    {
        /// <summary>Codes: 3 to the inviter, 4 to the invitee.</summary>
        public const uint ExpiredTo = 3, ExpiredFrom = 4;

        public uint Code { get; set; }
        public GroupInviteRecord Invite { get; set; } = new();

        /// <summary>An expired invitation, keyed by the inviter.</summary>
        public static GroupRemoveInvitation Of(uint code, ulong inviterGuid, string inviterName, ulong inviteeGuid, string inviteeName) => new()
        {
            Code = code,
            Invite = GroupInviteRecord.Of(inviterGuid, inviterName, inviteeGuid, inviteeName),
        };

        public override void Read(GamePacketReader reader)
        {
            Code = reader.ReadU32();
            Invite = reader.ReadRecord<GroupInviteRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Code);
            writer.WriteRecord(Invite);
        }
    }
}
