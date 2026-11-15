// ReportsGoldenTests.cs: the request goldens of the two player report families, BugSubmission 0x55 and
// ClaimReportSubmission 0x56 (u16 sub, client to server), recorded on the code before the families got their models
// (rewrite Phase 4 lane L2, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What Game/Operations/Reports does with each report fed through the receive path. Nothing is sent to the client
    /// (it shows "Your bug has been submitted!" on its own), so each golden records what the server keeps: the report
    /// files written under <c>Reports/&lt;kind&gt;/</c>, each file's text with the date of its header line masked (the
    /// report files stay on the real clock, docs/refactor-plan.md "Determinism"), then every packet the player was sent.
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/BugSubmission/World-Request-&lt;case&gt;.txt</c>: AddBug (sub 1) {u32, string, u32,
    ///     string document} with an XML document, one without any, one with two documents (the last is kept), a forged
    ///     length, an empty body, an over-long document, a sub the server does not keep, a packet without a sub, and a
    ///     third report within the minute (refused by the rate limit after two).</item>
    ///   <item><c>Golden/Packets/ClaimReportSubmission/World-Request-&lt;case&gt;.txt</c>: AddReport (sub 1) the same way,
    ///     from a player standing on a build site and from one off every site.</item>
    /// </list>
    /// </summary>
    public sealed class ReportsGoldenTests
    {
        private const ulong Reporter = 0x7DC0_0001, SiteOwner = 0x7DC0_0002;
        private const ulong Site = 0x7DC5_0001;

        private static byte[] Packet(ZoneMessageOpcode family, ushort sub, byte[] body)
            => ZoneWire.Of(family, BitConverter.GetBytes(sub).Concat(body).ToArray());

        /// <summary>A report body as the client writes it (FUN_14306db00): u32, string, u32, string document.</summary>
        private static byte[] Body(string document, string first = "Landmark")
            => new Layout().U32(1).Str(first).U32(2).Str(document).ToArray();

        public static IEnumerable<object[]> Bugs => new[]
        {
            "Xml", "NoXml", "TwoDocuments", "ForgedLength", "Empty", "Long", "OtherSub", "NoSub", "RateLimit",
        }.Select(c => new object[] { c });

        public static IEnumerable<object[]> Sites => new[] { "OnSite", "OffSite", "Empty", "OtherSub" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Bugs))]
        public void World_BugRequest_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = scene.AddPlayer(Reporter, "Reporter", TickScene.GroundCentre);
            FakeWorld.Drain(player);
            string folder = Clear("bugs");
            var kept = new StringBuilder();
            void Bug(ushort sub, byte[] body)
            {
                // Each report's files are taken at once: two reports in the same second share a file name.
                FakeWorld.Feed(player, Packet(ZoneMessageOpcode.BugSubmissionBase, sub, body));
                kept.Append(Kept(folder, player));
                Clear("bugs");
            }
            switch (name)
            {
                case "Xml": Bug(1, Body("<BugSubmission Category=\"Art\" BugDescription=\"A floating tree\"/>")); break;
                case "NoXml": Bug(1, Body("no document here")); break;
                case "TwoDocuments": Bug(1, Body("<Second/>", first: "<First/>")); break;
                case "ForgedLength": Bug(1, new Layout().U32(1).U32(0x7FFF_FFFF).Raw((byte)'<').U32(3).ToArray()); break;
                case "Empty": Bug(1, Array.Empty<byte>()); break;
                case "Long": Bug(1, Body("<B>" + new string('x', 70 * 1024) + "</B>")); break;
                case "OtherSub": Bug(2, Body("<BugSubmission/>")); break;
                case "NoSub":
                    FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.BugSubmissionBase, new byte[] { 1 }));
                    kept.Append(Kept(folder, player));
                    break;
                case "RateLimit":
                    for (int i = 0; i < 3; i++)
                        Bug(1, Body($"<Report Number=\"{i}\"/>"));
                    break;
                default: throw new ArgumentException(name);
            }
            Golden.MatchText($"Packets/BugSubmission/World-Request-{name}", kept.ToString(),
                $"BugSubmission 0x55 from the client, case {name}: the report files kept, then the packets sent (ReportsGoldenTests).");
        }

        [Theory]
        [MemberData(nameof(Sites))]
        public void World_SiteReportRequest_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            Vector3 at = name == "OffSite" ? TickScene.GroundCentre + new Vector3(400f, 0f, 0f) : TickScene.GroundCentre;
            WorldSession player = scene.AddPlayer(Reporter, "Reporter", at);
            FakeWorld.Drain(player);
            var g = TerrainEdits.ToGlobal(TickScene.GroundCentre);
            var claim = new ClaimModel
            {
                Id = Site, ZoneId = TickScene.Zone, OwnerGuid = SiteOwner, Name = "Reported Site",
                MinX = g.X - 1050, MaxX = g.X + 1050, MinY = g.Y - 900, MaxY = g.Y + 900, MinZ = g.Z - 1050, MaxZ = g.Z + 1050,
            };
            lock (Private.Field(typeof(Claims), "sync"))
                ((List<ClaimModel>)Private.Field(typeof(Claims), "claims")).Add(claim);
            string folder = Clear("sites");
            void Report(ushort sub, byte[] body) => FakeWorld.Feed(player, Packet(ZoneMessageOpcode.ClaimReportSubmissionBase, sub, body));
            switch (name)
            {
                case "OnSite": case "OffSite": Report(1, Body("<ClaimReport ReportDescription=\"Rude words\"/>")); break;
                case "Empty": Report(1, Array.Empty<byte>()); break;
                case "OtherSub": Report(3, Body("<ClaimReport/>")); break;
                default: throw new ArgumentException(name);
            }
            Golden.MatchText($"Packets/ClaimReportSubmission/World-Request-{name}", Kept(folder, player),
                $"ClaimReportSubmission 0x56 from the client, case {name}: the report files kept, then the packets sent (ReportsGoldenTests).");
        }

        /// <summary>The report folder of <paramref name="kind"/>, emptied (other tests and the sweep write there too).</summary>
        private static string Clear(string kind)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "Reports", kind);
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
            return folder;
        }

        /// <summary>
        /// Every report file in <paramref name="folder"/> (by name: the files are named by the second they were written,
        /// then the character), its header's date masked; then the packets the player was sent.
        /// </summary>
        private static string Kept(string folder, WorldSession player)
        {
            var text = new StringBuilder();
            string[] files = Directory.Exists(folder) ? Directory.GetFiles(folder).OrderBy(f => f, StringComparer.Ordinal).ToArray() : Array.Empty<string>();
            text.AppendLine($"files: {files.Length}");
            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                text.AppendLine($"file *_{name[(name.IndexOf('_') + 1)..]}");
                foreach (string line in File.ReadAllText(file).Replace("\r\n", "\n").Split('\n'))
                {
                    int report = line.IndexOf(" report, ", StringComparison.Ordinal);
                    string shown = line.StartsWith("<!-- ", StringComparison.Ordinal) && report > 0 ? line[..(report + 9)] + "<date>" : line;
                    text.AppendLine(shown.Length > 200 ? $"{shown[..200]}... ({shown.Length} characters)" : shown);
                }
            }
            foreach (byte[] packet in FakeWorld.Drain(player))
                text.AppendLine("packet " + Convert.ToHexString(packet));
            return text.ToString();
        }
    }
}
