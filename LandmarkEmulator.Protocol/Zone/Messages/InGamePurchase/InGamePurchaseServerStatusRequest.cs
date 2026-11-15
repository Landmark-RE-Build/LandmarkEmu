// InGamePurchaseBase 0x45 sub 0x0D (C→S): is the store service up (rewrite Phase 4 lane L8; the family's legacy
// InGamePurchaseRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ServerStatusRequest, 0x45 sub 0x0D, C→S [P]. Sent by the Lua native
    /// InGamePurchaseStoreScreen.RequestServerStatus, which no shipped script calls (OPEN-LEADS L124). Answered with
    /// <see cref="InGamePurchaseServerStatusResponse"/>: true in-process and from the commerce service, false from a
    /// zone that cannot reach the service. The server never read its body (<see cref="Tail"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdServerStatusRequest, Direction.ToServer)]
    public sealed class InGamePurchaseServerStatusRequest : ZoneMessage
    {
        /// <summary>The body, which the server never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
