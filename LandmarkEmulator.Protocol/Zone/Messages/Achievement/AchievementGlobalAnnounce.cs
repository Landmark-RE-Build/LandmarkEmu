// AchievementBase 0x92 sub 0x0F (S→C): a capstone goal announced to everyone online (rewrite Phase 4 lane L4; the
// layout Game/Progression/Achievements wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GlobalAnnounce, 0x92 sub 0x0F, S→C [P] (0.589 reader FUN_142d8a7b0, printed by FUN_142d921c0). Layout:
    /// <c>{u32 achievement, u32 text, NameBlock name, u64 player}</c>: the client fills [*player*] of the text with the
    /// name and prints the line on the System channel in the announcement colour and as an on-screen message. The
    /// server sends the character's name as the first part (the last part and the name block's three u32 empty), for
    /// the goals whose reward is an announced title.
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.GlobalAnnounce, Direction.ToClient)]
    public sealed class AchievementGlobalAnnounce : ZoneMessage
    {
        public uint AchievementId { get; set; }
        public uint TextId { get; set; }
        public NameBlock Name { get; set; } = new();
        public ulong PlayerGuid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            AchievementId = reader.ReadU32();
            TextId = reader.ReadU32();
            Name = reader.ReadRecord<NameBlock>();
            PlayerGuid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(AchievementId);
            writer.WriteU32(TextId);
            writer.WriteRecord(Name);
            writer.WriteU64(PlayerGuid);
        }
    }
}
