// ItemReview 0x10B (no sub, C->S): the item-review opt-in (rewrite Phase 5 wave D1, lane L12; the layout
// Game/Operations/Telemetry.cs decodes by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ItemReview OptInAccount, 0x10B without a sub, C→S [P] (0.695 writer FUN_1435ec2c0). Layout: <c>{u64 account, u8,
    /// u8}</c> (the two bytes are not read yet). No reply. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.ItemReview, Direction.ToServer)]
    public sealed class ItemReviewOptInAccount : ZoneMessage
    {
        public ulong Account { get; set; }
        public byte Unknown8 { get; set; }
        public byte Unknown9 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Account = reader.ReadU64();
            Unknown8 = reader.ReadU8();
            Unknown9 = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Account);
            writer.WriteU8(Unknown8);
            writer.WriteU8(Unknown9);
        }
    }
}
