// WorldEditingBase 0x10C: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not
// list the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of WorldEditingBase 0x10C (u32), named after the client's world-editing packets. The client's
    /// cursor packets (subs 0-7, C→S) are relayed raw by the server's pre-dispatch fast path and have no models
    /// (docs/packets/recipe.md "Sending"); the server builds only <see cref="Clear"/> and <see cref="PlayEffect"/>.
    /// </summary>
    public static class WorldEditingSub
    {
        /// <summary>Both directions: <see cref="WorldEditingClear"/> (the client sends it when its cursor goes away; the
        /// server builds one for viewers who no longer see a builder).</summary>
        public const uint Clear = 0;
        /// <summary>C→S box cursor (relayed raw).</summary>
        public const uint BoxUpdate = 1;
        /// <summary>C→S sphere cursor (relayed raw).</summary>
        public const uint SphereUpdate = 2;
        /// <summary>C→S shape cursor (relayed raw).</summary>
        public const uint ShapeUpdate = 3;
        /// <summary>C→S selection (relayed raw).</summary>
        public const uint SelectionUpdate = 4;
        /// <summary>C→S template preview setup (relayed raw).</summary>
        public const uint PreviewSetup = 5;
        /// <summary>C→S template preview update (relayed raw).</summary>
        public const uint PreviewUpdate = 6;
        /// <summary>C→S fill cursor (relayed raw).</summary>
        public const uint FillUpdate = 7;
        /// <summary>S→C <see cref="WorldEditingPlayEffect"/>.</summary>
        public const uint PlayEffect = 8;
    }
}
