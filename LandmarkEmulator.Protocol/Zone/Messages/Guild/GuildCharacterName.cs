// GuildBase 0x83 record GuildCharacterName (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One entry of the names list several guild packets end with (FUN_142e48d10 / FUN_142ee7aa0) [P]: <c>{u64 guid, str
    /// name}</c>; the client fills its members' and invitations' names from it.
    /// </summary>
    public sealed class GuildCharacterName : IZoneRecord
    {
        /// <summary>The smallest entry on the wire.</summary>
        public const uint MinimumSize = 12;

        public ulong Guid { get; set; }
        public string Name { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
        }
    }
}
