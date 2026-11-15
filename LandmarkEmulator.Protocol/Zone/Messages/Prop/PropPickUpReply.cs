// PropBase 0xED sub 6 (S→C): the answer to a prop taken out of the world (Phase 4 lane L3; written by hand in Game/Fixtures/Props.Removal.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PickUpReply, PropBase 0xED sub 6 (u8), S→C (0.695 FUN_142fa8940, dispatcher FUN_142fba9f0). Layout: <c>{u64 player, bool success, [u32 error, u64 detail when
    /// not success], u64 prop}</c> (the reply status block, client reader FUN_142fa8940 [P]). The answer to <see cref="PropPickUp"/>. Written {bool, u32, u64} always until the 2026-10-17 wire audit (audit-wire-b.md #1): refusals were dropped by the client and a success named the wrong prop.
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.PickUpReply, Direction.ToClient)]
    public sealed class PropPickUpReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public bool Success { get; set; }
        /// <summary>Reply +0x24, on the wire only when <see cref="Success"/> is false. The errors the client shows (0.695 FUN_142fba9f0 case 6; 0.589 FUN_142f1b980): 3 inventory full, 6 PropLocInvalid, 7 no-trade item, 9 vendor still has stock, 10 no permission, 11 chest with soulbound items, 13 the site is in Play Mode, 14 a loot chest that paid out; 0 shows nothing.</summary>
        public uint ErrorCode { get; set; }
        /// <summary>Reply +0x28, on the wire only when <see cref="Success"/> is false: 0 from the server [?].</summary>
        public ulong ErrorDetail { get; set; }
        public ulong Prop { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            PropReplyStatus.Read(reader, out bool success, out uint errorCode, out ulong detail);
            Success = success;
            ErrorCode = errorCode;
            ErrorDetail = detail;
            Prop = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            PropReplyStatus.Write(writer, Success, ErrorCode, ErrorDetail);
            writer.WriteU64(Prop);
        }
    }
}
