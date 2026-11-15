// OutpostRuinCredit.cs: the definition kind of the Chaos Cavern outpost ruins' credits (rewrite step S6, the hard-coded
// tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/world/outpost-ruin-credits.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>outpost-ruin-credits</c>: one outpost ruin's banner name and welcome line (Game/World/OutpostSites.cs), keyed by
    /// the ruin's template name.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Ruin))]
    public sealed class OutpostRuinCredit
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "outpost-ruin-credits";

        /// <summary>The ruin's template ("ruin_hadder_bunker").</summary>
        public string Ruin { get; set; }
        /// <summary>The banner's name ("Abandoned Bunker").</summary>
        public string Title { get; set; }
        /// <summary>Its creator(s) as shown ("D'hara and FryCaptain").</summary>
        public string Creator { get; set; }
        /// <summary>The date shown (M-D-YYYY as the wiki copied it); null when none was found yet.</summary>
        public string Date { get; set; }
    }
}
