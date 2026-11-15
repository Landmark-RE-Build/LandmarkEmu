// CapturedDumps.cs: the replayed packet dumps of definitions (Tests/Data/PacketDumps) and the two ways between them and
// the definition files: export (dump -> JSON) and build (JSON -> the dump's bytes). Rewrite step S3;
// docs/refactor-plan.md, "Static data". The parser's `defs` verbs and the tests call these.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// One packet dump the server replays today: its file name in the dump folder, the opcode it starts with (null for
    /// <c>PropTints.bin</c>, which holds the body only) and the body after it (see <see cref="DefinitionPackets"/>).
    /// </summary>
    public sealed record CapturedDump(string FileName, ZoneMessageOpcode? Opcode, string Message)
    {
        /// <summary>The bytes before the body: the opcode as the zone codec writes it (none when <see cref="Opcode"/> is null).</summary>
        public byte[] Header => Opcode == null ? Array.Empty<byte>() : ZoneOpcodeCodec.GetOpcodeBytes(Opcode);
    }

    /// <summary>
    /// The definition dumps, and export / build between them and a definitions folder.
    /// <list type="bullet">
    ///   <item><see cref="Export"/> reads the dumps, decodes every body with its codec (refusing one that does not write
    ///     back byte for byte), and gives the definition files: one JSON file per kind of each dump (the captured
    ///     list), <see cref="ItemBlockCacheFile.FileName"/> with the captured LZ4 blocks, and the server's own empty
    ///     item class list.</item>
    ///   <item><see cref="Build"/> loads a definitions folder and gives each dump's bytes: header, then the body made
    ///     from the kinds (every file of a kind, so a folder that also holds server-made items or goals gives the list
    ///     the server would send with them).</item>
    /// </list>
    /// For the dumps alone, <c>Build(Export(dumps)) == dumps</c> byte for byte (the tests prove it on the shipped dumps).
    /// </summary>
    public static class CapturedDumps
    {
        /// <summary>The item definition list (the live login list).</summary>
        public static readonly CapturedDump Items = new("44-CommandBase", ZoneMessageOpcode.CommandBase, "CommandBase 0x4B ItemDefinitions");

        /// <summary>The goal list.</summary>
        public static readonly CapturedDump Achievements = new("71-AchievementBase", ZoneMessageOpcode.AchievementBase, "AchievementBase sub 3 AchievementInitialize");

        /// <summary>The prop definition list.</summary>
        public static readonly CapturedDump PropBase = new("145-PropBase", ZoneMessageOpcode.PropBase, "PropBase 0x0A ListReply");

        /// <summary>The prop tint palette (the body only: the file starts with the sub).</summary>
        public static readonly CapturedDump PropTints = new("PropTints.bin", null, "PropBase 0x17 AvailableTintsReply");

        /// <summary>The item categories.</summary>
        public static readonly CapturedDump ItemCategories = new("39-ReferenceDataItemCategoryDefinitions",
            ZoneMessageOpcode.ReferenceDataItemCategoryDefinitions, "ReferenceData sub 2 ItemCategoryDefinitions");

        /// <summary>The profile definitions.</summary>
        public static readonly CapturedDump Profiles = new("41-ReferenceDataProfileDefinitions",
            ZoneMessageOpcode.ReferenceDataProfileDefinitions, "ReferenceData sub 3 ProfileDefinitions");

        /// <summary>
        /// The item class list. Not a dump: the server sends it from a literal (an empty list). <see cref="Build"/>
        /// writes it under this name in the dumps' form.
        /// </summary>
        public static readonly CapturedDump ItemClasses = new("ReferenceDataItemClassDefinitions",
            ZoneMessageOpcode.ReferenceDataItemClassDefinitions, "ReferenceData sub 1 ItemClassDefinitions");

        /// <summary>The dumps <see cref="Export"/> reads, in the order it reads them.</summary>
        public static readonly IReadOnlyList<CapturedDump> Dumps = new[] { Items, Achievements, PropBase, PropTints, ItemCategories, Profiles };

        /// <summary>What <see cref="Build"/> writes: the dumps, then the item class list.</summary>
        public static readonly IReadOnlyList<CapturedDump> Built = Dumps.Append(ItemClasses).ToArray();

        /// <summary>A file of the definitions folder: its path relative to the root ('/' separators) and its bytes.</summary>
        public sealed record OutputFile(string Path, byte[] Bytes);

        // ---- export ---------------------------------------------------------------------------------------------

        /// <summary>
        /// The definition files of the dumps in <paramref name="dumpsFolder"/> (every dump of <see cref="Dumps"/> must be
        /// there), in a fixed order. Nothing is written; the caller saves the files under the definitions root.
        /// </summary>
        public static List<OutputFile> Export(string dumpsFolder, DefinitionKinds kinds = null)
        {
            kinds ??= DefinitionKinds.Default;
            var files = new List<OutputFile>();

            (byte[] itemsBody, string itemsSource) = Body(dumpsFolder, Items, CommandSub.ItemDefinitions, subBytes: 2);
            ItemDefinitionList items = Decode<ItemDefinitionList>(itemsBody, Items);
            files.Add(Json(kinds, ItemsKind.Id, ItemsKind.CapturedFile, items.Records, itemsSource,
                $"{items.Records.Count} item definitions; fields not understood keep positional names (u7 ... u59, unknownNN);"
                + " text ids only (nameId, descriptionId), no client text",
                "The LZ4 blocks as captured are in captured.lz4.bin (keyed by the decompressed record), so an unchanged record"
                + " goes out byte for byte; an edited one goes out as a literal-only block."));
            files.Add(new OutputFile(ItemBlockCacheFile.FileName, ItemBlockCacheFile.Write(items.Records, items.Cache)));

            (byte[] goalsBody, string goalsSource) = Body(dumpsFolder, Achievements, DefinitionPackets.AchievementInitializeSub, subBytes: 1);
            AchievementList goals = Decode<AchievementList>(goalsBody, Achievements);
            files.Add(Json(kinds, AchievementsKind.Id, AchievementsKind.CapturedFile, goals.Achievements, goalsSource,
                $"{goals.Achievements.Count} goals; the per-character fields (start / finish time, progress, objective state)"
                + " are as captured, the server writes each character's values over them; text ids only, no client text",
                "The order is the wire order; the server's per-character offsets into the sent list follow it."));

            (byte[] propsBody, string propsSource) = Body(dumpsFolder, PropBase, PropSub.ListReply, subBytes: 1);
            PropBaseList props = Decode<PropBaseList>(propsBody, PropBase);
            files.Add(Json(kinds, PropBaseKind.Id, PropBaseKind.File, props.Entries, propsSource,
                $"{props.Entries.Count} prop definitions; strings as captured (model files and the live server's internal design names)",
                "The envelope is the reply header as captured; its u64 is apparently the capturing player's guid, and the"
                + " server sends it unchanged to every player (OPEN-LEADS L163).",
                Envelope(props.PlayerGuid, props.Success, props.ErrorCode, props.Unknown28)));

            (byte[] tintsBody, string tintsSource) = Body(dumpsFolder, PropTints, PropSub.AvailableTintsReply, subBytes: 1);
            PropTintPalette palette = Decode<PropTintPalette>(tintsBody, PropTints);
            files.Add(Json(kinds, PropTintGroupsKind.Id, PropTintGroupsKind.File, palette.Groups, tintsSource,
                $"{palette.Groups.Count} tint group(s), the palette's first list", "The palette's second list is prop-tints.json."));
            files.Add(Json(kinds, PropTintsKind.Id, PropTintsKind.File, palette.Tints, tintsSource,
                $"{palette.Tints.Count} tints, the palette's second list",
                "The envelope is the palette header as captured; the server writes the recipient's guid over its u64 when it"
                + " sends the palette (OPEN-LEADS L163).",
                Envelope(palette.PlayerGuid, palette.Success, palette.ErrorCode, palette.Unknown28)));

            (byte[] categoriesBody, string categoriesSource) = Body(dumpsFolder, ItemCategories, sub: null, subBytes: 0);
            ItemCategoryList categories = Decode<ItemCategoryList>(categoriesBody, ItemCategories);
            files.Add(Json(kinds, ItemCategoriesKind.Id, ItemCategoriesKind.File, categories.Categories, categoriesSource,
                $"{categories.Categories.Count} categories, the body's first list", "Groups and links: item-category-groups.json, item-category-group-links.json."));
            files.Add(Json(kinds, ItemCategoryGroupsKind.Id, ItemCategoryGroupsKind.File, categories.Groups, categoriesSource,
                $"{categories.Groups.Count} category groups, the body's second list", null));
            files.Add(Json(kinds, ItemCategoryGroupLinksKind.Id, ItemCategoryGroupLinksKind.File, categories.GroupLinks, categoriesSource,
                $"{categories.GroupLinks.Count} group-to-category links, the body's third list (one per category in the capture)", null));

            files.Add(Json(kinds, ItemClassesKind.Id, ItemClassesKind.File, new List<ItemClassDefinition>(),
                "the server's own login literal (ReferenceData sub 1, the four bytes 00 00 00 00: an empty list); not a capture",
                "an empty list, as the server sends it; whether live sent item classes is not known", null));

            (byte[] profilesBody, string profilesSource) = Body(dumpsFolder, Profiles, sub: null, subBytes: 0);
            ProfileDefinitionsBody profiles = Decode<ProfileDefinitionsBody>(profilesBody, Profiles);
            files.Add(Json(kinds, ProfileDefinitionsKind.Id, ProfileDefinitionsKind.File, new List<ProfileDefinitionsBody> { profiles }, profilesSource,
                $"{profiles.Count} profile records, kept as one opaque entry (rawRecords, {profiles.RawRecords.Length} bytes)",
                "The record layout is not traced yet (OPEN-LEADS); the entry is split into one entry per profile once it is."));
            return files;
        }

        /// <summary>A dump's body (after its header and sub) and the source line of its files; checks the header and sub.</summary>
        private static (byte[] Body, string Source) Body(string folder, CapturedDump dump, uint? sub, int subBytes)
        {
            string path = System.IO.Path.Combine(folder, dump.FileName);
            if (!File.Exists(path))
                throw new DefinitionException($"The dump {dump.FileName} is not in {folder}.");
            byte[] file = File.ReadAllBytes(path);
            byte[] header = dump.Header;
            byte[] expected = header.Concat(SubBytes(sub, subBytes)).ToArray();
            if (file.Length < expected.Length || !file.AsSpan(0, expected.Length).SequenceEqual(expected))
                throw new DefinitionException($"{dump.FileName}: it does not start with {Convert.ToHexString(expected)} ({dump.Message}).");
            string source = $"capture {dump.FileName} (LandmarkEmulator.Tests/Data/PacketDumps, a replay of the live server's packet), {dump.Message};"
                + $" {file.Length} bytes, sha256 {Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant()}";
            return (file.AsSpan(expected.Length).ToArray(), source);
        }

        private static byte[] SubBytes(uint? sub, int width) => sub is not uint value ? Array.Empty<byte>() : width switch
        {
            1 => new[] { (byte)value },
            2 => BitConverter.GetBytes((ushort)value),
            _ => throw new ArgumentOutOfRangeException(nameof(width)),
        };

        /// <summary>A body decoded with its codec; refuses leftover bytes and a body that does not write back the same.</summary>
        private static T Decode<T>(byte[] body, CapturedDump dump) where T : IZoneRecord, new()
        {
            var reader = new GamePacketReader(body);
            var record = new T();
            try
            {
                record.Read(reader);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or ArgumentException)
            {
                throw new DefinitionException($"{dump.FileName}: the body does not decode ({e.Message}).", e);
            }
            if (reader.BytesRemaining != 0)
                throw new DefinitionException($"{dump.FileName}: {reader.BytesRemaining} byte(s) left over after the body.");
            if (!GamePacketWriter.Build(record.Write).AsSpan().SequenceEqual(body))
                throw new DefinitionException($"{dump.FileName}: the codec does not write the body back byte for byte.");
            return record;
        }

        private static JsonElement Envelope(ulong playerGuid, bool success, uint errorCode, ulong unknown28)
            => DefinitionJson.EnvelopeOf(new PropReplyEnvelope { PlayerGuid = playerGuid, Success = success, ErrorCode = errorCode, Unknown28 = unknown28 });

        /// <summary>One exported definition file.</summary>
        private static OutputFile Json<T>(DefinitionKinds kinds, string kindId, string path, IReadOnlyList<T> entries, string source,
            string what, string notes, JsonElement envelope = default)
        {
            DefinitionKindInfo kind = kinds.Get(kindId);
            var file = new DefinitionFile
            {
                SchemaRef = DefinitionSchemas.ReferenceFrom(path, kindId),
                Kind = kindId,
                SchemaVersion = kind.Schema,
                Meta = new DefinitionMeta
                {
                    Source = source,
                    Provenance = $"[P] {what}. Every field as the codec reads it, in wire order (file order = wire order);"
                        + " the field meanings are the record's docs in LandmarkEmulator.Protocol (Zone/Records/Definitions/).",
                    Notes = "Written by the parser's `defs export`; regenerate it rather than edit it (a world's"
                        + " edits belong in its own definitions)." + (notes == null ? "" : " " + notes),
                },
                Envelope = envelope.ValueKind == JsonValueKind.Undefined ? DefinitionJson.EmptyObject : envelope,
                Entries = entries.Cast<object>().ToList(),
            };
            return new OutputFile(path, DefinitionJson.WriteFile(file, kind));
        }

        // ---- build ----------------------------------------------------------------------------------------------

        /// <summary>
        /// Each file of <see cref="Built"/> (name and bytes), made from the definitions folder <paramref name="source"/>
        /// reads and the captured LZ4 blocks of its <see cref="ItemBlockCacheFile.FileName"/> (none: every item goes out
        /// as a literal-only block).
        /// </summary>
        public static List<OutputFile> Build(FileDefinitionSource source)
        {
            ItemDefinitionBlockCache cache = ItemBlockCacheFile.ReadFrom(source.Root);
            Dictionary<Type, DefinitionSet> sets = source.LoadAll().ToDictionary(s => s.Kind.EntryType);
            DefinitionSet<T> Set<T>() where T : class => sets.TryGetValue(typeof(T), out DefinitionSet set) ? (DefinitionSet<T>)set
                : throw new DefinitionException($"No files of kind '{source.Kinds.Get<T>().Kind}' in {source.Description}.");
            var bodies = new List<(CapturedDump Dump, byte[] Body)>
            {
                (Items, DefinitionPackets.ItemDefinitions(Set<ItemDefinitionRecord>(), cache)),
                (Achievements, DefinitionPackets.AchievementInitialize(Set<AchievementRecord>())),
                (PropBase, DefinitionPackets.PropBaseList(Set<PropBaseEntry>())),
                (PropTints, DefinitionPackets.PropTintPalette(Set<PropTintGroup>(), Set<PropTintValue>())),
                (ItemCategories, DefinitionPackets.ItemCategories(Set<ItemCategoryDefinition>(), Set<ItemCategoryGroupDefinition>(), Set<ItemCategoryGroupLink>())),
                (Profiles, DefinitionPackets.ProfileDefinitions(Set<ProfileDefinitionsBody>())),
                (ItemClasses, DefinitionPackets.ItemClasses(Set<ItemClassDefinition>().InOrder)),
            };
            return bodies.Select(b => new OutputFile(b.Dump.FileName, b.Dump.Header.Concat(b.Body).ToArray())).ToList();
        }
    }
}
