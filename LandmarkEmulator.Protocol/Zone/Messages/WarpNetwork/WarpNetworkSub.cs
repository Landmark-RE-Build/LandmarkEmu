// The sub-opcodes of the WarpNetwork family 0x113 the server reads or sends (rewrite Phase 4 lane L11, the per-family
// recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of WarpNetwork 0x113 (u32 sub, both directions) that the server reads or sends. Written by hand,
    /// next to the family's messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py
    /// generates no <c>Zone/Subs/WarpNetworkSub.cs</c>.
    /// </summary>
    public static class WarpNetworkSub
    {
        /// <summary>S→C: a landscape's warp network (<see cref="WarpNetworkZoneNetwork"/>).</summary>
        public const uint ZoneNetwork = 0x2;
        /// <summary>C→S: the network asked for, or a warp (<see cref="WarpNetworkClientRequest"/>).</summary>
        public const uint ClientRequest = 0x4;
    }
}
