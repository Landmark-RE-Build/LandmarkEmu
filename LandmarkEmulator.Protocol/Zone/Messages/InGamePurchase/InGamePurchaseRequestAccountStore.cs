// InGamePurchaseBase 0x45 sub 0x37 (C→S): the player's own store data is asked for (rewrite Phase 4 lane L8; the server
// routed it by its sub before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceRequestAccountStore, 0x45 sub 0x37 (0.589 0x36), C→S [P]: no body (at login and after each ProductCreate).
    /// Bytes after the sub, which the server never read, are kept as <see cref="Tail"/>. Answered with
    /// <see cref="InGamePurchaseAccountStore"/>, from the world (Game/Economy/Commerce) or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.RequestAccountStore, Direction.ToServer)]
    public sealed class InGamePurchaseRequestAccountStore : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
