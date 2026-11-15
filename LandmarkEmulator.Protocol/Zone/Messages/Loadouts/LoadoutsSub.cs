// The sub-opcodes of the Loadouts family 0xBD the server uses (rewrite Phase 4 lane L12; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The subs of LoadoutsBase 0xBD (u8 sub) the server sends. Written by hand, next to the family's messages: the
    /// client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/LoadoutsSub.cs</c>. The coverage table (Tests/Data/client-subs-695.tsv) has sub 1 (the client's
    /// Loadouts::LoadoutPacket* requests: CreateLoadout, DeleteLoadout, SelectLoadout, ...) and sub 2
    /// (LoadoutPacketUpdateLoadout, S→C).
    /// </summary>
    public static class LoadoutsSub
    {
        /// <summary>Sub 1: the client's loadout requests, and the loadout data the server sends at zone-in.</summary>
        public const uint Loadout = 0x1;
        public const uint UpdateLoadout = 0x2;
    }
}
