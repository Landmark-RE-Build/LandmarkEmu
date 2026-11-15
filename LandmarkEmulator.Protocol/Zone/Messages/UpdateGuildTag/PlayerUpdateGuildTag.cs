// UpdateGuildTag 0xDF (S→C, no sub): the guild tag under a character's name (rewrite Phase 4, lane L1b; the world's
// Game/Social/GuildTags.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdatePacketGuildTag, family 0xDF without a sub, S→C (0.695 reader FUN_142c4c0a0, handler FUN_142cdf330;
    /// and the 0.589 client's reader) [P]. Layout: <c>{u64 character, str tag}</c>. The client looks the character up by guid
    /// (unknown guids are ignored) and sets its nameplate's tag (entity +0x21a8, setter FUN_142ec2610); an empty tag
    /// clears it. Sent by the world to everyone on the character's landscape when its guild changes
    /// (Game/Social/GuildTags.Changed).
    /// </summary>
    [ZoneMessage(ZoneBase.UpdateGuildTag, Direction.ToClient)]
    public sealed class PlayerUpdateGuildTag : ZoneMessage
    {
        /// <summary>The character whose nameplate changes.</summary>
        public ulong Character { get; set; }

        /// <summary>The tag shown under its name ("" = none).</summary>
        public string Tag { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Character = reader.ReadU64();
            Tag = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Character);
            writer.WriteStr(Tag);
        }
    }
}
