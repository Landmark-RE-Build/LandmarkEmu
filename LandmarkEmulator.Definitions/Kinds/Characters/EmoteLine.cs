// EmoteLine.cs: the definition kind of the emote words' chat lines (rewrite step S6, the hard-coded tables to data
// files; docs/refactor-plan.md, "Static data"). Data: data/definitions/characters/emote-lines.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>emote-lines</c>: one emote word's chat lines (Game/Characters/Emotes.cs, ShowLines), client text ids; 0 = the
    /// word has no such line and the line without the target is used. The word is matched ignoring case.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Word))]
    public sealed class EmoteLine
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "emote-lines";

        /// <summary>The emote word, e.g. <c>wave</c>.</summary>
        public string Word { get; set; }
        /// <summary>The line to the player (text id).</summary>
        public uint Self { get; set; }
        /// <summary>The line to the player when the player has a target (text id, 0 = none).</summary>
        public uint SelfTarget { get; set; }
        /// <summary>The line to the others in range (text id).</summary>
        public uint Other { get; set; }
        /// <summary>The line to the others in range when the player has a target (text id, 0 = none).</summary>
        public uint OtherTarget { get; set; }
    }
}
