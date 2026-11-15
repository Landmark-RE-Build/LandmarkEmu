namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    /// <summary>
    /// Props placed in the world (campfires, furniture, crafting stations). Kept in memory and streamed to the players
    /// near them by 64 m region, including players who arrive later (Props.Stream.cs, setting PropStreamRange).
    /// </summary>
    public static partial class Props
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// A prop in the world. An entity of the client's world (<see cref="IEntity"/>, <see cref="ISpawnable"/>; rewrite
        /// step P7): its guid, transient id and position are its spawn packet's, whose position is in the LOCAL frame (the
        /// spawn carries the zone origin, so the client places it in the player's own frame; checked by
        /// Rules/FixturesEntityTests). The interface members are explicit: the props system keeps using its own fields.
        /// </summary>
        public class PlacedProp : IEntity, ISpawnable
        {
            ulong IEntity.Guid => Spawn.Guid;
            uint IEntity.TransientId => Spawn.TransientId;
            uint IEntity.ZoneId => Zone;
            Vector3 IEntity.Position => new(Spawn.Position.X, Spawn.Position.Y, Spawn.Position.Z);
            EntityKind IEntity.Kind => EntityKind.Prop;
            /// <summary>The lightweight add a viewer is sent (the spawn packet itself).</summary>
            IWritable ISpawnable.BuildLightweight() => Spawn;
            /// <summary>The full upgrade the client asks for (as <see cref="SendFull"/> sends it).</summary>
            IWritable ISpawnable.BuildFull() => new PlayerUpdateLightweightToFullProp { TransientId = Spawn.TransientId };

            public PlayerUpdateAddLightweightProp Spawn { get; init; }
            public uint PropId { get; init; }
            public ulong OwnerGuid { get; init; }
            /// <summary>The landscape it stands on; only players there are sent it.</summary>
            public uint Zone { get; set; }
            /// <summary>False while its owner is still positioning it; only the owner sees it then.</summary>
            public bool Placed { get; set; }
            /// <summary>Spawned for its owner's placement; the session starts once the prop is full.</summary>
            public bool AwaitingPlacement { get; set; }
            /// <summary>The item definition that pays for this placement (0: the prop's recipe materials).</summary>
            public uint PaidByItem { get; set; }
            /// <summary>The inventory item (guid) being placed, when placing from the bag.</summary>
            public ulong PaidByItemGuid { get; set; }
            /// <summary>Placed for free (a site game's marker added from the game editor): costs nothing.</summary>
            public bool Free { get; set; }
            /// <summary>When its owner last moved it after placement; others are updated once it settles.</summary>
            public DateTime? MovedAt { get; set; }
            /// <summary>
            /// Who made that move (its owner, or a visitor with "Let's Decorate"): their own client moved it already, so the
            /// settled move (<see cref="Update"/>) skips only them.
            /// </summary>
            public ulong MovedBy { get; set; }
            /// <summary>The owner's own name for it (PropBase 0x19 SetPropName; PropDefs ALLOW_USER_RENAME).</summary>
            public string CustomName { get; set; } = "";
            /// <summary>Sign text (PropBase 0x13 UpdatePropText).</summary>
            public string Text { get; set; } = "";
            /// <summary>Switched off with PropBase 0x1A SetPropEnable: its light or effect is dark.</summary>
            public bool Disabled { get; set; }
            /// <summary>
            /// A placed prop picked up onto a player's cursor again (that player's guid; 0 = none): a second Starting
            /// Location placed on a site moves the site's existing one instead (<see cref="BeginReplacement"/>, TASKS 6.37).
            /// Cleared by that player's first Save.
            /// </summary>
            public ulong ReplacingBy { get; set; }
            /// <summary>
            /// A copy made by Duplicate (PropBase 0x0F): the original's guid until the copy is first placed, when it takes
            /// the original's window settings (<see cref="PropSettings.CopySettings"/>, TASKS 6.30); 0 otherwise.
            /// </summary>
            public ulong DuplicateOf { get; set; }
            /// <summary>The placement pack's group id this prop is a part of (Props.Movers); 0 = not a part.</summary>
            public ulong PackGroup { get; set; }
            /// <summary>The spawner prop that placed its pack (refunded when a part is picked up); 0 = not a part.</summary>
            public uint PackSpawner { get; set; }
            /// <summary>
            /// The 64 m regions it is streamed with (Props.Stream.cs): its own, or for a pack part every part's; null while
            /// it isn't streamed (still on its owner's cursor, stowed, gone).
            /// </summary>
            public long[] StreamRegions { get; internal set; }
        }

        /// <summary>
        /// A prop as a copy or a saved design keeps it (TemplateCommon::PropData on the wire): its definition, where it
        /// stands from the clipboard's grid point 0 (metres; Building.ClipboardGridZero: the copy grid's first point, one
        /// voxel below the selection's origin voxel on every axis), its turn (quaternion) and size, tint, name and sign text.
        /// <para>
        /// Copies and designs saved before 2026-11-01 measured the offset from the origin voxel itself (one voxel, 0.4 m, less
        /// on each axis); they are not migrated, as every account is being reset before release (2026-10-17): their props
        /// paste one voxel short of their voxels along every clipboard axis (on-grid at base + M·(q − 1): one voxel low and
        /// towards −x / −z unturned, one voxel towards + on each axis the turn flips; off-grid one voxel back along each
        /// turned clipboard axis).
        /// </para>
        /// </summary>
        public sealed record DesignProp(uint PropId, Vector3 Offset, Vector4 Rotation, Vector4 Scale, string Tint, string Name, string Text);

        /// <summary>The props whose text can be shown (Links "display the text"): Rustic Sign, Fjorden Books, Gold Scroll.</summary>
        private static readonly HashSet<uint> textProps = new()
        {
            StoryTools.RusticSignProp, StoryTools.FjordenBookOpenProp, StoryTools.FjordenBookClosedProp, StoryTools.GoldScrollProp
        };

        /// <summary>The formatting tags the 0.695 text editor produces (Flash htmlText after its tokenizeText).</summary>
        private static readonly HashSet<string> allowedTags = new(StringComparer.OrdinalIgnoreCase) { "P", "/P", "B", "/B", "I", "/I", "U", "/U", "/FONT" };

        private static readonly System.Text.RegularExpressions.Regex fontTag =
            new(@"^FONT COLOR=""#[0-9A-Fa-f]{6}""$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>
        /// Each player's open edit session of a placed prop (granted PropAccess): the prop and where it stood when the
        /// session opened, for the undo step its moves make (Building.RememberPropMove).
        /// </summary>
        private sealed class EditSession
        {
            public ulong Guid { get; init; }
            public Transform Start { get; init; }
        }

        private static readonly Dictionary<ulong, EditSession> editSessions = new();

        /// <summary>How long a moved prop must stay put before other players are sent its new place.</summary>
        private static readonly TimeSpan MoveSettle = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Sends settled prop moves to the other players streaming the prop (server tick), and runs the prop stream
        /// (Props.Stream.cs) and the moving platforms. A drag produces a Save every half second; relaying each would cost
        /// a despawn + spawn per step, so only the final position goes out.
        /// </summary>
        public static void Update()
        {
            UpdatePlatforms();
            StreamUpdate();
            UpdateMenuNames();
            List<PlacedProp> settled = null;
            DateTime now = GameClock.UtcNow;
            lock (sync)
                foreach (PlacedProp prop in props)
                    if (prop.MovedAt is DateTime moved && now - moved >= MoveSettle)
                    {
                        prop.MovedAt = null;
                        (settled ??= new()).Add(prop);
                    }
            if (settled == null)
                return;
            PlatformsRespawned(settled);
            // Only to the players streaming it (or now holding its new region; dropped for those who no longer do), the
            // mover's client excepted: it moved the prop itself. That is whoever saved the move (MovedBy), not always the
            // owner: when a visitor with "Let's Decorate" moved it, the owner's client was skipped and kept the prop where it
            // stood, while the visitor's got a needless remove + spawn (bughunt-build B4). A pack part's move can change where its pack is streamed,
            // so its mates are brought in line too (no respawn: they didn't move).
            var mates = new List<PlacedProp>();
            List<Player> online = PlayerManager.Snapshot();
            foreach (PlacedProp prop in settled)
            {
                Reconcile(prop, respawn: true, mover: online.FirstOrDefault(s => s.PlayerGuid == prop.MovedBy));
                if (prop.PackGroup != 0)
                    mates.AddRange(PackParts(prop.PackGroup).Where(m => m != prop && !settled.Contains(m) && !mates.Contains(m)));
            }
            foreach (PlacedProp mate in mates)
                Reconcile(mate, respawn: false);
        }

        private static readonly object sync = new();
        private static readonly List<PlacedProp> props = new();
        // Above item and character guids.
        private static long nextGuid = 0x2000000;

        /// <summary>
        /// Prop id → Models.txt id, read from the 0.695 prop definition list we hold (the 0.589 client has the prop
        /// table, PropDefs.txt, but not the models).
        /// </summary>
        private static Dictionary<uint, uint> propModels = new();

        /// <summary>
        /// Model shown for props placed by using an item (item definition id → Models.txt id).
        /// </summary>
        private static readonly Dictionary<uint, uint> itemModels = new()
        {
            [3894] = 2 // Cozy Campfire → Freeport stone-circle campfire
        };

        /// <summary>
        /// Takes the prop definitions of the <c>prop-base</c> set (the PropBase 0x0A list the zone-in sends, in its
        /// order): per prop its model file, prop id, internal name, name and model id.
        /// </summary>
        public static void LoadDefinitions(DefinitionSet<PropBaseEntry> props)
        {
            var models = new Dictionary<uint, uint>();
            var modelNames = new Dictionary<uint, string>();
            var effectInfo = new Dictionary<uint, (string, string)>();
            var internalNames = new Dictionary<uint, string>();
            foreach (PropBaseEntry entry in props.InOrder)
            {
                string modelName = entry.ModelFile;
                uint propId = entry.PropId;
                string internalName = entry.InternalName;
                string description = entry.Text;
                uint modelId = entry.ModelId;
                models.TryAdd(propId, modelId);
                modelNames.TryAdd(propId, modelName);
                effectInfo.TryAdd(propId, (modelName, description));
                internalNames.TryAdd(propId, internalName);
            }
            FixMissingModels(models, internalNames, modelNames);
            propModels = models;
            propInternalNames = internalNames;
            CraftingStations.Build(modelNames);
            PropEffects.Build(effectInfo);
            log.Info($"Loaded {models.Count} prop models.");
        }


        /// <summary>
        /// A row of the client's Models.txt as the server reads it (step S10 of the rework: the typed client-table reader,
        /// columns by header name). Lenient and nullable: a row whose id is not a number, or that is too short for the
        /// DESCRIPTION column, is told apart and skipped, as the positional reader before it skipped one.
        /// </summary>
        [ClientTable("Models.txt", Lenient = true)]
        private sealed class ModelRow
        {
            public uint? Id { get; set; }
            public string ModelFileName { get; set; }
            public string Description { get; set; }
        }

        /// <summary>
        /// The client's model ids, and the id of each model file name and of each description + ".adr" (the first row
        /// that names it; case-insensitive), from Models.txt (<see cref="FixMissingModels"/>).
        /// </summary>
        private static (HashSet<uint> Known, Dictionary<string, uint> ByName) ReadModels()
        {
            var known = new HashSet<uint>();
            var byName = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            foreach (ModelRow row in ClientRows<ModelRow>())
            {
                if (row.Description == null || row.Id is not uint id)
                    continue;
                known.Add(id);
                byName.TryAdd(row.ModelFileName ?? "", id);
                byName.TryAdd(row.Description + ".adr", id);
            }
            return (known, byName);
        }

        /// <summary>
        /// The prop dump was captured from a later client build: a few props name model ids this client's Models.txt
        /// doesn't have (the spawn points 1223 / 1367 / 1371 use 1739). The client then creates no entity for them at
        /// all (BaseClient::HandlePlayerUpdateAddLightweightProp FUN_142c44700 → FUN_142eebb10 fails): invisible, and
        /// the game editor's Go To can't find them. Such props get the model named like their internal name
        /// ("prop: internal: Theme_Widgets_RuleSetObjects01_SpawnLocation01 [Blue]" → model 1699), and props sharing
        /// the same missing id get the same replacement.
        /// </summary>
        private static void FixMissingModels(Dictionary<uint, uint> models, Dictionary<uint, string> internalNames,
            Dictionary<uint, string> modelFiles)
        {
            (HashSet<uint> known, Dictionary<string, uint> byName) = ReadModels();
            if (known.Count == 0)
                return;
            var replaced = new Dictionary<uint, uint>();
            var perProp = new Dictionary<uint, uint>();
            foreach (uint propId in models.Keys.ToList())
            {
                uint model = models[propId];
                if (known.Contains(model))
                    continue;
                string name = internalNames.TryGetValue(propId, out string n) ? n : "";
                int at = name.IndexOf("internal:", StringComparison.OrdinalIgnoreCase);
                name = (at >= 0 ? name[(at + 9)..] : name).Trim();
                name = name.Split(' ', '[')[0];
                if (name.Length > 0 && byName.TryGetValue(name + ".adr", out uint fix))
                    replaced.TryAdd(model, fix);
            }
            // Props whose dump name says nothing ("landmark_v2:"): their PropDefs name text ("[auto] Theme_Widgets_
            // DMWidgets_RandomNode01"). The Theme_Widgets_DMWidgets_* model rows (1666...) create no entity in this
            // build; the story widgets that work use Char_SimpleObject_RuleSetObjects01_DMWidgets_* (Dice 1657, Timer
            // 1659, Logic Filter 1655), so that variant is preferred; logic widgets with no model get the Logic Node.
            foreach (uint propId in models.Keys.ToList())
            {
                if (known.Contains(models[propId]) || replaced.ContainsKey(models[propId]))
                    continue;
                uint nameId = GameTables.PropDefs.GetEntry(propId)?.NameStringId ?? 0;
                string text = nameId != 0 ? Shared.GameTable.Text.TextManager.Instance.GetTextForId(nameId) ?? "" : "";
                text = text.Replace("[auto]", "").Trim().Split(' ', '[')[0];
                const string themeWidget = "Theme_Widgets_DMWidgets_", charWidget = "Char_SimpleObject_RuleSetObjects01_DMWidgets_";
                if (text.StartsWith(themeWidget) && byName.TryGetValue(charWidget + text[themeWidget.Length..] + ".adr", out uint widget))
                    perProp[propId] = widget;
                else if (text.Length > 0 && !text.StartsWith(themeWidget) && byName.TryGetValue(text + ".adr", out uint fix))
                    perProp[propId] = fix;
                else if ((modelFiles.TryGetValue(propId, out string file) && (file.Contains("DMWidgets") || file.Contains("Node")))
                    && byName.TryGetValue(charWidget + "LogicNode01.adr", out uint logic))
                    perProp[propId] = logic;
            }
            int fixedCount = 0, missing = 0;
            foreach (uint propId in models.Keys.ToList())
            {
                if (known.Contains(models[propId]))
                    continue;
                if (perProp.TryGetValue(propId, out uint own))
                {
                    models[propId] = own;
                    fixedCount++;
                }
                else if (replaced.TryGetValue(models[propId], out uint fix))
                {
                    models[propId] = fix;
                    fixedCount++;
                }
                else
                    missing++;
            }
            log.Info($"Prop models: {fixedCount} missing from this client replaced by name, {missing} still missing.");
        }

        /// <summary>The model a prop definition shows (0 when unknown): for creature spawners, the creature itself.</summary>
        private static Dictionary<uint, string> propInternalNames = new();

        /// <summary>
        /// The prop tint palette, PropBase 0x17 AvailableTintsReply (reader FUN_143481840) as a live server sent it:
        /// u8 sub, u64 player, bool success (false adds u32 error, u64), then tint groups {u32 count; each u32 key, u32
        /// id, u32 name id, u32, u32, set of tint ids (u32 count, u32 each)} and tint values {u32 count; each u32 key
        /// (art tint id), u32 art tint id, u32 name id, u32 sort order, u32 image set, string alias
        /// ("GlobalTint_OrchidBlue"), u32 alias hash}. One group, 59 tints (PropTintGroupMappings.txt). Made from the
        /// <c>prop-tint-groups</c> and <c>prop-tints</c> definitions (<see cref="Defs.PropTintPaletteBody"/>), read once with
        /// its model (<see cref="PropAvailableTintsReply"/>, the body after the sub).
        /// </summary>
        private static readonly Lazy<PropTintPalette> tintPalette = new(() =>
            ZoneMessage.TryRead(Defs.PropTintPaletteBody[1..], out PropAvailableTintsReply reply)
                ? reply.Palette
                : throw new InvalidDataException("The prop tint palette (Defs.PropTintPaletteBody) does not read."));

        /// <summary>The art tint id of a palette tint alias (PropData +0x80, looked up in the client's tint manager).</summary>
        private static readonly Lazy<Dictionary<string, uint>> tintIdByAlias = new(() =>
        {
            var map = new Dictionary<string, uint>();
            foreach (PropTintValue tint in tintPalette.Value.Tints)
                map[tint.Alias] = tint.ArtTintId;
            return map;
        });

        /// <summary>Tint aliases of the palette by their hash (the client's SetTintRequest sends only the hash).</summary>
        private static readonly Lazy<Dictionary<uint, string>> tintByHash = new(() =>
        {
            var map = new Dictionary<uint, string>();
            foreach (PropTintValue tint in tintPalette.Value.Tints)
                map[tint.AliasHash] = tint.Alias;
            return map;
        });
    }
}
