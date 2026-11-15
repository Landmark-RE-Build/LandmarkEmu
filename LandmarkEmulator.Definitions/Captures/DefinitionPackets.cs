// DefinitionPackets.cs: the packet bodies the server sends that are made of definitions, built from the definition
// kinds (rewrite step S3; docs/refactor-plan.md, "Static data"). The defs build verb and the tests use them now; the
// server's loaders switch to them in step S5.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Each method returns a body exactly as the server queues it today, the bytes that follow the opcode the zone
    /// codec writes (<see cref="ZoneOpcodeCodec.GetOpcodeBytes"/>): for CommandBase, AchievementBase and PropBase the
    /// body starts with the sub; the ReferenceData opcodes already hold theirs. The record codecs live in
    /// <c>LandmarkEmulator.Protocol</c> (Zone/Records/Definitions/); this class only puts each kind's entries (and
    /// envelope) into the packet's list.
    /// </summary>
    public static class DefinitionPackets
    {
        /// <summary>AchievementBase sub 3, AchievementInitialize (the goal list; the server's Achievements.InitializeSub).</summary>
        public const byte AchievementInitializeSub = 3;

        /// <summary>
        /// CommandBase 0x4B ItemDefinitions, the whole login list in one packet: u16 sub, then the
        /// <see cref="ItemDefinitionList"/> (u32 size, u32 count, entries). A record with a captured block in
        /// <paramref name="cache"/> goes out as that block, any other as a literal-only block.
        /// </summary>
        public static byte[] ItemDefinitions(IEnumerable<ItemDefinitionRecord> records, ItemDefinitionBlockCache cache)
        {
            var list = new ItemDefinitionList { Records = records.ToList(), Cache = cache };
            return GamePacketWriter.Build(w =>
            {
                w.Write((ushort)CommandSub.ItemDefinitions);
                list.Write(w);
            });
        }

        /// <summary>AchievementBase sub 3, AchievementInitialize: u8 sub, then the <see cref="AchievementList"/>.</summary>
        public static byte[] AchievementInitialize(IEnumerable<AchievementRecord> records)
        {
            var list = new AchievementList { Achievements = records.ToList() };
            return GamePacketWriter.Build(w =>
            {
                w.Write(AchievementInitializeSub);
                list.Write(w);
            });
        }

        /// <summary>PropBase 0x0A ListReply, the prop definition list: u8 sub, then the <see cref="PropBaseList"/>.</summary>
        public static byte[] PropBaseList(PropReplyEnvelope envelope, IEnumerable<PropBaseEntry> entries)
        {
            envelope ??= new PropReplyEnvelope();
            var list = new PropBaseList
            {
                PlayerGuid = envelope.PlayerGuid,
                Success = envelope.Success,
                ErrorCode = envelope.ErrorCode,
                Unknown28 = envelope.Unknown28,
                Entries = entries.ToList(),
            };
            return GamePacketWriter.Build(w =>
            {
                w.Write((byte)PropSub.ListReply);
                list.Write(w);
            });
        }

        /// <summary>
        /// PropBase 0x17 AvailableTintsReply, the prop tint palette: u8 sub, then the <see cref="PropTintPalette"/>,
        /// with the envelope's u64 (the captured one; the server writes the recipient's over it when it sends).
        /// </summary>
        public static byte[] PropTintPalette(PropReplyEnvelope envelope, IEnumerable<PropTintGroup> groups, IEnumerable<PropTintValue> tints)
        {
            envelope ??= new PropReplyEnvelope();
            var palette = new PropTintPalette
            {
                PlayerGuid = envelope.PlayerGuid,
                Success = envelope.Success,
                ErrorCode = envelope.ErrorCode,
                Unknown28 = envelope.Unknown28,
                Groups = groups.ToList(),
                Tints = tints.ToList(),
            };
            return GamePacketWriter.Build(w =>
            {
                w.Write((byte)PropSub.AvailableTintsReply);
                palette.Write(w);
            });
        }

        /// <summary>ReferenceData sub 2, the item categories: the <see cref="ItemCategoryList"/>'s three lists.</summary>
        public static byte[] ItemCategories(IEnumerable<ItemCategoryDefinition> categories, IEnumerable<ItemCategoryGroupDefinition> groups,
            IEnumerable<ItemCategoryGroupLink> links)
        {
            var list = new ItemCategoryList { Categories = categories.ToList(), Groups = groups.ToList(), GroupLinks = links.ToList() };
            return GamePacketWriter.Build(list.Write);
        }

        /// <summary>ReferenceData sub 1, the item classes: the <see cref="ItemClassList"/> (four zero bytes when empty).</summary>
        public static byte[] ItemClasses(IEnumerable<ItemClassDefinition> classes)
            => GamePacketWriter.Build(new ItemClassList { Classes = classes.ToList() }.Write);

        /// <summary>ReferenceData sub 3, the profile definitions: the one opaque <see cref="ProfileDefinitionsBody"/>.</summary>
        public static byte[] ProfileDefinitions(ProfileDefinitionsBody body) => GamePacketWriter.Build(body.Write);

        // ---- from definition sets -------------------------------------------------------------------------------

        /// <summary>The login list from the <c>items</c> set.</summary>
        public static byte[] ItemDefinitions(DefinitionSet<ItemDefinitionRecord> items, ItemDefinitionBlockCache cache) => ItemDefinitions(items.InOrder, cache);

        /// <summary>The goal list from the <c>achievements</c> set.</summary>
        public static byte[] AchievementInitialize(DefinitionSet<AchievementRecord> achievements) => AchievementInitialize(achievements.InOrder);

        /// <summary>The prop definition list from the <c>prop-base</c> set (its envelope included).</summary>
        public static byte[] PropBaseList(DefinitionSet<PropBaseEntry> props) => PropBaseList(props.GetEnvelope<PropReplyEnvelope>(), props.InOrder);

        /// <summary>The tint palette from the <c>prop-tint-groups</c> and <c>prop-tints</c> sets (the envelope is the tints').</summary>
        public static byte[] PropTintPalette(DefinitionSet<PropTintGroup> groups, DefinitionSet<PropTintValue> tints)
            => PropTintPalette(tints.GetEnvelope<PropReplyEnvelope>(), groups.InOrder, tints.InOrder);

        /// <summary>The item categories from their three sets.</summary>
        public static byte[] ItemCategories(DefinitionSet<ItemCategoryDefinition> categories, DefinitionSet<ItemCategoryGroupDefinition> groups,
            DefinitionSet<ItemCategoryGroupLink> links) => ItemCategories(categories.InOrder, groups.InOrder, links.InOrder);

        /// <summary>The profile definitions from the <c>profile-definitions</c> set (exactly one entry while the body is opaque).</summary>
        public static byte[] ProfileDefinitions(DefinitionSet<ProfileDefinitionsBody> profiles)
            => profiles.Count == 1 ? ProfileDefinitions(profiles.InOrder[0])
                : throw new DefinitionException($"Kind '{ProfileDefinitionsKind.Id}': the opaque profile body is one entry, not {profiles.Count}.");
    }
}
