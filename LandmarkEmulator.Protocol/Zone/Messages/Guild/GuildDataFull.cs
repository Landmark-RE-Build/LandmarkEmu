// GuildBase 0x83 sub DataFull (S>C): GuildDataFull (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildDataFullPacket, 0x83 sub 0x12, S>C (0.695 reader FUN_142ee4820, handler FUN_142ef1be0) [P]: u32 n guilds
    /// (<see cref="GuildRecord"/>), then the names list. The handler empties the client's guild list first and adds the n guilds;
    /// the servers send it with none to a player in no guild (it only empties the list). The client applies it only when it is consumed exactly.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.DataFull, Direction.ToClient)]
    public sealed class GuildDataFull : ZoneMessage
    {
        public List<GuildRecord> Guilds { get; set; } = new();
        public List<GuildCharacterName> Names { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Guilds = reader.ReadRecords<GuildRecord>(GuildRecord.MinimumSize);
            Names = reader.ReadRecords<GuildCharacterName>(GuildCharacterName.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Guilds);
            writer.WriteRecords(Names);
        }
    }
}
