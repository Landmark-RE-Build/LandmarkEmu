// LanesTests.cs: the lane ownership tables of the rework (rewrite step W0.8; docs/refactor-plan.md "The lanes"). The full
// checks (every tracked file has one row, a lane branch edits only its own files) are tools/refactor/lane_check.py's;
// these keep what the tests themselves read from the tables right.
namespace LandmarkEmulator.Tests.Architecture
{
    public class LanesTests
    {
        [Fact]
        public void TheLaneList_HasOnlyKnownLanesAndRepositoryPaths()
        {
            Assert.True(Lanes.Files.Count > 2000, $"{Lanes.Files.Count} files in {Lanes.ListFile}");
            Assert.Empty(Lanes.Files.Where(f => !Lanes.Order.Contains(f.Value)).Select(f => $"{f.Key}: {f.Value}"));
            Assert.Empty(Lanes.Files.Keys.Where(p => p.StartsWith('/') || p.Contains('\\') || p.Contains(':')
                || p.Split('/').Contains("..")));
            // Every work lane owns files; the tables would be wrong otherwise.
            Assert.Empty(Lanes.Order.Except(Lanes.Files.Values));
        }

        [Theory]
        [InlineData("LandmarkEmulator.WorldServer/Game/Sites/Claims.cs", "L2")]
        [InlineData("LandmarkEmulator.WorldServer/Game/Social/Groups.cs", "L1a")]
        [InlineData("LandmarkEmulator.WorldServer/Game/Social/Chat.cs", "L1b")]
        [InlineData("LandmarkEmulator.WorldServer/Network/WorldSession.cs", "core")]
        [InlineData("LandmarkEmulator.WorldServer/Game/Entities/Player.cs", "core")]
        [InlineData("LandmarkEmulator.Protocol/Zone/ZoneFamilies.cs", "core")]
        [InlineData("LandmarkEmulator.WorldServer/Network/Handlers/Core/CommandHandler.cs", "L13")]
        [InlineData("LandmarkEmulator.WorldServer/Network/Handlers/Social/FriendHandler.cs", "L1a")]
        public void AListedFile_HasItsRow(string path, string lane) => Assert.Equal(lane, Lanes.Of(path));

        [Theory]
        // A new partial file of a listed class: the stem's lane.
        [InlineData("LandmarkEmulator.WorldServer/Game/Social/Groups.Invites.cs", "L1a")]
        [InlineData("LandmarkEmulator.WorldServer/Game/Npc/LootPinatas.Owners.cs", "L3")]
        // A new file of a folder: the lane that owns most of the folder.
        [InlineData("LandmarkEmulator.WorldServer/Game/Social/SomethingNew.cs", "L1b")]
        [InlineData("LandmarkEmulator.WorldServer/Game/Sites/SomethingNew.cs", "L2")]
        // A new folder: the nearest listed folder's lane.
        [InlineData("LandmarkEmulator.WorldServer/Game/Combat/NewPart/NewFile.cs", "L9")]
        // A brand-new folder with a one-lane folder row (core step 3): the row's lane, not the parent folder's majority.
        [InlineData("LandmarkEmulator.Tests/Golden/Packets/KeepAlive/README.md", "L12")]
        [InlineData("LandmarkEmulator.Tests/Golden/Packets/Projectile/README.md", "L9")]
        [InlineData("LandmarkEmulator.Protocol/Zone/Messages/Projectile/ProjectileCreate.cs", "L9")]
        public void ANewFile_GetsItsFoldersLane(string path, string lane) => Assert.Equal(lane, Lanes.Of(path));

        [Fact]
        public void EveryNewFormModel_HasAnOwnerRow()
        {
            // One owner per (base, sub, direction): a new model whose packet the owners table lacks needs its row first,
            // in packet-owners.tsv or in its lane's own packet-owners.d/<lane>.tsv (PacketOwners). The direction must be
            // the model's own: "-" is the direction of a Both model only, never a wildcard (Phase 4 core step 3: a wrong
            // "-" row let a one-way model pass).
            var rows = new HashSet<(string Base, string Sub, string Dir)>();
            foreach (PacketOwners.Row row in PacketOwners.All)
            {
                string[] c = row.Columns;
                Assert.True(c.Length == 8, $"{row.File}: {string.Join("\t", c)}");
                Assert.Contains(c[5], Lanes.Order);
                Assert.True(rows.Add((c[0], c[2], c[4])), $"{row.File}: {c[0]} sub {c[2]} {c[4]} is listed twice");
            }
            var missing = new List<string>();
            int models = 0;
            foreach (Type type in ProtocolAssembly.Assembly.GetTypes())
            {
                foreach (ZoneMessageAttribute attribute in type.GetCustomAttributes<ZoneMessageAttribute>())
                {
                    if (attribute.IsLegacy())
                        continue;
                    models++;
                    string family = $"0x{(ushort)attribute.Family:X}";
                    string dir = attribute.Direction == Direction.ToClient ? "S>C" : attribute.Direction == Direction.ToServer ? "C>S" : "-";
                    bool found = attribute.Sub is uint sub
                        ? rows.Contains((family, $"0x{sub:X}", dir))
                        : rows.Contains((family, "-", dir)) || rows.Contains((family, "0x0", dir));
                    if (!found)
                        missing.Add($"{type.Name}: {attribute.Family} sub {attribute.Sub?.ToString("X") ?? "-"} {dir}");
                }
            }
            Assert.True(models >= 5, $"{models} new-form models found");
            Assert.Empty(missing);
        }

        /// <summary>
        /// A lane's own packet-owner file (<c>packet-owners.d/&lt;lane&gt;.tsv</c>) holds only that lane's rows and no family
        /// row; lane_check.py checks the rest of its rules (a base the lane owns a row of, one lane per (base, sub)).
        /// </summary>
        [Fact]
        public void ALanesOwnerFile_HoldsOnlyItsOwnSubRows()
        {
            var wrong = new List<string>();
            List<PacketOwners.Row> laneRows = PacketOwners.All.Where(r => r.File != PacketOwners.MainFile).ToList();
            foreach (PacketOwners.Row row in laneRows)
            {
                string lane = Path.GetFileNameWithoutExtension(row.File);
                if (!Lanes.Order.Contains(lane) || lane == "core")
                    wrong.Add($"{row.File}: not a work lane's file");
                else if (row.Owner != lane || row.Sub == "*")
                    wrong.Add($"{row.File}: {row.Base} sub {row.Sub} {row.Direction} owner {row.Owner}");
            }
            Assert.Empty(wrong);
            // The rows the wave A lanes asked for are there (the reader must see the files).
            Assert.True(laneRows.Count >= 34, $"{laneRows.Count} packet-owners.d rows");
        }
    }
}
