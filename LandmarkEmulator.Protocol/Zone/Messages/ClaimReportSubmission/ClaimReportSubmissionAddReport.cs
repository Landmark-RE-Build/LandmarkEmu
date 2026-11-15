// ClaimReportSubmissionBase 0x56 sub 1 (C→S): a player's report of a build site (rewrite Phase 4 lane L2; the server
// took the legacy SubRequest16 body and searched it in Game/Operations/Reports.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AddReport, ClaimReportSubmissionBase 0x56 sub 1 (u16), C→S [P]: sent by the build site report window (Lua
    /// Ui.OnClaimReportUiSubmit → FUN_14306f5e0, only inside a claim), written the way BugSubmission's AddBug is:
    /// <c>{u32, string, u32, string document}</c> with a <c>&lt;ClaimReport ReportDescription=".."/&gt;</c> document; the
    /// other three fields are not traced [?]. Nothing is answered.
    /// <para>The server keeps the body whole (<see cref="Body"/>) and finds the document in it as for a bug report
    /// (Game.Operations.Reports), so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimReportSubmission, ClaimReportSubmissionSub.AddReport, Direction.ToServer)]
    public sealed class ClaimReportSubmissionAddReport : ZoneMessage
    {
        /// <summary>The whole body after the header, <c>{u32, string, u32, string document}</c> as the client writes it.</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
