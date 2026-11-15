// InGamePurchaseBase 0x45 sub 0x4E (S→C): may a design holding other designs be listed (rewrite Phase 4 lane L8;
// written by hand in Game/Economy/Commerce.Requests.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceAreSubTemplatesValidResponse (IsTemplateValidResponse), 0x45 sub 0x4E (0.589 0x4D), S→C [P] (0.589 reader
    /// FUN_143183180 / 0.695 FUN_14322dc40, handler FUN_1431ad850). Layout: <c>{u64 design, bool valid}</c>: true sends
    /// the ProductCreate the client held back, false fails it with 0x16 "TemplateContainsModifiedSubTemplate". The
    /// answer to CommerceAreSubTemplatesValidRequest 0x4D (Game/Economy/Commerce: the design must be the player's own).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdCommerceAreSubTemplatesValidResponse, Direction.ToClient)]
    public sealed class InGamePurchaseAreSubTemplatesValidResponse : ZoneMessage
    {
        public ulong Design { get; set; }
        public bool Valid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Design = reader.ReadU64();
            Valid = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Design);
            writer.WriteBool(Valid);
        }
    }
}
