// The sub-opcodes of the ClaimReportSubmission family 0x56 (rewrite Phase 4 lane L2; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of ClaimReportSubmissionBase 0x56 (u16 sub, C→S only). Written by hand, next to the family's
    /// messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/ClaimReportSubmissionSub.cs</c>. The research trace's coverage table has the one sub the client
    /// sends (1, from the build site report window).
    /// </summary>
    public static class ClaimReportSubmissionSub
    {
        public const uint AddReport = 0x1;
    }
}
