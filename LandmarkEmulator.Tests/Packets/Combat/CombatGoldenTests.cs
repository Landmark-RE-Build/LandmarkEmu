// CombatGoldenTests.cs: the request and send-site goldens of the Combat family (CombatBase 0x24, u16 sub, both
// directions), recorded on the code before the family got its models (rewrite Phase 4 lane L9, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Combat/</c>:
    /// <list type="bullet">
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the player is sent for each CombatBase request fed through the
    ///     receive path: AutoAttackTarget (sub 2 {u64}), AutoAttackOff (3 {}), SingleAttackTarget (4 {u64}), a sub 2 body
    ///     too short for its guid and one longer than it, an unhandled sub and an empty body (no sub). The server answers
    ///     none of them (<see cref="CombatHandler"/>).</item>
    ///   <item><c>World-LastDamage-HitConfirmed.hex</c>: LastDamageTime (sub 0x0D {u64 attacker}) sent to a player who
    ///     landed a hit, with their own guid (<see cref="Health.HitConfirmed"/>).</item>
    ///   <item><c>World-BossDisplay-&lt;On|Off&gt;.hex</c>: EnableBossDisplay (sub 0x0A {u64 entity, bool on}), the
    ///     creatures' boss bar (Game/Npc/Creatures.Network.cs, lane L10's site: pinned here for the model).</item>
    /// </list>
    /// </summary>
    public sealed class CombatGoldenTests
    {
        private const ulong Guid = 0x7D90_0101;
        private const ulong Other = 0x7D90_0102;

        private static byte[] Packet(params byte[] subAndBody) => ZoneWire.Of(ZoneMessageOpcode.CombatBase, subAndBody);

        private static byte[] Sub(ushort sub, params byte[] body) => BitConverter.GetBytes(sub).Concat(body).ToArray();

        public static IEnumerable<object[]> Requests => new[]
        {
            "AttackTarget", "AttackOff", "SingleAttack", "AttackShort", "AttackLong", "Unknown", "Empty",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Fighter");
            byte[] target = BitConverter.GetBytes(Other);
            switch (name)
            {
                case "AttackTarget": FakeWorld.Feed(player, Packet(Sub(2, target))); break;
                case "AttackOff": FakeWorld.Feed(player, Packet(Sub(3))); break;
                case "SingleAttack": FakeWorld.Feed(player, Packet(Sub(4, target))); break;
                case "AttackShort": FakeWorld.FeedUnchecked(player, Packet(Sub(2, 1, 2, 3))); break;
                case "AttackLong": FakeWorld.FeedUnchecked(player, Packet(Sub(2, target.Concat(new byte[] { 9, 9, 9, 9 }).ToArray()))); break;
                case "Unknown": FakeWorld.FeedUnchecked(player, Packet(Sub(5, 1, 2, 3))); break;
                case "Empty": FakeWorld.FeedUnchecked(player, Packet()); break;
            }
            Golden.MatchPackets($"Packets/Combat/World-Request-{name}", FakeWorld.Drain(player),
                "CombatBase 0x24 fed through the receive path: auto-attack, attack off, single attack, short, long, unhandled, empty (CombatGoldenTests).");
        }

        [Fact]
        public void World_LastDamage_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Fighter");
            Health.HitConfirmed(player.Player);
            Golden.MatchPackets("Packets/Combat/World-LastDamage-HitConfirmed", FakeWorld.Drain(player),
                "Combat LastDamageTime 0x0D to the player who landed a hit, with their own guid (CombatGoldenTests).");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void World_BossDisplay_MatchesTheGolden(bool on)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Fighter");
            Private.Call(typeof(Creatures), "SendBossDisplay", player, Other, on);
            Golden.MatchPackets($"Packets/Combat/World-BossDisplay-{(on ? "On" : "Off")}", FakeWorld.Drain(player),
                "Combat EnableBossDisplay 0x0A as the creatures send it (Creatures.Network.cs; CombatGoldenTests).");
        }

        /// <summary>
        /// The model the creatures' boss bar moves to (Game/Npc/Creatures.Network.cs, lane L10's site) writes the packet the
        /// creatures send today (the same golden file).
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Model_BossDisplay_IsTheCreaturesPacket(bool on)
            => Golden.MatchPackets($"Packets/Combat/World-BossDisplay-{(on ? "On" : "Off")}",
                new[] { LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(new CombatEnableBossDisplay { Entity = Other, On = on }) },
                "Combat EnableBossDisplay 0x0A as the creatures send it (Creatures.Network.cs; CombatGoldenTests).");
    }
}
