// PropBase 0xED sub 8 (S→C): the answer to a prop taken out of the world (Phase 4 lane L3; written by hand in Game/Fixtures/Props.Removal.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DeleteReply, PropBase 0xED sub 8 (u8), S→C (0.695 FUN_142fa8940, dispatcher FUN_142fba9f0). Layout: <c>{u64 player, bool success, [u32 error, u64 detail when
    /// not success], u64 prop}</c> (the reply status block, client reader FUN_142fa8940 [P]). The answer to <see cref="PropDelete"/> (dispatcher FUN_142fba9f0 case 8).
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.DeleteReply, Direction.ToClient)]
    public sealed class PropDeleteReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public bool Success { get; set; }
        /// <summary>Reply +0x24, on the wire only when <see cref="Success"/> is false. The pick-up errors (see PropPickUpReply).</summary>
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
