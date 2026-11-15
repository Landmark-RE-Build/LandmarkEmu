// PlayerUpdateCombatGoldenTests.cs: the send-site and request goldens of the PlayerUpdate 0x26 subs the Combat lane
// owns (PlayCompositeEffect 0xB, KnockedOut 0x39, Respawn 0x3B, StartRevive 0x42, StopRevive 0x43, ReadyToRevive 0x44,
// UpdateCharacterStateDelta 0x51), recorded on the code before those subs got their models (rewrite Phase 4 lane L9,
// commit A of the per-family recipe, docs/packets/recipe.md). The death and damage cases also pin the ClientUpdate
// 0x29 packets the same code sends (Hitpoints 1, RespawnLocations).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/PlayerUpdate/L9-*</c>:
    /// <list type="bullet">
    ///   <item><c>L9-World-Death-&lt;Victim|Viewer&gt;.hex</c>: a player killed by another (<see cref="Health.Damage"/>),
    ///     as the victim and as a player on the same landscape receive it.</item>
    ///   <item><c>L9-World-Hurt-&lt;case&gt;.hex</c>: damage that does not kill, and a heal (Hitpoints and Life).</item>
    ///   <item><c>L9-World-Revive-&lt;case&gt;.hex</c>: <see cref="Health.ReviveBy"/>: the start the players near the body
    ///     get, the ready the dead player gets once the channel is over, the stop when the revive breaks off.</item>
    ///   <item><c>L9-World-ReviveAnswer-&lt;case&gt;.hex</c>: the dead player's ReadyToReviveResponse 0x3D answered to
    ///     <see cref="Health"/> (accept, decline, a body without the accept byte, and an answer nobody asked for): what
    ///     the dead player, then the reviver, is sent; the typed entry <see cref="Health.ReadyToReviveResponse"/> (rewrite
    ///     Phase 5 wave D1, for lane L10's handler) given the model sends the same.</item>
    ///   <item><c>L9-World-Respawn-&lt;case&gt;.hex</c>: the death window's Respawn 0x3B fed through the receive path.</item>
    ///   <item><c>L9-World-Hit-&lt;case&gt;.hex</c>: PlayCompositeEffect 0xB from <see cref="HitEffects"/>.</item>
    ///   <item><c>L9-World-Body-&lt;case&gt;.hex</c>: UpdateCharacterStateDelta 0x51 of <see cref="DeadBodies"/>.</item>
    /// </list>
    /// </summary>
    public sealed class PlayerUpdateCombatGoldenTests
    {
        private const uint Zone = 933;   // a landscape no other test uses
        private const ulong Victim = 0x7D90_0601;
        private const ulong Killer = 0x7D90_0602;
        private const ulong Watcher = 0x7D90_0603;

        /// <summary>What the flat ground (height 0 everywhere, which the respawn site search reads) replaced while a test runs.</summary>
        private static Func<float, float, uint, float?> savedGround;

        private static WorldSession At(FakeWorld world, List<WorldSession> added, ulong guid, string name, float x)
        {
            if (added.Count == 0)
            {
                savedGround = TerrainHeights.TestGround;
                TerrainHeights.TestGround = (gx, gz, zone) => 0f;
            }
            WorldSession s = world.Session(guid, name);
            s.CharacterForTests.PositionX = x;
            s.CharacterForTests.ZoneId = Zone;
            s.Player.LoadingScreenDown = true;
            PlayerManager.PlayersForTests.Add(s.Player);
            added.Add(s);
            return s;
        }

        private static void Cleanup(List<WorldSession> added)
        {
            if (added.Count > 0)
                TerrainHeights.TestGround = savedGround;
            foreach (WorldSession s in added)
            {
                PlayerManager.PlayersForTests.Remove(s.Player);
                Health.Forget(s.Player);
                DeadBodies.Forget(s.Player);
            }
        }

        [Theory]
        [InlineData("Victim")]
        [InlineData("Viewer")]
        public void World_Death_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession victim = At(world, added, Victim, "Fallen", 0f);
                WorldSession killer = At(world, added, Killer, "Slayer", 5f);
                WorldSession viewer = At(world, added, Watcher, "Watcher", 20f);
                foreach (WorldSession s in added)
                    FakeWorld.Drain(s);
                Health.Damage(victim.Player, 100000, killer.Player);
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-Death-{name}", FakeWorld.Drain(name == "Victim" ? victim : viewer),
                    "A player killed by another (Health.Damage): KnockedOut 0x26/0x39, the state delta 0x26/0x51, the respawn list and Hitpoints (PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }

        [Theory]
        [InlineData("Damage")]
        [InlineData("Heal")]
        public void World_Hurt_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession player = At(world, added, Victim, "Hurt", 0f);
                At(world, added, Watcher, "Watcher", 10f);
                Health.Damage(player.Player, 300);
                if (name == "Heal")
                {
                    FakeWorld.Drain(player);
                    Health.Heal(player.Player, 100);
                }
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-Hurt-{name}", FakeWorld.Drain(player),
                    "ClientUpdate Hitpoints 0x29/1 and the Life resource for damage that does not kill and a heal (PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }

        public static IEnumerable<object[]> ReviveCases => new[]
        {
            "Start-Reviver", "Start-Viewer", "Ready-Dead", "Stop-Reviver",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(ReviveCases))]
        public void World_Revive_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession dead = At(world, added, Victim, "Fallen", 0f);
                WorldSession reviver = At(world, added, Killer, "Medic", 2f);
                WorldSession viewer = At(world, added, Watcher, "Watcher", 6f);
                WorldSession drained = name switch { "Start-Viewer" => viewer, "Ready-Dead" => dead, _ => reviver };
                // Timers the death and the revive start run on the test thread, inside Advance.
                Determinism.Inline(() =>
                {
                    Health.Damage(dead.Player, 100000);
                    foreach (WorldSession s in added)
                        FakeWorld.Drain(s);
                    Health.ReviveBy(reviver.Player, dead.Player);
                    if (name == "Ready-Dead" || name == "Stop-Reviver")
                    {
                        foreach (WorldSession s in added)
                            FakeWorld.Drain(s);
                        if (name == "Ready-Dead")
                            world.Advance(60000);
                        else
                            Health.Revive(dead.Player);
                        if (name == "Stop-Reviver")
                            FakeWorld.Drain(reviver);
                        Health.Update();
                    }
                });
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-Revive-{name}", FakeWorld.Drain(drained),
                    "StartRevive 0x26/0x42, ReadyToRevive 0x26/0x44 and StopRevive 0x26/0x43 of a revive (Health.ReviveBy; PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }

        public static IEnumerable<object[]> ReviveAnswerCases => new[] { "Accept", "Decline", "Empty", "NotAsked" }
            .Select(c => new object[] { c });

        /// <summary>
        /// The answer to ReadyToRevive given to <paramref name="answer"/> once the revive channel is over (or, for
        /// NotAsked, while it still runs); the body is {u8 accept, u64 own guid}.
        /// </summary>
        private static void ReviveAnswer(string name, Action<WorldSession, byte[]> answer)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession dead = At(world, added, Victim, "Fallen", 0f);
                WorldSession reviver = At(world, added, Killer, "Medic", 2f);
                Determinism.Inline(() =>
                {
                    Health.Damage(dead.Player, 100000);
                    Health.ReviveBy(reviver.Player, dead.Player);
                    if (name != "NotAsked")
                    {
                        world.Advance(60000);
                        Health.Update();
                    }
                    foreach (WorldSession s in added)
                        FakeWorld.Drain(s);
                    byte[] body = name switch
                    {
                        "Accept" => Wire.Write(w => { w.Write((byte)1); w.Write(Victim); }),
                        "Decline" => Wire.Write(w => { w.Write((byte)0); w.Write(Victim); }),
                        "NotAsked" => Wire.Write(w => { w.Write((byte)1); w.Write(Victim); }),
                        _ => Array.Empty<byte>(),
                    };
                    answer(dead, body);
                });
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-ReviveAnswer-{name}", FakeWorld.Drain(dead).Concat(FakeWorld.Drain(reviver)).ToList(),
                    "ReadyToReviveResponse 0x26/0x3D answered to Health: what the dead player, then the reviver, is sent (PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }

        /// <summary>The answer fed through the receive path (the model and lane L10's handler, then Health).</summary>
        [Theory]
        [MemberData(nameof(ReviveAnswerCases))]
        public void World_ReviveAnswer_MatchesTheGolden(string name)
            => ReviveAnswer(name, (dead, body) => FakeWorld.Feed(dead, ZoneWire.Of<PlayerUpdateReadyToReviveResponse>(body)));

        [Theory]
        [MemberData(nameof(ReviveAnswerCases))]
        public void Typed_ReviveAnswer_MatchesTheGolden(string name)
            => ReviveAnswer(name, (dead, body) => Health.ReadyToReviveResponse(dead.Player, new PlayerUpdateReadyToReviveResponse { Body = body }));

        public static IEnumerable<object[]> RespawnCases => new[] { "Here", "SafePoint", "Flee", "Unknown", "Empty", "Alive" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(RespawnCases))]
        public void World_Respawn_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession player = At(world, added, Victim, "Fallen", 0f);
                if (name != "Alive")
                    Health.Damage(player.Player, 100000);
                FakeWorld.Drain(player);
                byte[] body = name switch
                {
                    "Here" => Wire.Write(w => { w.Write(10u); w.Write(0u); w.Write(0u); }),
                    "SafePoint" => Wire.Write(w => { w.Write(11u); w.Write(0u); w.Write(0u); }),
                    "Flee" => Wire.Write(w => { w.Write(12u); w.Write(0u); w.Write(0u); }),
                    "Unknown" => Wire.Write(w => { w.Write(99u); w.Write(0u); w.Write(0u); }),
                    "Alive" => Wire.Write(w => { w.Write(11u); w.Write(0u); w.Write(0u); }),
                    _ => Array.Empty<byte>(),
                };
                FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.PlayerUpdateRespawnWire, body));
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-Respawn-{name}", FakeWorld.Drain(player),
                    "The death window's Respawn 0x26/0x3B fed through the receive path: revive here, safe point, flee, unknown type, empty body, alive (PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }

        public static IEnumerable<object[]> HitCases => new[] { "Melee", "Ranged", "On", "OnTimed", "At" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(HitCases))]
        public void World_Hit_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession attacker = At(world, added, Killer, "Slayer", 0f);
                WorldSession viewer = At(world, added, Watcher, "Watcher", 4f);
                var viewers = new[] { viewer.Player };
                switch (name)
                {
                    case "Melee": HitEffects.Play(attacker.Player, Victim, viewers, ranged: false); break;
                    case "Ranged": HitEffects.Play(attacker.Player, Victim, viewers, ranged: true); break;
                    case "On": HitEffects.PlayOn(Victim, 0x1234, viewers); break;
                    case "OnTimed": HitEffects.PlayOn(Victim, 0x1234, viewers, 1500); break;
                    case "At": HitEffects.PlayAt(new System.Numerics.Vector3(1.5f, 2.5f, -3.5f), 0x5678, viewers, 2500); break;
                }
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-Hit-{name}", FakeWorld.Drain(viewer),
                    "PlayCompositeEffect 0x26/0xB of a hit's impact, an effect on a character and one at a place (HitEffects; PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }

        public static IEnumerable<object[]> BodyCases => new[] { "Died", "Introduce", "Revived" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(BodyCases))]
        public void World_Body_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            var added = new List<WorldSession>();
            try
            {
                WorldSession dead = At(world, added, Victim, "Fallen", 0f);
                WorldSession viewer = At(world, added, Watcher, "Watcher", 30f);
                WorldSession later = world.Session(Killer, "Later");
                added.Add(later);
                DeadBodies.Died(dead.Player);
                if (name != "Died")
                    FakeWorld.Drain(viewer);
                if (name == "Introduce")
                {
                    DeadBodies.Introduce(later.Player, dead.Player);
                    viewer = later;
                }
                if (name == "Revived")
                    DeadBodies.Revived(dead.Player);
                Golden.MatchPackets($"Packets/PlayerUpdate/L9-World-Body-{name}", FakeWorld.Drain(viewer),
                    "UpdateCharacterStateDelta 0x26/0x51 of a dead body: laid down, told to a newcomer, lifted (DeadBodies; PlayerUpdateCombatGoldenTests).");
            }
            finally
            {
                Cleanup(added);
            }
        }
    }
}
