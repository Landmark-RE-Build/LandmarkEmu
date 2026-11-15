// VaultProp.cs: the definition kind of the vault props (rewrite step S6, the hard-coded tables to data files;
// docs/refactor-plan.md, "Static data").
// Data: data/definitions/item-uses/vault-props.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>vault-props</c>: a placed prop that opens the vault window when used (Game/Items/Vaults.cs).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(PropId))]
    public sealed class VaultProp
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "vault-props";

        /// <summary>The prop's id (a PropDefs row).</summary>
        public uint PropId { get; set; }
        /// <summary>The prop's name or model (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}
