// AchievementRecord.cs: one goal ("achievement") definition record of AchievementBase (rewrite step S2, the definition
// wire codecs; docs/refactor-plan.md, "Static data"). The same layout as the message model Achievement, written here as
// a JSON-ready definition record with every field kept.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One goal record, the client's AchievementData. Reader 0.695 FUN_142c161b0 (0.589 FUN_142b7ca00, same code), used
    /// by AchievementBase 0x92 sub 2 (Add), sub 3 (Initialize, the captured list: <see cref="AchievementList"/>) and sub
    /// 0x0E (SecretComplete), and by the SendSelf achievement block. Properties ending in a hex number are AchievementData
    /// object offsets; the order below is the wire order. "Never read [P]" means only the reader, the copy, the
    /// constructor and the writer touch the offset in the 0.695 decompile.
    ///
    /// <para>Per-character fields: <see cref="TimeStarted"/>, <see cref="TimeFinished"/>, <see cref="Progress"/>, the
    /// objectives' status and count and the bundles' recipient are the captured character's; the server patches them
    /// per character when it sends the goals. The values here are the template's, kept so the dump round-trips.</para>
    ///
    /// <para>Live values: the AchievementInitialize capture (898 records). The defaults here are the values every
    /// captured record had where one value was common to all.</para>
    /// </summary>
    public sealed class AchievementRecord : IZoneRecord
    {
        /// <summary>+0x0 achievement id (the natural key; unique over the captured list).</summary>
        public uint Id { get; set; }
        /// <summary>
        /// +0x4 flags byte: bit 0x10 set = not active today (the Journal's active-today column) [P]; no other bit is read.
        /// Live: 0 on every record.
        /// </summary>
        public byte Flags { get; set; }
        /// <summary>+0x8 name (text id) [P].</summary>
        public uint NameId { get; set; }
        /// <summary>+0xC description (text id) [P].</summary>
        public uint DescriptionId { get; set; }
        /// <summary>+0x10 start time, Unix seconds (0 = not started) [P]. Per character.</summary>
        public ulong TimeStarted { get; set; }
        /// <summary>+0x18 completion time, Unix seconds (0 = not complete) [P]. Per character.</summary>
        public ulong TimeFinished { get; set; }
        /// <summary>+0x20 completion fraction [P]. Per character. Live: finite on every record.</summary>
        public float Progress { get; set; }
        /// <summary>+0x28 the goal's reward bundle (the Journal's rewards) [P].</summary>
        public AchievementRewardBundle Reward { get; set; } = new();
        /// <summary>+0x2168 the objectives (u32 count, then {u32 key, objective} each) [P].</summary>
        public List<AchievementObjective> Objectives { get; set; } = new();
        /// <summary>+0x2258 icon (first field of an icon block). Never read [P]. Live: 0 on every record.</summary>
        public uint IconId { get; set; }
        /// <summary>+0x225C the icon block's second field (a tint, by the block's layout [I]). Never read [P]. Live: 0.</summary>
        public uint IconTintId { get; set; }
        /// <summary>+0x2260 trophy id (a client table that is empty in 0.695) [P]. Live: 0.</summary>
        public uint TrophyId { get; set; }
        /// <summary>
        /// +0x2264 Luminary Score points for completing the goal (the client sums them over completed goals; also a
        /// Journal sort key) [P]. Live: 0, 5, 10, 15 or 20.
        /// </summary>
        public uint Points { get; set; }
        /// <summary>+0x2268 subcategory id (and through it the category and tab) [P].</summary>
        public uint SubcategoryId { get; set; }
        /// <summary>
        /// +0x226C signed byte (stored as an int). Never read [P]. Live: 2 on the two captured Daily goals, 0 elsewhere.
        /// </summary>
        public sbyte Unknown226C { get; set; }
        /// <summary>+0x2270 u32. Never read [P]. Live: 0.</summary>
        public uint Unknown2270 { get; set; }
        /// <summary>
        /// +0x2274: completing the goal also unlocks the Steam achievement named by its id [P]. Live: false on every
        /// record.
        /// </summary>
        public bool UnlocksSteamAchievement { get; set; }
        /// <summary>
        /// +0x2278 composite effect played on the local player when the goal completes [P]. Live: 0 on every record.
        /// </summary>
        public uint CompletionCompositeEffectId { get; set; }
        /// <summary>+0x227C quality id (its image is the card image; a Journal sort key and filter) [P].</summary>
        public uint QualityId { get; set; }
        /// <summary>+0x2280 visibility type; the client constructor's default is 4 [P]. Live: 4 on every record.</summary>
        public uint VisibilityType { get; set; } = 4;
        /// <summary>+0x2284 hint (text id): AchievementAdd files it in the client's hint table [P]. Live: 0.</summary>
        public uint HintTextId { get; set; }
        /// <summary>+0x2288 u32. Never read [P]. Live: 0.</summary>
        public uint Unknown2288 { get; set; }
        /// <summary>+0x228C u32. Never read [P]. Live: 0.</summary>
        public uint Unknown228C { get; set; }
        /// <summary>
        /// +0x2290 u32. Never read [P]. Live: on three goals of the first-steps chain it is the goal before it in that
        /// chain [I]; 0 elsewhere.
        /// </summary>
        public uint Unknown2290 { get; set; }
        /// <summary>+0x2294 the Journal card's foreground image [P].</summary>
        public uint ForegroundImageId { get; set; }
        /// <summary>+0x2298 the Journal card's background image [P].</summary>
        public uint BackgroundImageId { get; set; }
        /// <summary>+0x229C sort order in the Journal lists [P].</summary>
        public uint SortOrder { get; set; }
        /// <summary>+0x22A0 the goal can be watched after completion [P]. Live: true on 187 records.</summary>
        public bool CanWatchAfterCompletion { get; set; }
        /// <summary>+0x22A1 the goal starts collapsed when added to the watch list [P]. Live: false on every record.</summary>
        public bool TrackCollapsed { get; set; }
        /// <summary>+0x22A2 bool. Never read [P]. Live: true on four goals of the first-steps chain, false elsewhere.</summary>
        public bool Unknown22A2 { get; set; }
        /// <summary>
        /// +0x22A8 the dependency column's achievement ids (u32 count, then the ids) [P]. Live: 57 records have one
        /// entry, the goal tier before them.
        /// </summary>
        public List<uint> Dependencies { get; set; } = new();
        /// <summary>
        /// +0x22C0 per objective, the items that satisfy it (u32 count, then {u32 objective id, u32 count, 16-byte
        /// hints}) [P].
        /// </summary>
        public List<AchievementObjectiveItemHints> ObjectiveItemHints { get; set; } = new();
        /// <summary>
        /// +0x22F0 objective id → the achievement that objective stands for (u32 count, then {u32 objective id, u32
        /// achievement id}): the required-achievements column of meta goals [P].
        /// </summary>
        public List<AchievementRequirement> RequiredAchievements { get; set; } = new();
        /// <summary>
        /// +0x22A4 u32, read last. Never read [P]. Live: 1 on 811 records, 0 on 44, on most others the objective count.
        /// </summary>
        public uint Unknown22A4 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadUInt();
            Flags = reader.ReadByte();
            NameId = reader.ReadUInt();
            DescriptionId = reader.ReadUInt();
            TimeStarted = reader.ReadULong();
            TimeFinished = reader.ReadULong();
            Progress = reader.ReadSingle();

            Reward = new AchievementRewardBundle();
            Reward.Read(reader);

            uint objectives = reader.ReadUInt();
            Objectives = new List<AchievementObjective>();
            for (uint i = 0; i < objectives; i++)
            {
                var objective = new AchievementObjective();
                objective.Read(reader);
                Objectives.Add(objective);
            }

            IconId = reader.ReadUInt();
            IconTintId = reader.ReadUInt();
            TrophyId = reader.ReadUInt();
            Points = reader.ReadUInt();
            SubcategoryId = reader.ReadUInt();
            Unknown226C = (sbyte)reader.ReadByte();
            Unknown2270 = reader.ReadUInt();
            UnlocksSteamAchievement = reader.ReadBool();
            CompletionCompositeEffectId = reader.ReadUInt();
            QualityId = reader.ReadUInt();
            VisibilityType = reader.ReadUInt();
            HintTextId = reader.ReadUInt();
            Unknown2288 = reader.ReadUInt();
            Unknown228C = reader.ReadUInt();
            Unknown2290 = reader.ReadUInt();
            ForegroundImageId = reader.ReadUInt();
            BackgroundImageId = reader.ReadUInt();
            SortOrder = reader.ReadUInt();
            CanWatchAfterCompletion = reader.ReadBool();
            TrackCollapsed = reader.ReadBool();
            Unknown22A2 = reader.ReadBool();

            uint dependencies = reader.ReadUInt();
            Dependencies = new List<uint>();
            for (uint i = 0; i < dependencies; i++)
                Dependencies.Add(reader.ReadUInt());

            uint hinted = reader.ReadUInt();
            ObjectiveItemHints = new List<AchievementObjectiveItemHints>();
            for (uint i = 0; i < hinted; i++)
            {
                var hints = new AchievementObjectiveItemHints();
                hints.Read(reader);
                ObjectiveItemHints.Add(hints);
            }

            uint required = reader.ReadUInt();
            RequiredAchievements = new List<AchievementRequirement>();
            for (uint i = 0; i < required; i++)
            {
                var requirement = new AchievementRequirement();
                requirement.Read(reader);
                RequiredAchievements.Add(requirement);
            }

            Unknown22A4 = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Id);
            writer.Write(Flags);
            writer.Write(NameId);
            writer.Write(DescriptionId);
            writer.Write(TimeStarted);
            writer.Write(TimeFinished);
            writer.Write(Progress);

            Reward.Write(writer);

            writer.Write((uint)Objectives.Count);
            foreach (AchievementObjective objective in Objectives)
                objective.Write(writer);

            writer.Write(IconId);
            writer.Write(IconTintId);
            writer.Write(TrophyId);
            writer.Write(Points);
            writer.Write(SubcategoryId);
            writer.Write((byte)Unknown226C);
            writer.Write(Unknown2270);
            writer.Write(UnlocksSteamAchievement);
            writer.Write(CompletionCompositeEffectId);
            writer.Write(QualityId);
            writer.Write(VisibilityType);
            writer.Write(HintTextId);
            writer.Write(Unknown2288);
            writer.Write(Unknown228C);
            writer.Write(Unknown2290);
            writer.Write(ForegroundImageId);
            writer.Write(BackgroundImageId);
            writer.Write(SortOrder);
            writer.Write(CanWatchAfterCompletion);
            writer.Write(TrackCollapsed);
            writer.Write(Unknown22A2);

            writer.Write((uint)Dependencies.Count);
            foreach (uint dependency in Dependencies)
                writer.Write(dependency);

            writer.Write((uint)ObjectiveItemHints.Count);
            foreach (AchievementObjectiveItemHints hints in ObjectiveItemHints)
                hints.Write(writer);

            writer.Write((uint)RequiredAchievements.Count);
            foreach (AchievementRequirement requirement in RequiredAchievements)
                requirement.Write(writer);

            writer.Write(Unknown22A4);
        }
    }
}
