// DefsVerbTests.cs: the parser's `defs` verb end to end (rewrite step S3; docs/refactor-plan.md, "Static data"):
// export, build, schema and verify run from the command line on scratch folders and give the shipped dumps back.

using ParserProgram = LandmarkEmulator.Parser.Parser;

namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// <see cref="ParserProgram.RunDefs"/> as the command line runs it (<c>Parser defs ...</c>): exit codes, the files each command
    /// writes, and the usage errors. The work itself is tested in <see cref="CapturedDefinitionsTests"/>.
    /// </summary>
    public sealed class DefsVerbTests
    {
        private static string Dumps => PacketDumps.Folder;

        [Fact]
        public void ExportBuildSchemaVerify_FromTheCommandLine()
        {
            using var scratch = new CapturedDefinitionsTests.Scratch();
            string definitions = Path.Combine(scratch.Root, "definitions"), built = Path.Combine(scratch.Root, "built"),
                schemas = Path.Combine(scratch.Root, "schemas");

            Assert.Equal(0, ParserProgram.RunDefs(new[] { "defs", "export", "--dumps", Dumps, "--out", definitions }));
            Assert.True(File.Exists(Path.Combine(definitions, ItemsKind.CapturedFile)));
            Assert.True(File.Exists(Path.Combine(definitions, ItemBlockCacheFile.FileName)));

            Assert.Equal(0, ParserProgram.RunDefs(new[] { "defs", "build", "--in", definitions, "--out", built }));
            foreach (CapturedDump dump in CapturedDumps.Dumps)
                Assert.Equal(File.ReadAllBytes(Path.Combine(Dumps, dump.FileName)), File.ReadAllBytes(Path.Combine(built, dump.FileName)));

            Assert.Equal(0, ParserProgram.RunDefs(new[] { "defs", "schema", "--out", schemas }));
            Assert.Equal(DefinitionKinds.Default.Count, Directory.GetFiles(schemas, "*.schema.json").Length);

            // Without a manifest the folder does not verify; written by verify itself, it does (both ways with the dumps).
            Assert.Equal(1, ParserProgram.RunDefs(new[] { "defs", "verify", "--in", definitions }));
            Assert.Equal(0, ParserProgram.RunDefs(new[] { "defs", "verify", "--in", definitions, "--dumps", Dumps, "--schemas", schemas,
                "--write-manifest", "--baseline", "2026-11-12.1" }));
            Assert.Equal("2026-11-12.1", new FileDefinitionSource(definitions).ReadManifest().BaselineVersion);
            Assert.Equal(0, ParserProgram.RunDefs(new[] { "defs", "verify", "--in", definitions, "--dumps", Dumps, "--schemas", schemas }));
        }

        [Fact]
        public void UsageErrors_ExitWith2()
        {
            Assert.Equal(2, ParserProgram.RunDefs(new[] { "defs" }));
            Assert.Equal(0, ParserProgram.RunDefs(new[] { "defs", "--help" }));
            Assert.Equal(2, ParserProgram.RunDefs(new[] { "defs", "frobnicate" }));
            Assert.Equal(2, ParserProgram.RunDefs(new[] { "defs", "build", "--in", "x" }));                 // --out is required
            Assert.Equal(2, ParserProgram.RunDefs(new[] { "defs", "export", "--bogus", "x" }));
            Assert.Equal(2, ParserProgram.RunDefs(new[] { "defs", "export", "--out" }));                   // a value is missing
            Assert.Equal(2, ParserProgram.RunDefs(new[] { "defs", "verify", "--baseline", "2026-11-12.1" })); // only with --write-manifest
        }

        [Fact]
        public void AMissingDumpFolder_FailsWith1()
        {
            using var scratch = new CapturedDefinitionsTests.Scratch();
            Assert.Equal(1, ParserProgram.RunDefs(new[] { "defs", "export", "--dumps", Path.Combine(scratch.Root, "none"), "--out", scratch.Root }));
        }
    }
}
