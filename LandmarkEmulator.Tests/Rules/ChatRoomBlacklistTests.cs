// ChatRoomBlacklistTests.cs: the chat-room name blacklist after its move from GameTableManager to the GameTables facade
// (rewrite Phase 4 lane L1b, step S10; docs/refactor-plan.md "Static data").

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// <see cref="ChatRooms.IsBlacklisted"/> reads BlackListEntries.txt through <see cref="GameTables.BlackList"/> now. On
    /// the synthetic fixture (Tests/Data/ClientTables/core) it answers every text as the old rule did on GameTableManager's
    /// loader (columns by position).
    /// </summary>
    public sealed class ChatRoomBlacklistTests
    {
        private static readonly string[] Texts =
            { "madeupa", "MadeUpA", "xmadeupbx", "MADEUPB", "madeupaxe", "a madeupa room", "clean", "", "madeup" };

        /// <summary>The old rule, on the old loader's entries (ChatRooms.IsBlacklisted before step S10).</summary>
        private static bool OldRule(GameTable<BlackListEntry> table, string text)
            => table?.Entries.Any(e => e.RequiresExactMatch ? string.Equals(text, e.Word, StringComparison.OrdinalIgnoreCase)
                : text.Contains(e.Word, StringComparison.OrdinalIgnoreCase)) ?? false;

        [Fact]
        public void TheFacade_BlacklistsWhatTheOldLoaderDid()
        {
            string folder = ClientTableFixtures.Folder("core");
            var old = new GameTable<BlackListEntry>(Path.Combine(folder, "BlackListEntries.txt"), false);
            IReadOnlyDictionary<Type, object> before = GameTables.SnapshotForTests();
            try
            {
                GameTables.UseForTests(KeyedClientTable<BlackListEntriesRow>.Load(folder));
                foreach (string text in Texts)
                    Assert.True(OldRule(old, text) == ChatRooms.IsBlacklisted(text), $"'{text}'");
                Assert.Contains(Texts, t => ChatRooms.IsBlacklisted(t));
                Assert.Contains(Texts, t => !ChatRooms.IsBlacklisted(t));
            }
            finally
            {
                GameTables.RestoreForTests(before);
            }
        }
    }
}
