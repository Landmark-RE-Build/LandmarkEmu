// The sub-opcodes of the BugSubmission family 0x55 (rewrite Phase 4 lane L2; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of BugSubmissionBase 0x55 (u16 sub, C→S only). Written by hand, next to the family's messages:
    /// the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/BugSubmissionSub.cs</c>. The research trace's coverage table has the one sub the client sends (1,
    /// from the bug report window).
    /// </summary>
    public static class BugSubmissionSub
    {
        public const uint AddBug = 0x1;
    }
}
