// PropKinds.cs: the definition kinds of the prop definition list and the prop tint palette the server sends (rewrite
// step S3; docs/refactor-plan.md, "Static data"), and the envelope both packets share. The wire records live in
// Protocol (Zone/Records/Definitions/Props/).

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The header fields of a PropBase reply that belong to no single entry (<see cref="PropBaseList"/>,
    /// <see cref="PropTintPalette"/>): the u64 the reply is addressed to and the reply status. Kept verbatim as the
    /// kind's envelope, so a generated body is the captured one. The captured u64 is apparently the capturing player's
    /// guid (OPEN-LEADS L163); it is kept as captured.
    /// </summary>
    public sealed class PropReplyEnvelope
    {
        /// <summary>The reply's u64 (the player it is for), as captured.</summary>
        public ulong PlayerGuid { get; set; }

        /// <summary>The reply status bool.</summary>
        public bool Success { get; set; } = true;

        /// <summary>The error code (on the wire only when <see cref="Success"/> is false).</summary>
        public uint ErrorCode { get; set; }

        /// <summary>The u64 after the error code (on the wire only when <see cref="Success"/> is false).</summary>
        public ulong Unknown28 { get; set; }
    }

    /// <summary>
    /// <c>prop-base</c>: the prop definition list (PropBase 0x0A ListReply), one <see cref="PropBaseEntry"/> per prop,
    /// keyed by its prop id, in wire order; the envelope (<see cref="PropReplyEnvelope"/>) holds the reply's header.
    /// The entries' strings are the live server's model files and internal design names ("prop: internal: ...",
    /// "landmark_v2: builder: default: ..."), as the capture has them; they are not texts of the client's text file.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(PropBaseEntry), Key = nameof(PropBaseEntry.PropId), Envelope = typeof(PropReplyEnvelope))]
    public static class PropBaseKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "prop-base";

        /// <summary>The file (from the 145-PropBase dump).</summary>
        public const string File = "props/prop-base.json";
    }

    /// <summary>
    /// <c>prop-tint-groups</c>: the tint groups of the prop tint palette (PropBase 0x17 AvailableTintsReply, its first
    /// list), one <see cref="PropTintGroup"/> each, keyed by the group id, in wire order. The rest of the palette is
    /// <see cref="PropTintsKind"/>.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(PropTintGroup), Key = nameof(PropTintGroup.Id))]
    public static class PropTintGroupsKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "prop-tint-groups";

        /// <summary>The file (from the PropTints.bin dump).</summary>
        public const string File = "props/prop-tint-groups.json";
    }

    /// <summary>
    /// <c>prop-tints</c>: the tints of the prop tint palette (its second list), one <see cref="PropTintValue"/> each,
    /// keyed by the art tint id, in wire order; the envelope (<see cref="PropReplyEnvelope"/>) holds the palette's
    /// header. When the server sends the palette it writes the recipient's guid over the u64; the envelope keeps the
    /// captured value.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(PropTintValue), Key = nameof(PropTintValue.ArtTintId), Envelope = typeof(PropReplyEnvelope))]
    public static class PropTintsKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "prop-tints";

        /// <summary>The file (from the PropTints.bin dump).</summary>
        public const string File = "props/prop-tints.json";
    }
}
