// ClaimsBlacklistTests.cs: the word check of site names and welcome messages (Claims.IsBlacklisted) reads the client's
// BlackListEntries.txt through the shared GameTables facade (rewrite Phase 4 lane L2, step S10 of
// docs/refactor-plan.md, "Static data"). That the facade reads the file as the old GameTableManager loader did is
// GameTablesTests' proof (synthetic Data/ClientTables/core/BlackListEntries.txt); this pins the check over its rows.

namespace LandmarkEmulator.Tests.Packets
{
    public sealed class ClaimsBlacklistTests
    {
        private static bool IsBlacklisted(string text) => Private.Call<bool>(typeof(Claims), "IsBlacklisted", text);

        /// <summary>
        /// A word that requires an exact match blocks only the whole text (any case); any other word blocks every text
        /// that contains it (any case); an empty table blocks nothing.
        /// </summary>
        [Fact]
        public void TheWordCheck_ReadsTheFacadesBlackList()
        {
            IReadOnlyDictionary<Type, object> before = GameTables.SnapshotForTests();
            try
            {
                GameTables.UseForTests(new KeyedClientTable<BlackListEntriesRow>(Array.Empty<BlackListEntriesRow>()));
                Assert.False(IsBlacklisted("Welcome to the castle."));
                GameTables.UseForTests(new KeyedClientTable<BlackListEntriesRow>(new[]
                {
                    new BlackListEntriesRow { Word = "grumble", ReplacementWord = "", ExemptWords = "" },
                    new BlackListEntriesRow { Word = "Moat", ReplacementWord = "", ExemptWords = "", RequiresExactMatch = true },
                }));
                Assert.True(IsBlacklisted("No GRUMBLES here"));
                Assert.True(IsBlacklisted("moat"));
                Assert.False(IsBlacklisted("Mind the moat."));
                Assert.False(IsBlacklisted("Welcome to the castle."));
            }
            finally
            {
                GameTables.RestoreForTests(before);
            }
        }
    }
}
