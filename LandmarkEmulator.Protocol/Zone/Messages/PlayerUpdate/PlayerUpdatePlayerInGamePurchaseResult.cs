// PlayerUpdate 0x26 sub 0x4B (S→C): the answer to ClientInGamePurchase 0xD0 (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/StoreBundles.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// cPlayerInGamePurchaseResult, PlayerUpdate 0x26 sub 0x4B, S→C (0.695 dispatcher FUN_142cdfa60 case 0x4a →
    /// FUN_142c4b300 → FUN_142c25490) [P]: the reader takes exactly three u32 (+0x18, +0x1c, +0x20) and does nothing else
    /// with them; the client parses the result and drops it. Layout: <c>{u32 first, u32 second, u32 code}</c>. Their
    /// meaning is not traced [I]: the server echoes the request's two fields (<see cref="ClientInGamePurchase"/>) and puts
    /// its result code third (Game.Economy.StoreBundles.HandlePurchase: 1 ok, 3 not for sale, 4 bad quantity, 7 too poor,
    /// 0 another failure).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PlayerInGamePurchaseResult, Direction.ToClient)]
    public sealed class PlayerUpdatePlayerInGamePurchaseResult : ZoneMessage
    {
        /// <summary>+0x18: the request's first field.</summary>
        public uint First { get; set; }
        /// <summary>+0x1c: the request's second field.</summary>
        public uint Second { get; set; }
        /// <summary>+0x20: the server's result code.</summary>
        public uint Code { get; set; }

        public override void Read(GamePacketReader reader)
        {
            First = reader.ReadU32();
            Second = reader.ReadU32();
            Code = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(First);
            writer.WriteU32(Second);
            writer.WriteU32(Code);
        }
    }
}
