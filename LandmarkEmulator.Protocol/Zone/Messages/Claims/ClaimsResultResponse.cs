// Claims 0xF9 sub ClaimsResultResponse.SubId (S→C): a claim operation's result (rewrite Phase 4 lane L2; written by
// hand in Game/Sites/Claims.Permissions.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ResultResponse, ClaimsBase 0xF9 sub 0x10 (u8), S→C [P] (reader FUN_142d012c0, handled in FUN_142d1ff50; the
    /// client's id table names no class for 0x10, the 0.695 sub table lists it as a coverage row):
    /// <c>{u32 result, str name, u64 claim}</c>. Result 0x17 makes the client print its own "player or guild not
    /// found under that name" claim operation error with the name.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsResultResponse.SubId, Direction.ToClient)]
    public sealed class ClaimsResultResponse : ZoneMessage
    {
        /// <summary>The sub (not named by the client's id table, so not in the generated ClaimsSub).</summary>
        public const uint SubId = 0x10;

        /// <summary>The operation's result code (0x17: no player or guild by <see cref="Name"/>).</summary>
        public uint Result { get; set; }

        /// <summary>The name the operation was about, as the client prints it.</summary>
        public string Name { get; set; } = "";

        /// <summary>The site the operation was on.</summary>
        public ulong Claim { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Name = reader.ReadStr();
            Claim = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteStr(Name);
            writer.WriteU64(Claim);
        }
    }
}
