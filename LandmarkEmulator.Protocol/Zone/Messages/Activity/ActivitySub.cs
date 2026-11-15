// The sub-opcodes of the Activity family 0xA0 the server uses (rewrite Phase 4 lane L12; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The subs of ActivityBase 0xA0 (u8 sub). Written by hand, next to the family's messages: the client's packet-id
    /// tables do not list this family, so tools/refactor/zone_subs.py generates no <c>Zone/Subs/ActivitySub.cs</c>. The
    /// coverage table (Tests/Data/client-subs-695.tsv) has sub 1 both ways (the client's ActivityPacket* classes, told
    /// apart by the kind byte after the sub) and sub 2 (ScheduledActivityPacketListOfActivities, S→C).
    /// </summary>
    public static class ActivitySub
    {
        public const uint Activity = 0x1;
        public const uint ScheduledActivity = 0x2;
    }
}
