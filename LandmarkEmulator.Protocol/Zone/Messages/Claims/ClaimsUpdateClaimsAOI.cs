// Claims 0xF9 sub 4 (S→C): the sites around the player added and removed (rewrite Phase 4 lane L2; written by hand
// in Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AOIUpdate (UpdateClaimsAOI), ClaimsBase 0xF9 sub 4 (u8), S→C [P] (the client dispatcher switches on sub - 1;
    /// reader FUN_142d00720): <c>{bool full update, list of claim records added, list of u64 claim ids removed}</c>. A
    /// full update replaces the client's list; a removal is only "left the area" (the site stays in My Sites).
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.UpdateClaimsAOI, Direction.ToClient)]
    public sealed class ClaimsUpdateClaimsAOI : ZoneMessage
    {
        /// <summary>A full update: the list replaces the client's.</summary>
        public bool Full { get; set; }
        public List<ClaimsRecord> Added { get; set; } = new();
        /// <summary>The ids of the sites removed.</summary>
        public List<ulong> Removed { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Full = reader.ReadBool();
            Added = reader.ReadRecords<ClaimsRecord>(ClaimsRecord.MinimumSize);
            Removed = reader.ReadList(r => r.ReadU64(), 8);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Full);
            writer.WriteRecords(Added);
            writer.WriteList(Removed, (w, v) => w.WriteU64(v));
        }
    }
}
