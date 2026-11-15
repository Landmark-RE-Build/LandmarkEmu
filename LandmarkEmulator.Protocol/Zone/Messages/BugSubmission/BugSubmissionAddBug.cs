// BugSubmissionBase 0x55 sub 1 (C→S): the bug report window's report (rewrite Phase 4 lane L2; the server took the
// legacy SubRequest16 body and searched it in Game/Operations/Reports.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AddBug, BugSubmissionBase 0x55 sub 1 (u16), C→S [P]: sent by the bug report window (Lua Ui.OnBugReportUiSubmit →
    /// FUN_14306f260; header u16 base + u16 sub, FUN_14306db00). Layout <c>{u32, string, u32, string document}</c>: the
    /// document is a TinyXML <c>&lt;BugSubmission Category=".." BugDescription=".."/&gt;</c> plus what the client adds
    /// about itself (FUN_14306e820); the other three fields are not traced [?]. The client shows "Your bug has been
    /// submitted!" on its own; nothing is answered.
    /// <para>The server keeps the body whole (<see cref="Body"/>): Game.Operations.Reports takes the document as the last
    /// length-prefixed string in it that starts with '&lt;', and saves the body as hex when there is none, so any body
    /// reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.BugSubmission, BugSubmissionSub.AddBug, Direction.ToServer)]
    public sealed class BugSubmissionAddBug : ZoneMessage
    {
        /// <summary>The whole body after the header, <c>{u32, string, u32, string document}</c> as the client writes it.</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
