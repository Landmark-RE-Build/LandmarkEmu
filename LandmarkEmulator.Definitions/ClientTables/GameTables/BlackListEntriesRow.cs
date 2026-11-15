// BlackListEntriesRow.cs: a row of the client table BlackListEntries.txt for the shared GameTables facade (step S10,
// docs/refactor-plan.md "Static data"; Phase 4 core step 2). The properties are those of the old typed loader's entry
// (Shared/GameTable/Model/BlackListEntry), by header name instead of position. The table has no id column: the old
// loader keyed it by row ([GameData("BlackListEntries.txt", false)]), and so does the facade (no Key).
namespace LandmarkEmulator.Definitions
{
    /// <summary>A word of the client's name and chat filter, with its replacement and the words exempt from it.</summary>
    [ClientTable("BlackListEntries.txt")]
    public sealed class BlackListEntriesRow
    {
        public string Word { get; set; }
        public string ReplacementWord { get; set; }
        public uint FilterType { get; set; }
        public string ExemptWords { get; set; }
        public bool IgnoreSubstringChecks { get; set; }
        public bool RequiresExactMatch { get; set; }
    }
}
