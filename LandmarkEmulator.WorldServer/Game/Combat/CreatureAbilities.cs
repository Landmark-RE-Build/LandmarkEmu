namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// The abilities of the creature props, including the rank 1 / 2 / 3 rows that are new in 0.695 (features audit #55a,
    /// trace/0695/agent-abilities.md §1).
    /// <para>
    /// <b>What the ranks are.</b> The 0.695 texts 577260-577337 ("Poison Blade 2", "Poison Blade 3" ... "Darkfire 3") are
    /// <b>creature</b> abilities, not player weapon abilities. Their rank-1 rows were renamed in 0.695 ("Slashing Blade" →
    /// "Slashing Blade 1", 572981; "Fireball" → "Fireball 1", 564156; trace/0695/text-new.tsv), and every rank-1 text sits
    /// in the creature text block 572869-573380 right after the name of the creature that uses it (572980 Barren Grunt,
    /// 572981 Slashing Blade 1, 572982 Blade Lunge). The fandom wiki's creature pages list them as the Combat Node's
    /// "perform Ability N" choices, e.g. Barren Grunt: "Ability 1: Slashing Blade 1, Ability 2: Slashing Blade 2,
    /// Ability 3: Slashing Blade 3, Ability 4: Blade Lunge" (design/wiki/pages/Barren Grunt.wiki; 25 pages with lists).
    /// No player item, stat or account flag selects a rank: the client has no code for them (functions-695.md §8), the
    /// Ability* tables hold no rows for them (AbilityLines / AbilityLineMembers / AbilityEx are stubs) and no item record
    /// names them. Ability data was server-side (AbilityDefinitions.txt is not shipped, trace/systems/abilities-combat.md),
    /// so the server picks the ability; the client only shows its name.
    /// </para>
    /// <para>
    /// <b>Where the client shows the name.</b> CombatSpam row 1 "Damage" (564566 "#Owns([*SourcePlayer*]) [*Ability*] hit
    /// YOU for [*Value*] damage."): the combat-spam builder FUN_142fe2840 fills [*Ability*] from a text id (its 5th
    /// argument's first u32, looked up with FUN_142d8b3e0). The damage path from the wire is PlayerUpdate
    /// CombatResourceEvent (0x26 sub 0x67, reader FUN_142c278c0): body {u64 source +0x18, u64 target +0x20, u64 +0x28,
    /// i32 delta +0x30, u32 type +0x34 (1 = health), u32 +0x38, u32 +0x3c, u32 +0x40, bool crit +0x44, u32 +0x48};
    /// the handler case in FUN_142c4b910's caller (part_0065 ~20821) passes a negative type-1 delta to FUN_14308e060 →
    /// FUN_14308de50 → FUN_142fe2240, whose disassembly stores its 4th argument — the wire u32 at <b>+0x40</b> — as the
    /// spam's ability text id and the damage as its value. So <see cref="Creatures"/> writes the ability's name there.
    /// </para>
    /// <para>
    /// <b>What is ours [I].</b> Which ability the AI uses on its own (rank 1, the ability that kept the 0.589 name), the
    /// damage of each rank (×1, ×1.25, ×1.5) and of the specials (×1.5), the shield block's length, and the creature
    /// lists marked T (text adjacency only, no wiki page): see <see cref="Sets"/>. Open leads: OPEN-LEADS L19 (live's
    /// ability data), agent-abilities.md §4.
    /// </para>
    /// </summary>
    public static class CreatureAbilities
    {
        /// <summary>What an ability does when a creature uses it.</summary>
        public enum Role
        {
            /// <summary>An ordinary attack (unranked: Skull Toss, Claw Slash ...), damage ×1.</summary>
            Attack,
            /// <summary>A creature's special attack (Blade Lunge, Piercing Spike, Inferno ...), damage <see cref="StrongFactor"/>.</summary>
            Strong,
            /// <summary>Rejuvenate (Barren Lightbringer): a heal for its side instead of an attack.</summary>
            Heal,
            /// <summary>A secondary ability that blocks with the shield against all damage (wiki: Barren Protector,
            /// Elite Barren Captain). No name text: the wiki gives only a description.</summary>
            Block,
            /// <summary>Grow-splode Dud (Fiery Fungus, 564884): the fungus goes off without harming anyone [I from the name].</summary>
            Fizzle
        }

        /// <summary>
        /// One ability: its 0.695 name text (rank 2 / 3 texts 577260-577337 exist only in 0.695), its rank (0 unranked)
        /// and role.
        /// </summary>
        public sealed record Ability(uint Name, int Rank, Role Role)
        {
            /// <summary>Damage multiplier [I]: ranks 1 / 2 / 3 ×1 / ×1.25 / ×1.5, specials ×1.5, others ×1.</summary>
            public float DamageFactor => Role == Role.Strong ? StrongFactor
                : Rank >= 2 ? 1f + RankStep * (Rank - 1) : Role is Role.Fizzle or Role.Block or Role.Heal ? 0f : 1f;
        }

        /// <summary>Each rank above 1 deals this much more [I].</summary>
        public const float RankStep = 0.25f;
        /// <summary>A special attack's damage [I].</summary>
        public const float StrongFactor = 1.5f;
        /// <summary>How long a shield block (<see cref="Role.Block"/>) makes the creature immune [I].</summary>
        public static readonly TimeSpan BlockTime = TimeSpan.FromSeconds(3);

        /// <summary>
        /// Creature name (the creature prop's name, PropDefs / item_names; as <see cref="Creatures"/> names story creatures)
        /// → its abilities in Combat Node order ("perform Ability 1" = index 0), looked up ignoring case: the kind
        /// <c>creature-ability-sets</c> (<see cref="Defs.CreatureAbilitySets"/>,
        /// data/definitions/combat/creature-ability-sets.json; until step S6 of the rework it was a table here), made into
        /// this lookup once per definition snapshot. The file's meta says where each list comes from: <b>W</b>, the
        /// creature's wiki page (order and count, names resolved to 0.695 text ids), or <b>T [I]</b>, the text adjacency
        /// of the rank-1 text and the creature's name text; each entry's note says which and names the abilities.
        /// </summary>
        public static IReadOnlyDictionary<string, Ability[]> Sets => DefinitionStore.Derived<IReadOnlyDictionary<string, Ability[]>>(
            "L9.CreatureAbilities.Sets", () => Defs.CreatureAbilitySets.InOrder.ToDictionary(s => s.Creature,
                s => s.Abilities.Select(a => new Ability(a.Name, a.Rank, Enum.Parse<Role>(a.Role))).ToArray(), StringComparer.OrdinalIgnoreCase));

        /// <summary>A creature's abilities by its name (null when the name has no known list).</summary>
        public static Ability[] Of(string creatureName)
            => creatureName != null && Sets.TryGetValue(creatureName.Trim(), out Ability[] set) ? set : null;

        /// <summary>
        /// The ability a creature uses on its own [I]: its rank-1 attack (the one whose text kept the 0.589 name), else its
        /// first attack; null when the name has no list (then no name is shown, as before).
        /// </summary>
        public static Ability Basic(string creatureName)
        {
            Ability[] set = Of(creatureName);
            return set?.FirstOrDefault(a => a.Rank == 1) ?? set?.FirstOrDefault(a => a.Role == Role.Attack);
        }

        /// <summary>A Combat Node's "perform Ability <paramref name="n"/>" (1-based) for this creature, or null.</summary>
        public static Ability Get(string creatureName, int n)
        {
            Ability[] set = Of(creatureName);
            return set != null && n >= 1 && n <= set.Length ? set[n - 1] : null;
        }
    }
}
