// Claims 0xF9 sub 0x11 (S→C): the prop exclusion areas (none) (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RecievePropExclusionArea, ClaimsBase 0xF9 sub 0x11 (u8), S→C [P] (reader FUN_142da0c00: u32 + two list counts;
    /// one count was missing until the 2026-10-17 wire audit): <c>{u32, u32 (list), u32 (list)}</c>. The answer to
    /// RequestPropExclusionArea (0x35); the server sends no areas. The lists' element layouts are not traced.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.RecievePropExclusionArea, Direction.ToClient)]
    public sealed class ClaimsRecievePropExclusionArea : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        /// <summary>The count of a list whose element is not traced; always 0.</summary>
        public uint UnknownList0 { get; set; }
        /// <summary>The count of a list whose element is not traced; always 0.</summary>
        public uint UnknownList1 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            UnknownList0 = reader.ReadU32();
            UnknownList1 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(UnknownList0);
            writer.WriteU32(UnknownList1);
        }
    }
}
