// MembershipGoldenTests.cs: the send-site goldens of the membership packets (ClientMembershipActivation 0x66, no sub,
// and PlayerUpdate 0x26 sub 0x35 MemberStatus), recorded on the code before the family got its models (rewrite Phase 4
// lane L4, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What a membership change sends, as whole wire packets, for the player (A) and an observer in the same landscape
    /// (B): <c>Golden/Packets/ClientMembershipActivation/World-Tell-A.hex</c> / <c>-B.hex</c> for the change to member,
    /// the same type again, and back to none (Membership.Tell: 0x66 {u32 type} to the player, PlayerUpdate 0x35 {u64
    /// guid, bool member} to the others when member-or-not changes); <c>MemberStatus.hex</c> the 0x35 body as
    /// <see cref="Membership.MemberStatus"/> builds it. A change also refreshes the store products
    /// (StoreBundles.Refresh), which reads a client table; the test points the game data folder at one that does not
    /// exist (no table, no products), as a server without the client's data runs, and puts the store's lazily built
    /// tables back afterwards (<see cref="DefinitionsStaticState"/>), so no later test sees them.
    /// </summary>
    public sealed class MembershipGoldenTests
    {
        private const ulong Me = 0x7D62_0001, Watcher = 0x7D62_0002;

        /// <summary>Runs <paramref name="use"/> with a configuration whose game data folder is empty, then puts the old one back.</summary>
        private static void WithoutGameData(Action use)
        {
            using var store = new DefinitionsStaticState(typeof(Store), typeof(StoreBundles));
            PropertyInfo property = typeof(SharedConfiguration).GetProperty(nameof(SharedConfiguration.Configuration))!;
            object before = property.GetValue(null);
            property.SetValue(null, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
            {
                ["GameDataPath"] = Path.Combine(Path.GetTempPath(), "lmemu-tests-no-game-data"),
            }).Build());
            try
            {
                use();
            }
            finally
            {
                property.SetValue(null, before);
            }
        }

        [Fact]
        public void World_Tell_MatchesTheGolden() => WithoutGameData(() =>
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Me, "Member");
            WorldSession watcher = world.Session(Watcher, "Watcher");
            PlayerManager.PlayersForTests.Add(player.Player);
            PlayerManager.PlayersForTests.Add(watcher.Player);
            Private.Call(typeof(Membership), "Tell", player, (byte)1);
            Private.Call(typeof(Membership), "Tell", player, (byte)1);
            Private.Call(typeof(Membership), "Tell", player, (byte)0);
            Golden.MatchPackets("Packets/ClientMembershipActivation/World-Tell-A", FakeWorld.Drain(player),
                "ClientMembershipActivation 0x66 to the player: member, member again, none (MembershipGoldenTests).");
            Golden.MatchPackets("Packets/ClientMembershipActivation/World-Tell-B", FakeWorld.Drain(watcher),
                "PlayerUpdate 0x35 MemberStatus to an observer for the same changes (MembershipGoldenTests).");
        });

        [Fact]
        public void MemberStatusBody_MatchesTheGolden()
            => Golden.MatchPackets("Packets/ClientMembershipActivation/MemberStatus",
                new[] { Wire.Write(Membership.MemberStatus(Me, true)), Wire.Write(Membership.MemberStatus(0xFFFF_FFFF_FFFF_FFFF, false)) },
                "Membership.MemberStatus, the PlayerUpdate 0x35 body: member, then not (MembershipGoldenTests).");
    }
}
