// AchievementObjective.cs: one objective of a goal definition, with its list key (rewrite step S2, the definition wire
// codecs; docs/refactor-plan.md, "Static data"). Read and written by AchievementRecord.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of a goal's objective list (HashList&lt;ObjectiveData&gt;, reader 0.695 FUN_142c35990): the u32 list key,
    /// then the client's ObjectiveData (reader 0.695 FUN_142c22ee0, 0.589 FUN_142b89710, same code; shared with quests).
    /// Properties ending in a hex number are ObjectiveData object offsets; the order below is the wire order.
    ///
    /// <para>Per-character fields: <see cref="Status"/> and <see cref="Count"/> are the captured character's progress;
    /// the server patches them per character when it sends the goals. The values here are the template's.</para>
    ///
    /// <para>Live values: the goal capture, 1,191 objectives.</para>
    /// </summary>
    public sealed class AchievementObjective : IZoneRecord
    {
        /// <summary>
        /// The list key the client files the objective under. Live: always equal to <see cref="ObjectiveId"/>; kept
        /// separately because the wire carries both.
        /// </summary>
        public uint Key { get; set; }
        /// <summary>+0x0 objective id.</summary>
        public uint ObjectiveId { get; set; }
        /// <summary>+0x4 name (text id) [P].</summary>
        public uint NameId { get; set; }
        /// <summary>+0x8 description (text id) [P].</summary>
        public uint DescriptionId { get; set; }
        /// <summary>+0x10 the objective's own reward bundle (the Journal's objective rewards) [P].</summary>
        public AchievementRewardBundle Reward { get; set; } = new();
        /// <summary>
        /// +0x2150 status: 0 not started, 1 active, 2 complete [P]. Per character (the template holds the captured
        /// character's state).
        /// </summary>
        public uint Status { get; set; }
        /// <summary>+0x2154 current count [P]. Per character.</summary>
        public uint Count { get; set; }
        /// <summary>+0x2158 required count [P].</summary>
        public uint Total { get; set; }
        /// <summary>+0x2170 sort order of the objective rows [P].</summary>
        public uint SortOrder { get; set; }
        /// <summary>+0x215C u32. Never read [P]. Live: 0 on every objective.</summary>
        public uint Unknown215C { get; set; }
        /// <summary>
        /// +0xC a third text id: the goal code never reads it; the quest objective code resolves it next to the name and
        /// description [P]. Live: set on the recipe tracker objectives and two others, 0 elsewhere: a hint line [I].
        /// </summary>
        public uint HintTextId { get; set; }
        /// <summary>
        /// +0x2160 event bar kind: 1, 2 or 5 make a bar, anything else none; only quest objectives use the event bar [P].
        /// Live: 0 on every goal objective.
        /// </summary>
        public uint EventBarType { get; set; }
        /// <summary>+0x2164 the event bar's label (text id) [P]. Live: 0.</summary>
        public uint EventBarLabelTextId { get; set; }
        /// <summary>+0x2168 a value the event bar is built with (its start value when the mode is 1) [P]. Live: 0.</summary>
        public uint EventBarValue { get; set; }
        /// <summary>+0x216C event bar mode: 1 = start from <see cref="EventBarValue"/> [P]. Live: 0.</summary>
        public uint EventBarMode { get; set; }
        /// <summary>+0x2178 flags byte: bit 0x80 picks the other set of status icons [P]. Live: 0.</summary>
        public byte Flags { get; set; }
        /// <summary>+0x2174 u32, read last. Never read [P]. Live: 1 on 1,043 objectives, 0 on 148.</summary>
        public uint Unknown2174 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            ObjectiveId = reader.ReadUInt();
            NameId = reader.ReadUInt();
            DescriptionId = reader.ReadUInt();
            Reward = new AchievementRewardBundle();
            Reward.Read(reader);
            Status = reader.ReadUInt();
            Count = reader.ReadUInt();
            Total = reader.ReadUInt();
            SortOrder = reader.ReadUInt();
            Unknown215C = reader.ReadUInt();
            HintTextId = reader.ReadUInt();
            EventBarType = reader.ReadUInt();
            EventBarLabelTextId = reader.ReadUInt();
            EventBarValue = reader.ReadUInt();
            EventBarMode = reader.ReadUInt();
            Flags = reader.ReadByte();
            Unknown2174 = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(ObjectiveId);
            writer.Write(NameId);
            writer.Write(DescriptionId);
            Reward.Write(writer);
            writer.Write(Status);
            writer.Write(Count);
            writer.Write(Total);
            writer.Write(SortOrder);
            writer.Write(Unknown215C);
            writer.Write(HintTextId);
            writer.Write(EventBarType);
            writer.Write(EventBarLabelTextId);
            writer.Write(EventBarValue);
            writer.Write(EventBarMode);
            writer.Write(Flags);
            writer.Write(Unknown2174);
        }
    }
}
