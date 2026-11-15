// Claims 0xF9 sub 6 (S→C): the answer to a placement request (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Placement.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlaceClaimResponse, ClaimsBase 0xF9 sub 6 (u8), S→C [P] (reader FUN_142d01130, shown by FUN_142d199b0 in
    /// ClaimDialogs.ClaimConfirmDialog): <c>{u32 result (1 = ok → the confirmation dialog), u64, u32, u32
    /// MaxDaysUpkeep, u32, u32, u64 expiry (Unix seconds; the dialog shows its local time)}</c>. A refusal code shows
    /// its text and puts the client back into placement (FUN_142fbc270). Zeros showed "0 days".
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.PlaceClaimResponse, Direction.ToClient)]
    public sealed class ClaimsPlaceClaimResponse : ZoneMessage
    {
        /// <summary>1 asks for confirmation; refusals show the matching Claims.* text (FUN_142d16710).</summary>
        public uint Result { get; set; }
        public ulong Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint MaxDaysUpkeep { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        /// <summary>Unix seconds.</summary>
        public ulong Expiry { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Unknown0 = reader.ReadU64();
            Unknown1 = reader.ReadU32();
            MaxDaysUpkeep = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Expiry = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteU64(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(MaxDaysUpkeep);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU64(Expiry);
        }
    }
}
