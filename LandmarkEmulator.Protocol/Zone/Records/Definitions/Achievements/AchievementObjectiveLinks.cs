// AchievementObjectiveLinks.cs: the small per-objective records at the end of a goal definition: the item hints and
// the required-achievement links (rewrite step S2, the definition wire codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of a goal's item-hint map (AchievementData +0x22C0, HashListMap&lt;int, Array&lt;ObjectiveItemHint&gt;&gt;,
    /// reader 0.695 FUN_142c363d0): an objective id, then the items that satisfy it (array reader FUN_142c39f80: u32
    /// count, then the hints) [P]. Live: 786 records carry hints.
    /// </summary>
    public sealed class AchievementObjectiveItemHints : IZoneRecord
    {
        /// <summary>The objective id (the map key).</summary>
        public uint ObjectiveId { get; set; }
        /// <summary>The items that satisfy it.</summary>
        public List<AchievementItemHint> Hints { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            ObjectiveId = reader.ReadUInt();
            uint count = reader.ReadUInt();
            Hints = new List<AchievementItemHint>();
            for (uint i = 0; i < count; i++)
            {
                var hint = new AchievementItemHint();
                hint.Read(reader);
                Hints.Add(hint);
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(ObjectiveId);
            writer.Write((uint)Hints.Count);
            foreach (AchievementItemHint hint in Hints)
                hint.Write(writer);
        }
    }

    /// <summary>
    /// An item that satisfies an objective (the client's ObjectiveItemHint, 16 bytes, element reader 0.695
    /// FUN_142c23120): read by the Journal's objective-items column and the goal tracker's item requirement rows [P].
    /// </summary>
    public sealed class AchievementItemHint : IZoneRecord
    {
        /// <summary>+0x0 item definition id [P].</summary>
        public uint ItemDefinitionId { get; set; }
        /// <summary>+0x4 how many are needed [P].</summary>
        public uint Count { get; set; }
        /// <summary>+0x8 image set shown for it [P].</summary>
        public uint ImageSetId { get; set; }
        /// <summary>+0xC recipe id: when set, the hint lists that recipe's components [P]. Live: 0 on every hint.</summary>
        public uint RecipeId { get; set; }

        public void Read(GamePacketReader reader)
        {
            ItemDefinitionId = reader.ReadUInt();
            Count = reader.ReadUInt();
            ImageSetId = reader.ReadUInt();
            RecipeId = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(ItemDefinitionId);
            writer.Write(Count);
            writer.Write(ImageSetId);
            writer.Write(RecipeId);
        }
    }

    /// <summary>
    /// One entry of a goal's required-achievement map (AchievementData +0x22F0, HashListMap&lt;int,int&gt;, reader 0.695
    /// FUN_142c34f90: the first u32 is the key): the objective id and the achievement that objective stands for [P].
    /// Live: the meta goals, one entry per child goal.
    /// </summary>
    public sealed class AchievementRequirement : IZoneRecord
    {
        /// <summary>The objective id (the map key).</summary>
        public uint ObjectiveId { get; set; }
        /// <summary>The achievement that completes the objective.</summary>
        public uint AchievementId { get; set; }

        public void Read(GamePacketReader reader)
        {
            ObjectiveId = reader.ReadUInt();
            AchievementId = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(ObjectiveId);
            writer.Write(AchievementId);
        }
    }
}
