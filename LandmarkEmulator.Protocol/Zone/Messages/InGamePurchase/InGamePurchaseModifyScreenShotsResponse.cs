// InGamePurchaseBase 0x45 sub 0x46 (S→C): the answer to a build site screenshot change (rewrite Phase 4 lane L8, the
// family's owner; Game/Sites/SiteScreenshots.cs, another lane's file, still writes it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceModifyScreenShotsResponse, 0x45 sub 0x46 (0.589 0x45), S→C [P] (0.589 reader FUN_143183890, 0.695
    /// FUN_14322e350; handler FUN_1431a9a70 → GameEvents:OnScreenshotResponse). Layout: <c>{u64 site, u64, bool
    /// success}</c>; Site Management keeps its close button hidden until it arrives. The answer to ModifyScreenshots 0x4A
    /// (Game/Sites/SiteScreenshots).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdCommerceModifyScreenShotsResponse, Direction.ToClient)]
    public sealed class InGamePurchaseModifyScreenShotsResponse : ZoneMessage
    {
        public ulong Site { get; set; }

        /// <summary>The u64 after the site [?]; the server always sent 0.</summary>
        public ulong Unknown0 { get; set; }

        public bool Success { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Site = reader.ReadU64();
            Unknown0 = reader.ReadU64();
            Success = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Site);
            writer.WriteU64(Unknown0);
            writer.WriteBool(Success);
        }
    }
}
