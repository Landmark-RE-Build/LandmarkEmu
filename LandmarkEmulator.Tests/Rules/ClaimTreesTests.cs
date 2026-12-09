using LandmarkEmulator.Database.Character.Model;
using LandmarkEmulator.Tests.Support;
using LandmarkEmulator.WorldServer.Game;
using LandmarkEmulator.WorldServer.Game.Terrain;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Trees inside a newly granted Pioneer / placed site (player report: trees still on the slab after grant;
    /// log showed SitePlaced clearing only a few nodes before the landscape census streamed the forest).
    /// </summary>
    public class ClaimTreesTests : IDisposable
    {
        private static int nextZone = 9800;
        private readonly uint zone = (uint)System.Threading.Interlocked.Increment(ref nextZone);
        private readonly FakeWorld world = new();
        private readonly List<ClaimModel> added = new();

        public ClaimTreesTests()
        {
            TerrainHeights.TestGround = (x, z, z0) => z0 == zone ? 1010f : null;
            TerrainHeights.TestStep = z0 => z0 == zone ? 2f : null;
            var rolled = (Dictionary<uint, string>)Private.Field(typeof(Gathering), "rolled");
            string generator = (string)typeof(Gathering).GetProperty("Generator", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            lock (rolled)
                rolled[zone] = generator;
        }

        public void Dispose()
        {
            TerrainHeights.TestGround = null;
            TerrainHeights.TestStep = null;
            var claims = (List<ClaimModel>)Private.Field(typeof(Claims), "claims");
            object sync = Private.Field(typeof(Claims), "sync");
            lock (sync)
                foreach (ClaimModel c in added)
                    claims.Remove(c);
            world.Dispose();
        }

        private ClaimModel AddClaim(Vector3 centreLocal, double halfXZ = 1050, double halfY = 900)
        {
            var g = TerrainEdits.ToGlobal(centreLocal);
            var claim = new ClaimModel
            {
                Id = 0xC1A1_0000ul + zone,
                OwnerGuid = 0x7100_0000_0000_00C1,
                Name = "tree-test",
                ZoneId = zone,
                MinX = g.X - halfXZ, MaxX = g.X + halfXZ,
                MinY = g.Y - halfY, MaxY = g.Y + halfY,
                MinZ = g.Z - halfXZ, MaxZ = g.Z + halfXZ,
                DefaultPermissions = 0x11F
            };
            var claims = (List<ClaimModel>)Private.Field(typeof(Claims), "claims");
            object sync = Private.Field(typeof(Claims), "sync");
            lock (sync)
                claims.Add(claim);
            added.Add(claim);
            return claim;
        }

        private static int StandingTreesInBox(uint zone, ClaimModel claim)
        {
            Type nodeClass = Private.Nested(typeof(Gathering), "Node");
            T Get<T>(object node, string member)
            {
                FieldInfo field = nodeClass.GetField(member);
                return (T)(field != null ? field.GetValue(node) : nodeClass.GetProperty(member)!.GetValue(node));
            }
            int count = 0;
            // Regions covering the claim (±105 m → a few 64 m cells).
            for (int rz = -3; rz <= 2; rz++)
                for (int rx = -3; rx <= 2; rx++)
                    foreach (object node in (IEnumerable)Private.Call(typeof(Gathering), "Region", zone, rx, rz))
                    {
                        if (!Get<bool>(node, "Standing"))
                            continue;
                        if (Get<object>(node, "Type").ToString() != "Tree")
                            continue;
                        var spawn = Get<LandmarkEmulator.WorldServer.Network.Message.Model.PlayerUpdateAddLightweightProp>(node, "Spawn");
                        var at = new Vector3(spawn.Position.X, spawn.Position.Y, spawn.Position.Z);
                        var g = TerrainEdits.ToGlobal(at);
                        if (g.X >= claim.MinX && g.X <= claim.MaxX && g.Z >= claim.MinZ && g.Z <= claim.MaxZ
                            && g.Y >= claim.MinY - 10 && g.Y <= claim.MaxY)
                            count++;
                    }
            return count;
        }

        [Fact]
        public void AfterAClaimExists_NewRegions_DoNotStandTreesInsideItsBox()
        {
            var centre = new Vector3(0f, 1010f, 0f);
            ClaimModel claim = AddClaim(centre);
            Assert.Equal(0, StandingTreesInBox(zone, claim));
        }

        [Fact]
        public void SitePlaced_AfterPrewarmedRegions_LeavesNoStandingTreesInTheBox()
        {
            var centre = new Vector3(0f, 1010f, 0f);
            // Pre-warm like ClearOfTrees before Grant: regions exist with trees, then the claim arrives.
            for (int rz = -2; rz <= 1; rz++)
                for (int rx = -2; rx <= 1; rx++)
                    Private.Call(typeof(Gathering), "Region", zone, rx, rz);

            ClaimModel claim = AddClaim(centre);
            Gathering.SitePlaced(zone, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            Assert.Equal(0, StandingTreesInBox(zone, claim));
        }

        [Fact]
        public void FirstCensusRoll_NoLongerRestoresTreesSitePlacedAlreadyCleared()
        {
            var centre = new Vector3(0f, 1010f, 0f);
            for (int rz = -2; rz <= 1; rz++)
                for (int rx = -2; rx <= 1; rx++)
                    Private.Call(typeof(Gathering), "Region", zone, rx, rz);

            ClaimModel claim = AddClaim(centre);
            Gathering.SitePlaced(zone, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            Assert.Equal(0, StandingTreesInBox(zone, claim));

            // What Install did on a first population roll before the 2026-12-09 fix: wipe every free-spot mark for the
            // landscape (including SitePlaced's), then re-apply SavedState so cleared trees stand again.
            var empty = (HashSet<ulong>)Private.Field(typeof(Gathering), "empty");
            var regions = (IDictionary)Private.Field(typeof(Gathering), "regions");
            object sync = Private.Field(typeof(Gathering), "sync");
            MethodInfo savedState = typeof(Gathering).GetMethod("SavedState", BindingFlags.NonPublic | BindingFlags.Static)!;
            MethodInfo unpack = typeof(Gathering).GetMethod("Unpack", BindingFlags.NonPublic | BindingFlags.Static)!;
            lock (sync)
            {
                empty.RemoveWhere(k =>
                {
                    var (z, _, _) = ((uint, int, int))unpack.Invoke(null, new object[] { (long)(k >> 8) })!;
                    return z == zone;
                });
                foreach (DictionaryEntry entry in regions)
                {
                    var (z, _, _) = ((uint, int, int))unpack.Invoke(null, new object[] { entry.Key })!;
                    if (z != zone)
                        continue;
                    foreach (object node in (Array)entry.Value!)
                    {
                        DateTime at = (DateTime)savedState.Invoke(null, new[] { node })!;
                        node.GetType().GetField("RegrowsAt")!.SetValue(node, at);
                    }
                }
            }
            Assert.True(StandingTreesInBox(zone, claim) > 0, "precondition: the old Install wipe stood claim trees again");

            // Install now ends with SitePlaced for each claim on the landscape.
            Gathering.SitePlaced(zone, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            Assert.Equal(0, StandingTreesInBox(zone, claim));
        }
    }
}
