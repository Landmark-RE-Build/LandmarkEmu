// GuildBase 0x83 sub Data (S>C): GuildData (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildDataPacket, 0x83 sub 0x13, S>C (in the 0.695 client) [P]: one guild (<see cref="GuildRecord"/>), then the names list.
    /// It resets the client's guild, its rank definitions too, so the servers send the ranks after it
    /// (<see cref="GuildUpdateRank"/>). The client applies it only when it is consumed exactly.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Data, Direction.ToClient)]
    public sealed class GuildData : ZoneMessage
    {
        public GuildRecord Guild { get; set; } = new();
        public List<GuildCharacterName> Names { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Guild = reader.ReadRecord<GuildRecord>();
            Names = reader.ReadRecords<GuildCharacterName>(GuildCharacterName.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Guild);
            writer.WriteRecords(Names);
        }
    }
}
