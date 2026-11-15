// GuildBase 0x83 sub UpdateInvitation (S>C): GuildUpdateInvitation (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildUpdateInvitationPacket, 0x83 sub 0x17, S>C (0.589 reader FUN_142e46b40, 0.695 handler FUN_142ef4e00) [P]: the
    /// invitation, str inviter name, str invitee name (the texts' [*source*] / [*target*]), u32 state (client FUN_142e56100):
    /// 0 adds / updates the invitation and, for type 1 to the player, queues the GAQGuildInvite popup; 1 revoked (text 9405),
    /// 2 closed silently, 3 declined (9415 / 9407).
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.UpdateInvitation, Direction.ToClient)]
    public sealed class GuildUpdateInvitation : ZoneMessage
    {
        /// <summary>The states the servers send.</summary>
        public const uint StateOpen = 0, StateRevoked = 1, StateClosed = 2, StateDeclined = 3;

        public GuildInvitation Invitation { get; set; } = new();
        public string InviterName { get; set; } = "";
        public string InviteeName { get; set; } = "";
        public uint State { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Invitation = reader.ReadRecord<GuildInvitation>();
            InviterName = reader.ReadStr();
            InviteeName = reader.ReadStr();
            State = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Invitation);
            writer.WriteStr(InviterName);
            writer.WriteStr(InviteeName);
            writer.WriteU32(State);
        }
    }
}
