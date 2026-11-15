// GuildBase 0x83 sub Notification (S>C): GuildNotification (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildNotificationPacket, 0x83 sub 0x19, S>C (reader FUN_142e46710, handler FUN_142e54ae0) [P]: <c>{str guild, NameBlock
    /// player, u8 code}</c>; the client shows its own line for the code (table at 0x1451356d0): 0 general failure, 1 created, 2
    /// create failed, 3 name taken, 4 invited, 5 player not found, 7 player already in a guild, 8 already invited, 13 you are
    /// already in a guild, 14 cannot change the member to that rank.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Notification, Direction.ToClient)]
    public sealed class GuildNotification : ZoneMessage
    {
        public string Guild { get; set; } = "";
        /// <summary>The player the line names (first name).</summary>
        public NameBlock Player { get; set; } = new();
        public byte Code { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Guild = reader.ReadStr();
            Player = reader.ReadRecord<NameBlock>();
            Code = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Guild);
            writer.WriteRecord(Player);
            writer.WriteU8(Code);
        }
    }
}
