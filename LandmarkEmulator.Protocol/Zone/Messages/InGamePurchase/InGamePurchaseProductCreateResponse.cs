// InGamePurchaseBase 0x45 sub 0x31 (S→C): the answer to a Player Studio submission (rewrite Phase 4 lane L8; written by
// hand in Game/Economy/Commerce.Network.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceProductCreateResponse, 0x45 sub 0x31 (0.589 0x30), S→C [P] (FUN_1431a7430 → FUN_14319fc60). Layout:
    /// <c>{u32 status, str}</c>. Status 1 created, 8 price too low, 9 item not found, 0xB not the design's owner, 0xC not
    /// valid, 0xF already listed, 0x10 could not afford the listing fee; 0 (no case) shows the client's
    /// "CommerceCreateProductUnknownError" (the commerce service unreachable). The answer to ProductCreate 0x2F /
    /// TemplateProductCreate 0x30, from the world (Game/Economy/Commerce) or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.ProductCreateResponse, Direction.ToClient)]
    public sealed class InGamePurchaseProductCreateResponse : ZoneMessage
    {
        public uint Status { get; set; }

        /// <summary>The string after the status [?]; "" from the commerce service.</summary>
        public string Text { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Status = reader.ReadU32();
            Text = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Status);
            writer.WriteStr(Text);
        }
    }
}
