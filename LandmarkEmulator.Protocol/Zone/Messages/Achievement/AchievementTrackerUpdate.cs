// AchievementBase 0x92 sub 0x0C (C→S): the player tracks or stops tracking goals (rewrite Phase 4 lane L4; the
// layout Game/Progression/Achievements.Tracker.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TrackerUpdate, 0x92 sub 0x0C, C→S (ObjectivesController.SetTrackingAchievement: the Journal's right-click / watch
    /// button and the crafting window's Watch button → 0.695 FUN_143605450 → FUN_142e33840, packet ctor FUN_142e2b8f0;
    /// reader FUN_142e28e60 with FUN_142e29d50 list, FUN_142e29c10 set) [P]. Layout: <c>{u32 n × {u32 id,
    /// AchievementData}, u32 n, n × u32 achievement, u32 removed}</c>: the record list is always empty from the client
    /// and is not read (<see cref="RecordCount"/>); removed 0 = now tracked, 1 = no longer tracked (any value but 0 is
    /// removed). The client has already changed its own set and watch list, so no reply is needed (its S2C TrackerUpdate
    /// handler FUN_142e33d00 would be a no-op for a goal it holds).
    /// <para>Lenient, as the server always read it: a body shorter than the three u32 sets
    /// <see cref="ZoneMessage.Truncated"/> (the server logs it); an id count the body cannot hold sets
    /// <see cref="ListTruncated"/> (the server ignores the request); bytes after the request are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.TrackerUpdate, Direction.ToServer)]
    public sealed class AchievementTrackerUpdate : ZoneMessage
    {
        /// <summary>The size of the shortest body: the record count, the id count and removed.</summary>
        public const int MinimumBody = 12;

        /// <summary>The record list's count; always 0 from the client (the records are never read).</summary>
        public uint RecordCount { get; set; }
        /// <summary>The goals the change is about.</summary>
        public List<uint> Achievements { get; set; } = new();
        /// <summary>True: no longer tracked; false: now tracked.</summary>
        public bool Removed { get; set; }
        /// <summary>The id count is more than the body holds (nothing after it was read).</summary>
        public bool ListTruncated { get; private set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The list count the client sent, kept for <see cref="Write"/> when the list did not fit
        /// (<see cref="ListTruncated"/>).</summary>
        private uint sentCount;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < MinimumBody)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            RecordCount = reader.ReadU32();
            uint n = reader.ReadU32();
            sentCount = n;
            if (reader.BytesRemaining < 4L * n + 4)
            {
                ListTruncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Achievements = new List<uint>((int)n);
            for (uint i = 0; i < n; i++)
                Achievements.Add(reader.ReadU32());
            Removed = reader.ReadU32() != 0;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // The mirror of Read on a short body (docs/packets/recipe.md "Strict or lenient"): Truncated consumed only the
            // Tail, ListTruncated the two counts and then the Tail.
            if (Truncated)
            {
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU32(RecordCount);
            if (ListTruncated)
            {
                writer.WriteU32(sentCount);
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU32((uint)Achievements.Count);
            foreach (uint id in Achievements)
                writer.WriteU32(id);
            writer.WriteU32(Removed ? 1u : 0u);
            writer.WriteBytes(Tail);
        }
    }
}
