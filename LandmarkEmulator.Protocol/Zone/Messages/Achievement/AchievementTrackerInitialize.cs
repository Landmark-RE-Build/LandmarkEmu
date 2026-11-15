// AchievementBase 0x92 sub 0x0B (S→C): the goals the Goals tracker shows at zone-in (rewrite Phase 4 lane L4; the
// layout Game/Progression/Achievements.Tracker wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TrackerInitialize, 0x92 sub 0x0B, S→C [P] (the client's sub table has no 0x0B; the owner row is the server's,
    /// tools/refactor/packet-owners.d/L4.tsv). Layout: <c>{u32 n, n × u32 achievement}</c>: the goals the Goals panel
    /// (watch list) shows, the client's tracked set (player +0x1e600). The server sends the goals the player chose to
    /// track (kept from <see cref="AchievementTrackerUpdate"/>), or else the first unfinished Getting Started goal
    /// (Game/Progression/Achievements.SendTracker), right after <see cref="AchievementInitialize"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.TrackerInitialize, Direction.ToClient)]
    public sealed class AchievementTrackerInitialize : ZoneMessage
    {
        /// <summary>The tracked goal ids, in the order sent.</summary>
        public List<uint> Achievements { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Achievements = reader.ReadList(r => r.ReadU32(), 4);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteList(Achievements, (w, id) => w.WriteU32(id));
        }
    }
}
