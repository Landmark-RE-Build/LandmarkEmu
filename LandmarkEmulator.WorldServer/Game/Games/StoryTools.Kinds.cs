// StoryTools.Kinds.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// What a placed prop can do in Links: its kind from the prop definition (by id, creature category or a word in its
// name), the events and actions one placed prop offers (Server Time Node listeners, IF-capable props, a Combat Node's
// abilities) and the spawner / Combat Node lookups.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        private static Kind ToggleKind(string name, uint on, uint off, uint either, uint doOn, uint doOff, uint doToggle,
            uint[] extraEvents = null, uint[] lockEvents = null, uint[] lockActions = null)
            => new()
            {
                Name = name,
                Toggle = true,
                Events = new[] { on, off, either }.Concat(extraEvents ?? Array.Empty<uint>()).Concat(lockEvents ?? Array.Empty<uint>()).ToArray(),
                Actions = new[] { doOn, doOff, doToggle }.Concat(lockActions ?? Array.Empty<uint>()).ToArray(),
                LockEvents = lockEvents ?? Array.Empty<uint>(),
                LockActions = lockActions ?? Array.Empty<uint>()
            };

        /// <summary>Counting Node / Scoreboard: count reaches max / 0, increases / decreases; +1, −1, set max, set 0.</summary>
        private static Kind CountingKind(string name) => new()
        {
            Name = name, Events = new uint[] { 557290, 565055, 577247, 577092 }, Actions = new uint[] { 577248, 577249, 577250, 577251 }
        };

        /// <summary>The Link kind of a prop definition, or null when it has no events or actions.</summary>
        public static Kind KindOf(uint propId)
        {
            lock (kindCache)
            {
                if (kindCache.TryGetValue(propId, out Kind cached))
                    return cached;
                Kind kind = kindsById.GetValueOrDefault(propId);
                if (kind == null && propId is >= PropEffects.FirstFireworksEmitter and <= PropEffects.LastFireworksEmitter)
                    kind = fireworksKind;
                if (kind == null && IsCreatureProp(propId))
                    kind = spawnerKind;
                if (kind == null)
                {
                    uint nameId = GameTables.PropDefs.GetEntry(propId)?.NameStringId ?? 0;
                    string name = nameId != 0 ? Shared.GameTable.Text.TextManager.Instance.GetTextForId(nameId) ?? "" : "";
                    if (name.StartsWith("Spawner:", StringComparison.OrdinalIgnoreCase) || name.Contains("[Spawner]")
                        || name.Contains("NPCSpawner"))
                        kind = spawnerKind;
                    else
                        kind = namedKinds.FirstOrDefault(k => name.Contains(k.Word, StringComparison.OrdinalIgnoreCase)).Kind;
                }
                kindCache[propId] = kind;
                return kind;
            }
        }

        /// <summary>PropCategory 98 "Creatures" (text 573378): the Prop Palette's creature tab.</summary>
        private const uint CreaturesCategory = 98;

        private static HashSet<uint> creatureProps;

        /// <summary>
        /// Is the prop a creature prop — one the palette files under 98 "Creatures" or one of its sub-categories
        /// (PropCategoryGroup 98 → 99 Monsters, 100 Barren, 101 Scalewind, 102 Highfall, 103 NovaTech, 104 Stoneskin, 106
        /// Ebonguard, 121 "Combat Hardware"; PropCategoryPropMap)? Their names carry no "Spawner:" (e.g. 2451 "Barren
        /// Flameblade", 2890 "Target Dummy", 1220 "Proximity Mine"; the prop dump describes them as "landmark_v2:
        /// spawner: ..."), yet they are the build-site creatures: "Proximity Mines are treated as creatures on your build
        /// site" (P5269), the Target Dummy is an "NPC" (P5275), and wiki "Creature Prop" gives every one the creature
        /// settings (Name, Reaction, Combat Tactics, respawn) and Links. 25 May 2016 (P5522): mines and dummies sit in a
        /// sub-category of "Creatures" — 121 "Combat Hardware" (2890, 1220, 2941 Highfall Catapult).
        /// </summary>
        private static bool IsCreatureProp(uint propId)
        {
            if (creatureProps == null)
            {
                var categories = new HashSet<uint> { CreaturesCategory };
                // The client's PropCategoryGroup.txt and PropCategoryPropMap.txt, read with the row types the store's
                // palette categories use (step S10, Definitions/ClientTables; lenient: an unreadable cell reads as 0).
                foreach (PropCategoryGroupRow r in GameDataTables.Rows<PropCategoryGroupRow>())
                    if (r.ParentPropCategoryId == CreaturesCategory)
                        categories.Add(r.PropCategoryId);
                creatureProps = GameDataTables.Rows<PropCategoryPropMapRow>().Where(r => categories.Contains(r.PropCategoryId))
                    .Select(r => r.PropNpcId).Where(p => p != 0).ToHashSet();
            }
            return creatureProps.Contains(propId);
        }

        private static Kind KindOfProp(ulong guid) => Props.Find(guid) is Props.PlacedProp prop ? KindOf(prop.PropId) : null;

        /// <summary>A placed prop's kind as a Link source: its story kind, else <see cref="clickOnlyKind"/>.</summary>
        private static Kind SourceKindOf(ulong guid)
            => Props.Find(guid) is Props.PlacedProp prop ? KindOf(prop.PropId) ?? clickOnlyKind : null;

        /// <summary>
        /// The events one placed prop offers (null when it has no kind). As its kind's, except a Server Time Node: only its
        /// first Amount of Listeners slots (row 101; storytools-695.md §4.7, wiki: "offered per listener"), so the link
        /// editor (0x0D / 0x0F) lists, and Add accepts, only the slots it has.
        /// </summary>
        /// <summary>
        /// The actions one placed prop offers: its kind's, plus "...Link this prop to the IF condition" (577628) on the
        /// props an IF Gate can test (the IF-capable rows' owners: counting nodes / scoreboards, Logic Filters, Respawn
        /// Points, creature spawners, control points; and on / off props, P6494 IF tests on doors and lights).
        /// </summary>
        private static uint[] ActionsOf(ulong guid)
        {
            Kind kind = KindOfProp(guid);
            if (kind == null)
                return null;
            uint[] actions = IfCapable(kind) && !kind.Actions.Contains(IfLinkTarget) ? kind.Actions.Append(IfLinkTarget).ToArray() : kind.Actions;
            // A Combat Node offers "perform Ability N" only once a creature is linked, one per ability it has (P6151). The
            // count comes from the linked spawner's creature kind, so the Links can be made in Edit Mode, before anything has
            // spawned, and agree with the node's "Ability N" settings rows (PropSettings, L19).
            if (kind.Name == "combat node" && CombatSpawnerOf(guid) is Props.PlacedProp spawner)
                actions = actions.Concat(CombatAbilityActions.Take(Creatures.StoryAbilityCount(spawner.PropId, SpawnerName(spawner.PropId))))
                    .ToArray();
            return actions;
        }

        /// <summary>A prop definition's name (PropDefs NAME_ID text; "" when none): a spawner's creature kind is found from it.</summary>
        private static string SpawnerName(uint propId)
        {
            uint nameId = GameTables.PropDefs.GetEntry(propId)?.NameStringId ?? 0;
            return nameId != 0 ? Shared.GameTable.Text.TextManager.Instance.GetTextForId(nameId) ?? "" : "";
        }

        /// <summary>
        /// The creature spawner a Combat Node is linked to: the target of the node's one "Choose the creature this node will
        /// control..." Link (577162; single binding), in Edit Mode as in Play Mode. Null when it has none (or the target is
        /// gone / not a spawner).
        /// </summary>
        private static Props.PlacedProp CombatSpawnerOf(ulong node)
        {
            foreach (WorldPropBindingModel link in LinksFrom(node, CombatChooseCreature))
                if (Props.Find(link.TargetId) is Props.PlacedProp p && KindOf(p.PropId) == spawnerKind)
                    return p;
            return null;
        }

        /// <summary>
        /// The abilities of a Combat Node's linked creature, as name text ids in "Ability N" order (0: the nameless shield
        /// block), from the linked spawner's creature kind (<see cref="Creatures.StoryAbilityNames"/>; works in Edit Mode).
        /// Empty when the node is linked to no spawner. Read by the node's settings window (PropSettings, L19).
        /// </summary>
        public static uint[] CombatAbilityNames(ulong node)
            => CombatSpawnerOf(node) is Props.PlacedProp spawner
                ? Creatures.StoryAbilityNames(spawner.PropId, SpawnerName(spawner.PropId))
                : Array.Empty<uint>();

        /// <summary>The live creature a Combat Node controls: its spawner through the node's one 577162 Link (null: none).</summary>
        private static ulong? CombatCreatureOf(ulong node)
        {
            Site site = SiteOf(node);
            if (site == null)
                return null;
            WorldPropBindingModel link = LinksFrom(node, CombatChooseCreature).FirstOrDefault(l => site.Props.ContainsKey(l.TargetId));
            return link != null && site.Props[link.TargetId].Creature is ulong c and not 0 ? c : null;
        }

        private static bool IfCapable(Kind kind)
            => kind.Toggle || kind == spawnerKind || kind.Name is "counting node" or "scoreboard" or "logic filter" or "respawn point"
                or "control point";

        private static uint[] EventsOf(ulong guid)
        {
            Kind kind = SourceKindOf(guid);
            if (kind == serverTimeKind)
                return kind.Events.Take(PropSettings.ServerTimeListeners(guid)).Append(ClickedEvent).ToArray();
            // P6432: every prop also offers the click event.
            return kind == null ? null : kind.Events.Contains(ClickedEvent) ? kind.Events : kind.Events.Append(ClickedEvent).ToArray();
        }
    }
}
