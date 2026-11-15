// A sub-opcode packet that has no model of its own yet (rewrite step H1, docs/refactor-plan.md "Packet models").
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// What a family's <see cref="ZoneSubFallbackAttribute"/> method receives: the sub and the raw body, a slice of the
    /// packet as it arrived (no copy), so the fallback and the families forwarded to other services keep exactly the
    /// bytes they get today. Replaces the legacy SubRequest8 / 16 / 32 carriers for dispatch.
    /// </summary>
    public sealed class SubMessage
    {
        /// <summary>The family.</summary>
        public ZoneBase Family { get; init; }

        /// <summary>The sub after the family's <see cref="ZoneSubMapAttribute"/> mapping (the wire sub without one).</summary>
        public uint Sub { get; init; }

        /// <summary>The sub as the client sent it.</summary>
        public uint WireSub { get; init; }

        /// <summary>The header's sequence (<see cref="HeaderExtra.Sequence"/> families; 0 otherwise).</summary>
        public uint Sequence { get; init; }

        /// <summary>Everything after the header.</summary>
        public ReadOnlyMemory<byte> Body { get; init; }
    }
}
