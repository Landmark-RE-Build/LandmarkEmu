// StatusDefinition.cs: the definition kind of the timed combat states (rewrite step S6, the hard-coded tables to data
// files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/combat/statuses.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>statuses</c>: the rules of one timed state on a creature or a player (Game/Combat/Statuses.cs: the affinity
    /// properties Burn, Freeze, Frenzy ... and the helper states the attack and armour texts need). The file order is
    /// the order of the world server's table, kept as it was.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Status))]
    public sealed class StatusDefinition
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "statuses";

        /// <summary>The state: a name of the world server's <c>Status</c> enum (Burn, Freeze, ...).</summary>
        public string Status { get; set; }
        /// <summary>The name shown on the buff bar (client text id; 0 = none).</summary>
        public uint NameText { get; set; }
        /// <summary>True for a state put on an opponent, false for one on the player.</summary>
        public bool Debuff { get; set; }
        /// <summary>How long it lasts, in seconds.</summary>
        public float Seconds { get; set; }
        /// <summary>The stack cap (1 = does not stack).</summary>
        public int MaxStacks { get; set; }
        /// <summary>The client's state effect (ActorCompositeEffectDefinitions id; 0 = none).</summary>
        public uint Visual { get; set; }
        /// <summary>The affinity it belongs to: a name of the world server's <c>Affinity</c> enum (None, Fire, ...).</summary>
        public string Affinity { get; set; }
        /// <summary>The visual's effect name (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
