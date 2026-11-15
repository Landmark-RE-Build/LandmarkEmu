// The invitation record of the Groups family 0x2B (rewrite Phase 4, lane L1a; shared by the family's invite, join and
// remove-invitation packets, so it lives next to them).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// An invitation (0.589 reader FUN_142d3eb10; inside Invite 1 at +0x20, Join 2 at +0x28 and RemoveInvitation 0x17 at
    /// +0x20: 0.695 FUN_142de3e50 / FUN_142de4220 and the Invite reader) [P]: <c>{u32, u64 key, u32 raid flag, GroupPlayer
    /// inviter, GroupPlayer invitee, u32}</c>. The key is the inviter's guid (the client matches a pending popup by it);
    /// the raid flag is 0 (a popup with a raid flag set sends no answer). <see cref="Unknown0"/> / <see cref="Unknown1"/>
    /// are sent as 0 (meaning open, OPEN-LEADS).
    /// </summary>
    public sealed class GroupInviteRecord : IZoneRecord
    {
        public uint Unknown0 { get; set; }
        public ulong Key { get; set; }
        public uint Raid { get; set; }
        public GroupPlayer Inviter { get; set; } = new();
        public GroupPlayer Invitee { get; set; } = new();
        public uint Unknown1 { get; set; }

        /// <summary>The invitation both processes write: keyed by the inviter, both players of kind 1.</summary>
        public static GroupInviteRecord Of(ulong inviterGuid, string inviterName, ulong inviteeGuid, string inviteeName) => new()
        {
            Key = inviterGuid,
            Inviter = GroupPlayer.Of(inviterGuid, inviterName, 1),
            Invitee = GroupPlayer.Of(inviteeGuid, inviteeName, 1),
        };

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Key = reader.ReadU64();
            Raid = reader.ReadU32();
            Inviter = reader.ReadRecord<GroupPlayer>();
            Invitee = reader.ReadRecord<GroupPlayer>();
            Unknown1 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU64(Key);
            writer.WriteU32(Raid);
            writer.WriteRecord(Inviter);
            writer.WriteRecord(Invitee);
            writer.WriteU32(Unknown1);
        }
    }
}
