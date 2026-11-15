// PropBase 0xED sub 4 (S→C): the answer to a Save (Phase 4 lane L3; written by hand in Game/Fixtures/Props.Placement.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SaveReply, PropBase 0xED sub 4 (u8), S→C (reader FUN_142f0c0e0, handler FUN_142f1c7b0). Layout: <c>{u64 player, bool success, [u32 error, u64 detail when
    /// not success], u32 follow-up, u64 prop}</c> (the reply status block, client reader FUN_142fa8940 [P]). The answer to <see cref="PropSave"/>. A failure (error 6 LocationInvalid) shows "That object can not be placed there." and leaves the gizmo open, so the player can move the prop back onto their site or cancel.
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.SaveReply, Direction.ToClient)]
    public sealed class PropSaveReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public bool Success { get; set; }
        /// <summary>Reply +0x24, on the wire only when <see cref="Success"/> is false. 6 LocationInvalid.</summary>
        public uint ErrorCode { get; set; }
        /// <summary>Reply +0x28, on the wire only when <see cref="Success"/> is false: 0 from the server [?].</summary>
        public ulong ErrorDetail { get; set; }
        /// <summary>Handler FUN_142f1c7b0: 0 = done; a non-zero value starts a follow-up step (FUN_142f1aa00).</summary>
        public uint FollowUp { get; set; }
        public ulong Prop { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            PropReplyStatus.Read(reader, out bool success, out uint errorCode, out ulong detail);
            Success = success;
            ErrorCode = errorCode;
            ErrorDetail = detail;
            FollowUp = reader.ReadU32();
            Prop = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            PropReplyStatus.Write(writer, Success, ErrorCode, ErrorDetail);
            writer.WriteU32(FollowUp);
            writer.WriteU64(Prop);
        }
    }
}
