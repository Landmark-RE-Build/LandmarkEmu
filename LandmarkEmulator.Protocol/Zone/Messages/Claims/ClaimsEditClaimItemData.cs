// Claims 0xF9 sub 9 (S→C): the selected site's record (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EditClaimItemData, ClaimsBase 0xF9 sub 9 (u8), S→C [P]: <c>{u64 id, bool is group, claim record}</c>. The client
    /// applies it to the site selected in Site Management (Build Site Management, the Special Access list); true would
    /// send it to the group dialog and the site's Info tab would stay on its defaults ("The Claim or Group",
    /// "Welcome!").
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.EditClaimItemData, Direction.ToClient)]
    public sealed class ClaimsEditClaimItemData : ZoneMessage
    {
        public ulong Id { get; set; }
        public bool IsGroup { get; set; }
        public ClaimsRecord Claim { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            IsGroup = reader.ReadBool();
            Claim = reader.ReadRecord<ClaimsRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteBool(IsGroup);
            writer.WriteRecord(Claim);
        }
    }
}
