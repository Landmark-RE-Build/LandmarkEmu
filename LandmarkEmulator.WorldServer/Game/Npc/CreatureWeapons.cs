namespace LandmarkEmulator.WorldServer.Game.Npc
{
    /// <summary>
    /// Weapons in creatures' hands (OPEN-LEADS L95; FEATURES "Story Node" / "Creature spawners" weapon visuals;
    /// trace/0695/agent-assets.md §2). <b>A best guess, on by default</b> (user decision 2026-10-18: "if the creature
    /// weapon table can not be found just do the best guess"). Tags: [P] = from the 0.695 client's own data, [W] = the
    /// fandom wiki / forum / dev posts (design/wiki, design/forum), [I] = inferred (ours).
    /// <para>
    /// <b>How the client shows one</b> [P]: EquipmentSetCharacterEquipmentSlot (0xCB, handler FUN_142e42da0) for a guid
    /// other than the player's own finds the entity through FUN_142cd1cb0 (the entity table full NPCs are in, L96), clears
    /// the slot (actor vtable +0x498), and when the attachment's model string is not empty creates / attaches it
    /// (FUN_142ebd620, the same per-slot attach the full NPC data's attachment list +0x28 and players' equipment use); the
    /// slot must be above the invalid sentinel DAT_1455fe56c, and the item guid is only recorded where the entity has an
    /// equipment model (FUN_142ea49e0 returns at once without one: creatures). So the packet goes only to players that
    /// have the creature as a full entity (<see cref="Creatures.IsFullFor"/>), once after the full data and again when a
    /// story creature equips / sheathes; an empty model takes the weapon away. Slot 2 = EquipmentSlotDefinitions "Main
    /// Hand" (561007). Bow creatures also get a quiver on attach slot 11 with outer slot still 2 (Courage capture;
    /// agent-creature-quiver.md). Sword-and-shield creatures still show the sword only (no NPC shield packets in that
    /// session; Off Hand shields remain open).
    /// </para>
    /// <para>
    /// A weapon actor also sets its AnimationEnumerations on the holder's network, as for players (Wield_*.adr: hash
    /// −1452685539 WeaponIdle, −775574123 Class = AnimEnums "Class", 2090366532 Weapon), e.g. HorseBow Class 1011
    /// BowUser; the NPC attack selections (AnimationSelection 356-359) set Class 1 themselves, so the held actor mostly
    /// changes the idle pose (runtime check).
    /// </para>
    /// <para>
    /// <b>What live gave each creature is not fully in the client</b> (searched, agent-assets.md §2: the creature .adr
    /// files have empty EquipType / ChildAttachSlotsEx and no Wield_* reference; no table ties a creature, its model or
    /// its prop to a Wield_*.adr; the prop list has no attachment field). One Courage combat session
    /// (<c>5IewoKPQE2BqKg6Q</c>) gave live <c>Wield_*</c> actors by model id (NetworkCaptures/_research/combat-loot-probe/);
    /// the table calibrates shared type defaults from that [P capture] and keeps affinity/epic [W]/[I] guesses where
    /// capture did not contradict. Built from:
    /// <list type="number">
    /// <item><b>The weapon type [P]</b>: every creature prop's palette icon names it — ImageSetMappings → Images.txt of
    /// the prop's image set: "Barren_Sword_Fire", "Edbonguard_Daggers_Earth", "Scalewind_Bow_Water",
    /// "Lumerian_Blaster_Lightning", "Giant_Club_Earth", "Highfall_Swordshield_Shadow" ... (types Bow, Sword, Broadsword,
    /// Swordshield, Staff, Daggers, Blaster, Pulverizer, Club, and Nothing for the monsters, animals, giants, hounds and
    /// wisps); the dev post of 15 Mar 2016 (Domino, "Build Softly and Carry a Big Stick") says so: the icons show the
    /// creature's kind, weapon and damage type. The Barren skeleton's animation override set
    /// (AnimationOverrides.xml "Skeleton") replaces the Core Adventurer Sword1H attacks, so its swords are 1H [P].</item>
    /// <item><b>The actor [P capture] / [W] / [I]</b>, in this order: the Courage capture's preferred actor for that weapon
    /// type (HorseBow, Dwarf staff / 1H / 2H, DarkElf dagger, Ogre 2H, …); else the players' weapon of the creature's
    /// type and affinity (wiki "Creature Prop"; items.json affinities); else the art set of the creature's own armour
    /// (Qeynos for Highfall, DarkElf for Ebonguard, Colony for NovaTech, Ogre for Stoneskin); else a plain actor of that
    /// type. The tint is the item's own when it is a player weapon. Wiki pages that name a weapon are in the row's
    /// proof.</item>
    /// <item><b>Only attachable actors</b>: every model is a Wield_*.adr in the 0.695 packs with its .dme mesh
    /// (LandmarkEmulator.Tests checks the list). The kobold spear (Wield_Polearm_Combine_KoboldSpear_000_Spear_000.dme)
    /// has no .adr, so it cannot be attached. Creatures whose icon says Nothing get none.</item>
    /// </list>
    /// Rows are per creature prop (the v2 creature props players place, with their ruin-template twins
    /// landmark_ruin_npc_*); the ruin spawners ("Spawner: Ruins: Barren Melee" ..., the outposts' garrisons) take the row
    /// of the creature of their model and role (<see cref="RuinSpawners"/> [I]); any other creature of a listed model
    /// (dev "creature" kinds) takes its model's default (<see cref="ForModel"/>).
    /// </para>
    /// <para>On unless WorldServer.json <c>CreatureWeapons</c> (Docker CREATURE_WEAPONS) is false; dev "creatureweapon"
    /// attaches any Wield_*.adr to a creature for testing either way.</para>
    /// </summary>
    public static class CreatureWeapons
    {
        /// <summary>One weapon: the actor file, its tint alias ("" = the actor's own default) and why this one.</summary>
        public sealed record Weapon(string Model, string Tint, string Proof);

        /// <summary>
        /// One creature kind: its name (PropDefs text), its model (Models.txt id, the creature prop's model in the prop
        /// list), the creature props that make it (the v2 prop first, then its ruin-template twins) and its weapon.
        /// </summary>
        public sealed record Row(string Creature, uint Model, uint[] Props, Weapon Weapon);

        /// <summary>EquipmentSlotDefinitions 2 "Main Hand" (name 561007) [P].</summary>
        public const uint MainHandSlot = 2;
        /// <summary>EquipmentSlotDefinitions 11 "Off Hand" (name 561008) [P]: quiver attach key (+0x188) [P capture].</summary>
        public const uint OffHandSlot = 11;

        /// <summary>Halas quiver paired with every live NPC HorseBow (outer 2, attach 11) [P capture].</summary>
        private static readonly (string, string) PlainQuiver = ("Wield_Quiver_Halas_Halas_B_A3_000.adr", "");

        /// <summary>
        /// Every creature kind that holds a weapon: creature prop (and ruin twins) → weapon, with its proof, in the table's
        /// order: the definition kind creature-weapons (data/definitions/npc/creature-weapons.json,
        /// <see cref="Defs.CreatureWeaponRows"/>; until step S6 of the rework a table here, the named weapon actors and how
        /// the rows were built now in the file's notes and provenance), read once per definition snapshot. Creatures whose
        /// icon says Nothing are not listed (no weapon).
        /// </summary>
        public static IReadOnlyList<Row> Rows => DefinitionStore.Derived("L10.CreatureWeapons.Rows", () => Defs.CreatureWeaponRows.InOrder
            .Select(e => new Row(e.Creature, e.Model, new[] { e.Prop }.Concat(e.Twins).ToArray(), new Weapon(e.Weapon, e.Tint, e.Proof))).ToArray());

        /// <summary>
        /// The ruin spawners (PropCategory "Creatures" internal props the outposts' garrisons come from: "Spawner: Ruins:
        /// Barren Melee (100 Limit)" ...; no icon of their own) → the creature prop whose weapon they use: the creature of
        /// the spawner's own model whose icon fits the role in its name [I]. The definition kind ruin-spawner-weapons
        /// (data/definitions/npc/ruin-spawner-weapons.json, <see cref="Defs.RuinSpawnerWeapons"/>; until step S6 of the
        /// rework a table here, each stand-in's name now in the file's notes), in its order, read once per definition
        /// snapshot. NovaTech Hound and the Stoneskin giants (BOSS GIANTS) have none (their icons say Nothing).
        /// </summary>
        public static IReadOnlyList<(uint Spawner, string Name, uint Model, uint As)> RuinSpawners => DefinitionStore.Derived(
            "L10.CreatureWeapons.RuinSpawners", () => Defs.RuinSpawnerWeapons.InOrder.Select(e => (e.Spawner, e.Name, e.Model, e.As)).ToArray());

        /// <summary>
        /// The two lookups made from <see cref="Rows"/> and <see cref="RuinSpawners"/>, once per definition snapshot:
        /// creature prop (v2 prop, ruin twin or ruin spawner) → its weapon, and model → the weapon of a creature of that
        /// model with no prop of its own in the table (dev "creature" kinds, the world's kobolds): the model's ruin
        /// spawner's when it has one, else its first row's [I].
        /// </summary>
        private sealed record Lookups(Dictionary<uint, Weapon> ByProp, Dictionary<uint, Weapon> ByModel);

        private static Lookups lookups => DefinitionStore.Derived("L10.CreatureWeapons.lookups", MakeLookups);

        /// <summary>Creature prop (v2 prop, ruin twin or ruin spawner) → its weapon.</summary>
        private static Dictionary<uint, Weapon> byProp => lookups.ByProp;

        /// <summary>Model → the weapon of a creature of that model with no prop of its own in the table.</summary>
        private static Dictionary<uint, Weapon> byModel => lookups.ByModel;

        private static Lookups MakeLookups()
        {
            var byProp = new Dictionary<uint, Weapon>();
            var byModel = new Dictionary<uint, Weapon>();
            IReadOnlyList<Row> rows = Rows;
            foreach (Row row in rows)
                foreach (uint prop in row.Props)
                    if (!byProp.TryAdd(prop, row.Weapon))
                        throw new InvalidOperationException($"CreatureWeapons: prop {prop} is listed twice");
            foreach ((uint spawner, string name, uint model, uint @as) in RuinSpawners)
            {
                Row row = rows.FirstOrDefault(r => r.Props[0] == @as)
                    ?? throw new InvalidOperationException($"CreatureWeapons: ruin spawner {spawner} uses unknown prop {@as}");
                if (!byProp.TryAdd(spawner, row.Weapon with { Proof = $"[I] {name}: its model's {row.Creature} ({row.Weapon.Proof})" }))
                    throw new InvalidOperationException($"CreatureWeapons: prop {spawner} is listed twice");
                byModel.TryAdd(model, row.Weapon);
            }
            foreach (Row row in rows)
                byModel.TryAdd(row.Model, row.Weapon);
            return new Lookups(byProp, byModel);
        }

        /// <summary>The model defaults (<see cref="byModel"/>), for tests and the dev log.</summary>
        public static IReadOnlyDictionary<uint, Weapon> ModelDefaults => byModel;

        private static bool Enabled =>
            WorldConfig.Current?.CreatureWeapons ?? true;

        /// <summary>
        /// The table's weapon for a creature made by creature prop <paramref name="prop"/> (0 = none) of model
        /// <paramref name="model"/>, whatever the setting: the prop's row, else the model's default, else null.
        /// </summary>
        public static Weapon Lookup(uint prop, uint model)
            => prop != 0 && byProp.TryGetValue(prop, out Weapon w) ? w : byModel.TryGetValue(model, out w) ? w : null;

        /// <summary>The weapon a creature holds while the setting is on (<see cref="Lookup"/>), else null.</summary>
        public static Weapon For(uint prop, uint model) => Enabled ? Lookup(prop, model) : null;

        /// <summary>The weapon a creature of this model holds while the setting is on (its model's default), else null.</summary>
        public static Weapon ForModel(uint model) => For(0, model);

        /// <summary>True when the main-hand actor is a bow (gets a Halas quiver after it) [P capture].</summary>
        public static bool IsBow(Weapon weapon)
            => weapon?.Model != null
               && weapon.Model.Contains("Bow_", StringComparison.Ordinal)
               && !weapon.Model.Contains("Quiver", StringComparison.Ordinal);

        /// <summary>
        /// Slot packets for one creature: main hand (or emptied), then a quiver when the weapon is a bow, else an empty
        /// off-hand clear so a prior quiver does not linger. Live recipe (A): bow
        /// <c>{outer=2,att=2,bool=0}</c> then quiver <c>{outer=2,att=11,bool=1}</c>
        /// (trace/0695/agent-creature-quiver.md).
        /// </summary>
        public static IEnumerable<EquipmentSetCharacterEquipmentSlot> Messages(ulong creature, Weapon weapon)
        {
            yield return new EquipmentSetCharacterEquipmentSlot
            {
                CharacterGuid = creature,
                EquipSlotId = MainHandSlot,
                AttachmentSlot = MainHandSlot,
                ModelName = weapon?.Model ?? "",
                TintAlias = weapon?.Tint ?? "",
                ReplaceIfOccupied = false
            };
            if (IsBow(weapon))
            {
                yield return new EquipmentSetCharacterEquipmentSlot
                {
                    CharacterGuid = creature,
                    EquipSlotId = MainHandSlot,
                    AttachmentSlot = OffHandSlot,
                    ModelName = PlainQuiver.Item1,
                    TintAlias = string.IsNullOrEmpty(weapon.Tint) ? PlainQuiver.Item2 : weapon.Tint,
                    ReplaceIfOccupied = true
                };
            }
            else
            {
                // Clear attach slot 11 (outer 11): sheath / non-bow must not leave a quiver mesh behind.
                yield return new EquipmentSetCharacterEquipmentSlot
                {
                    CharacterGuid = creature,
                    EquipSlotId = OffHandSlot,
                    AttachmentSlot = OffHandSlot,
                    ModelName = "",
                    TintAlias = "",
                    ReplaceIfOccupied = true
                };
            }
        }

        /// <summary>First slot packet only (main hand); prefer <see cref="Messages"/> for full bow+quiver.</summary>
        public static EquipmentSetCharacterEquipmentSlot Message(ulong creature, Weapon weapon)
            => Messages(creature, weapon).First();
    }
}
