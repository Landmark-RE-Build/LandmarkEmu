// InGamePurchaseBase 0x45 sub 0x0E (S→C): whether the store service is up (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Commerce.Requests.cs, Game/WorldChannel/RemoteCommerceService.cs and the commerce service's
// ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ServerStatusResponse, 0x45 sub 0x0E, S→C [P] (0.695 handler FUN_143256750: u16 opcode, u16 sub and one byte,
    /// nothing after it, then Lua OnReceiveServerStatus(bool); 0.589 FUN_1431ab880, the same). Layout: <c>{bool up}</c>.
    /// True from the in-process commerce code and the commerce service; false from a zone that cannot reach the service
    /// [I: what live's bool meant, OPEN-LEADS L124]. The answer to ServerStatusRequest 0x0D, which no shipped script sends.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdServerStatusResponse, Direction.ToClient)]
    public sealed class InGamePurchaseServerStatusResponse : ZoneMessage
    {
        public bool Up { get; set; }

        public override void Read(GamePacketReader reader) => Up = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(Up);
    }
}
