// WeaponCombat.Desperado.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// Desperado's Deadly Arsenal: attacks that hit for a client AbilityParameterDefinitions row, Dirty Fighting's wound and
// the shank hit after the dive.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- Desperado's Deadly Arsenal (rows and Dirty Fighting) ---------------------------------------------------

        /// <summary>Run n' Gun: "a 25 % chance to gain Dirty Fighting" on a landed shot (text 573170) [P].</summary>
        private const double DirtyFightingChance = 0.25;
        /// <summary>All or Nothin': the shank hit comes this long after the dive starts ("After you land") [I].</summary>
        private const int DiveLandingMs = 700;
        /// <summary>All or Nothin's landing shank: opponents in front within this reach and ±arc (degrees) [I].</summary>
        private const float ShankRange = 4f, ShankArc = 60f;

        private static Dictionary<uint, (uint Stat, float Factor, float Add)> parameterRows;

        /// <summary>
        /// A row of the client's AbilityParameterDefinitions.txt as the server reads it (step S10 of the rework: the
        /// typed client-table reader, columns by header name, invariant numbers). Lenient: a number that does not read is
        /// 0, as the positional reader before it made it; PARAM_3 is also read as text (<see cref="Param3Cell"/>), so a row
        /// too short for it is told apart and skipped, as that reader skipped one.
        /// </summary>
        [ClientTable("AbilityParameterDefinitions.txt", Lenient = true)]
        private sealed class AbilityParameterRow
        {
            public uint Id { get; set; }
            public string TypeName { get; set; }
            [ClientColumn("PARAM_1")]
            public float Param1 { get; set; }
            [ClientColumn("PARAM_2")]
            public float Param2 { get; set; }
            [ClientColumn("PARAM_3")]
            public float Param3 { get; set; }
            /// <summary>The PARAM_3 cell as text: null when the row ends before it.</summary>
            [ClientColumn("PARAM_3")]
            public string Param3Cell { get; set; }
        }

        /// <summary>The StatMultiplier rows of AbilityParameterDefinitions.txt by id: (stat, factor, add); a later row of
        /// the same id replaces an earlier one.</summary>
        private static Dictionary<uint, (uint Stat, float Factor, float Add)> LoadParameterRows()
        {
            var rows = new Dictionary<uint, (uint, float, float)>();
            foreach (AbilityParameterRow r in GameDataTables.Rows<AbilityParameterRow>())
                if (r.Param3Cell != null && r.TypeName == "StatMultiplier")
                    rows[r.Id] = ((uint)r.Param1, r.Param2, r.Param3);
            return rows;
        }

        /// <summary>
        /// The value of a client AbilityParameterDefinitions StatMultiplier row for this player: stat(PARAM_1) × PARAM_2 +
        /// PARAM_3 (ParameterCalculator FUN_1435079e0; GearStats) [P], with stat 10 (Damage) as the client holds it (the
        /// armour's 70 × factor, then buffs and consumables, Abilities.CalculatedStats), so the hit equals the number the
        /// attack's description shows; then the weapon's condition (half at 0 %, as every weapon hit) [I ours]. Rows of
        /// another type or stat give the base weapon damage.
        /// </summary>
        public static uint RowDamage(Player p, uint row)
        {
            parameterRows ??= LoadParameterRows();
            if (!parameterRows.TryGetValue(row, out var def) || def.Stat != GearStats.DamageStatId)
                return Abilities.WeaponDamageFor(p);
            uint stat = GearStats.DamageStatId;
            float damage = Buffs.Apply(p, stat, Consumables.Apply(p, stat, GearStats.DamageStat(p)));
            return (uint)Math.Max(1, Math.Round((damage * def.Factor + def.Add) * Abilities.WeaponCondition(p)));
        }

        /// <summary>
        /// Dirty Fighting's wound: the row's damage (after the attacker's states, as the hit) three times, one a second
        /// (texts 573171 / 573172: "3 times over the next 3 seconds") [P count; I timing from the first second].
        /// </summary>
        private static void Bleed(Swing s, ulong target, uint row)
        {
            Player p = s.Player;
            uint amount = Boosted(p, s.Kit, s.Power, RowDamage(p, row));
            for (int i = 1; i <= 3; i++)
                Later(1000 * i, () =>
                {
                    if (!p.Disconnected)
                        Creatures.StatusDamage(p, target, amount);
                });
        }

        /// <summary>
        /// All or Nothin' after the dive: "After you land everyone in front of you gets a taste of your shank" — row 708 on
        /// the opponents in front of where the player is now (the client moves the character), Dirty Fighting adding the
        /// row 709 wound when the dive started with it (text 573172) [P text; I reach, arc, timing].
        /// </summary>
        private static void DesperadoShank(Swing dive)
        {
            Player p = dive.Player;
            if (p.Disconnected || Health.IsDead(p))
                return;
            var shank = new Swing
            {
                Player = p, Kit = dive.Kit, Attack = dive.Attack, Power = true, Origin = p.Position, Forward = dive.Forward,
                Aim = p.Position, Damage = Boosted(p, dive.Kit, true, RowDamage(p, 708)), Strength = dive.Strength,
                Run = dive.Run, Primed = dive.Primed
            };
            foreach (ulong t in Creatures.InCone(p.ZoneId, p.Position, dive.Forward, ShankRange, ShankArc))
                Strike(shank, t, shank.Damage, h => { if (h.Swing.Primed) Bleed(h.Swing, h.Target, 709); });
        }
    }
}
