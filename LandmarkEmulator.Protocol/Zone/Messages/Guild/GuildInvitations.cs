// GuildBase 0x83 sub Invitations (S>C): GuildInvitations (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildInvitationsPacket, 0x83 sub 0x14, S>C (reader FUN_142ee5040, handler FUN_142ef25f0) [P]: u32 n invitations
    /// (<see cref="GuildInvitation"/>), then the names list the client fills each entry's names from. The handler empties the
    /// player's invitation list first, then queues the popup for each type-1 invitation to the player. Sent at world entry.
    /// The client applies it only when it is consumed exactly.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Invitations, Direction.ToClient)]
    public sealed class GuildInvitations : ZoneMessage
    {
        public List<GuildInvitation> Invitations { get; set; } = new();
        public List<GuildCharacterName> Names { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Invitations = reader.ReadRecords<GuildInvitation>(GuildInvitation.MinimumSize);
            Names = reader.ReadRecords<GuildCharacterName>(GuildCharacterName.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Invitations);
            writer.WriteRecords(Names);
        }
    }
}
