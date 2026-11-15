// Claims 0xF9 sub 0x12 (S→C): the site service is away (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimsPacketLostClaimServerConnection, ClaimsBase 0xF9 sub 0x12 (u8), S→C, header only [P]: the Claims
    /// dispatcher's case 0x11 (part_0069 ~14596) reads only the header (FUN_142da8e50) and calls FUN_142db7970 with the
    /// key "Claim.LostClaimServerConnection" → text 562155 "Unable to process the request. Connection to the Build
    /// SiteServer is unavailable.", shown as the Lua SystemMessage and as a chat line of type 7. The client blocks
    /// nothing.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.LostClaimServerConnection, Direction.ToClient)]
    public sealed class ClaimsLostClaimServerConnection : ZoneMessage
    {


        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}
