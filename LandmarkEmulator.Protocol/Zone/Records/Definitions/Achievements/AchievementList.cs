// AchievementList.cs: the goal definition list, the body of AchievementBase 0x92 sub 3 (AchievementInitialize) after
// the sub byte (rewrite step S2, the definition wire codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The goal list (0.695 reader of AchievementInitialize, 0.589 FUN_142d8bf90): a u32 count, then one
    /// <see cref="AchievementRecord"/> each, in wire order. The codec covers the body after the u8 sub (3); the opcode
    /// and the sub belong to the message model. The count is computed on Write.
    ///
    /// <para>The captured list (Tests/Data/PacketDumps/71-AchievementBase) holds 898 records with unique ids. Record order
    /// is meaningful (the server's per-character field offsets into the sent list follow it), so the list is never
    /// re-sorted.</para>
    /// </summary>
    public sealed class AchievementList : IZoneRecord
    {
        /// <summary>The goal records, in wire order.</summary>
        public List<AchievementRecord> Achievements { get; set; } = new();

        /// <summary>
        /// The list read from <paramref name="body"/>, an AchievementInitialize body after its sub byte (u32 count, the
        /// records); bytes after the last record are not read.
        /// </summary>
        public static AchievementList FromBytes(byte[] body)
        {
            var list = new AchievementList();
            list.Read(new GamePacketReader(body));
            return list;
        }

        public void Read(GamePacketReader reader)
        {
            uint count = reader.ReadUInt();
            Achievements = new List<AchievementRecord>();
            for (uint i = 0; i < count; i++)
            {
                var record = new AchievementRecord();
                record.Read(reader);
                Achievements.Add(record);
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write((uint)Achievements.Count);
            foreach (AchievementRecord record in Achievements)
                record.Write(writer);
        }
    }
}
