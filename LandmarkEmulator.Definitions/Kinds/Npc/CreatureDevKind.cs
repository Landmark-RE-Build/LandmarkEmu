// CreatureDevKind.cs: the definition kind of the named creature aliases the admin menu lists (rewrite step S6, the
// hard-coded tables to data files; docs/refactor-plan.md, "Static data"). Data: data/definitions/npc/creature-dev-kinds.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>creature-dev-kinds</c>: one named <c>creature &lt;id&gt;</c> alias of the dev command (Game/Npc/Creatures.cs,
    /// AdminSpawnKinds; the kind itself is built in code on first use, Creatures.DevKind) and the name the admin menu shows.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class CreatureDevKind
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "creature-dev-kinds";

        /// <summary>The <c>creature</c> command's argument, e.g. <c>fungus</c>.</summary>
        public string Id { get; set; }
        /// <summary>What the admin menu shows.</summary>
        public string Name { get; set; }
    }
}
