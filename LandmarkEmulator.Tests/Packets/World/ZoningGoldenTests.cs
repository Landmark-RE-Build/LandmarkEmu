// ZoningGoldenTests.cs: the send-site goldens of the packets that move a player (SendZoneDetails 0x2E, no sub;
// ClientUpdate 0x29 sub 0xC TeleportToLocation) and of the PlayerUpdate 0x26 entity subs lane L11 owns (0x1
// RemovePlayer, 0x62 AddLightweightProp, 0x63 LightweightToFullProp), recorded on the code before they got their
// new-form models (rewrite Phase 4 lane L11, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/SendZoneDetails/Body-&lt;case&gt;.hex</c>: <see cref="Landscapes.ZoneDetailsOf"/>, the body
    ///     of the live 406 capture (406, a zone the table lacks) and of a landscape of the table (407, its own values
    ///     swapped in); <c>World-Rezone-&lt;case&gt;.hex</c>: what a re-zone queues, in its order (ClientBeginZoning,
    ///     SendZoneDetails, the changed-cell manifest), on the same landscape and onto 407.</item>
    ///   <item><c>Golden/Packets/ClientUpdate/L11-TeleportToLocation-&lt;case&gt;.hex</c>: a short move
    ///     (<see cref="Teleport.To"/>) with the default facing, with a facing and an ignored teleporter, and snapped to
    ///     the ground.</item>
    ///   <item><c>Golden/Packets/PlayerUpdate/L11-&lt;case&gt;.hex</c>: RemovePlayer, AddLightweightProp (defaults and every
    ///     field set) and LightweightToFullProp (the default disposition and a neutral one), each queued alone;
    ///     <c>L11-SafeEjectEnd.hex</c>: the UpdateCharacterStateDelta (sub 0x51) that ends a launch.</item>
    /// </list>
    /// The re-zones and moves run on a <see cref="TickScene"/> landscape (its ground, the in-process environment server
    /// the manifest asks).
    /// </summary>
    public sealed class ZoningGoldenTests
    {
        private const ulong Me = 0x7D11_0101;
        private const uint Landscape = 407;

        /// <summary>
        /// Runs <paramref name="use"/> with landscape 407 in the landscape table, as the default world
        /// (<see cref="AsDefaultWorld"/>), and puts the table back.
        /// </summary>
        private static void WithLandscape(Action use)
        {
            var zones = (Dictionary<uint, Landscapes.Zone>)Private.Field(typeof(Landscapes), "zones");
            var before = new Dictionary<uint, Landscapes.Zone>(zones);
            zones[Landscape] = new Landscapes.Zone
            {
                Id = Landscape, Continent = 436, NameText = 561_407, OriginMetres = new Vector3(100f, 0f, -200f),
                Extents = new Vector3(4096f, 2048f, 4096f), NewbieZone = true, BiomeBitmap = "Island_Biome.bmp",
            };
            try
            {
                AsDefaultWorld(use);
            }
            finally
            {
                zones.Clear();
                foreach (var pair in before)
                    zones[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// Runs <paramref name="use"/> as the default world: the world configuration is a default
        /// <see cref="WorldServerConfiguration"/> (WorldNameId 560916, no ClientWorldId, so client world 2), and
        /// <see cref="Landscapes.WorldId"/> / <see cref="Landscapes.WorldNameText"/>, which keep the first value they work
        /// out, are worked out from it; the configuration and both cached values are put back after. The SendZoneDetails
        /// goldens hold this world's ids, so they no longer depend on which test reached those values first (run alone,
        /// with no configuration loaded, the name text would be 560912).
        /// </summary>
        private static void AsDefaultWorld(Action use)
        {
            FieldInfo worldId = typeof(Landscapes).GetField("worldId", BindingFlags.Static | BindingFlags.NonPublic)!;
            FieldInfo worldNameText = typeof(Landscapes).GetField("worldNameText", BindingFlags.Static | BindingFlags.NonPublic)!;
            object idBefore = worldId.GetValue(null), nameBefore = worldNameText.GetValue(null);
            WorldServerConfiguration configBefore = WorldConfig.Current;
            try
            {
                FakeWorld.SetConfig(new WorldServerConfiguration());
                worldId.SetValue(null, null);
                worldNameText.SetValue(null, null);
                _ = Landscapes.WorldId;
                _ = Landscapes.WorldNameText;
                use();
            }
            finally
            {
                FakeWorld.SetConfig(configBefore);
                worldId.SetValue(null, idBefore);
                worldNameText.SetValue(null, nameBefore);
            }
        }

        [Fact]
        public void ZoneDetails_Bodies_MatchTheGolden()
        {
            // The descriptions are the recorded files' header lines, named after the byte builder they were recorded with.
            WithLandscape(() =>
            {
                Golden.Match("Packets/SendZoneDetails/Body-406", ZonePacket.Of(Landscapes.ZoneDetailsOf(406)).Data,
                    "Landscapes.ZoneDetailsOf(406): the live capture's SendZoneDetails body (ZoningGoldenTests).");
                Golden.Match("Packets/SendZoneDetails/Body-Unknown", ZonePacket.Of(Landscapes.ZoneDetailsOf(9_999)).Data,
                    "Landscapes.ZoneDetailsOf a zone the landscape table lacks (ZoningGoldenTests).");
                Golden.Match("Packets/SendZoneDetails/Body-407", ZonePacket.Of(Landscapes.ZoneDetailsOf(Landscape)).Data,
                    "Landscapes.ZoneDetailsOf landscape 407 with its own values swapped in (ZoningGoldenTests).");
            });
        }

        public static IEnumerable<object[]> RezoneCases => new[] { "SameLandscape", "OtherLandscape", "Facing" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(RezoneCases))]
        public void Rezone_MatchesTheGolden(string name)
        {
            WithLandscape(() =>
            {
                using var scene = new TickScene();
                using IDisposable database = PlayerGoldenDatabase.Use();
                WorldSession me = scene.AddPlayer(Me, "Zoner", TickScene.GroundCentre);
                FakeWorld.Drain(me);
                var to = new Vector3(250f, 1100f, -75f);
                switch (name)
                {
                    case "SameLandscape": Teleport.Rezone(me.Player, to); break;
                    case "OtherLandscape": Teleport.Rezone(me.Player, to, Landscape, announceZoneChange: true); break;
                    case "Facing": Teleport.Rezone(me.Player, to, facing: Quaternion.CreateFromYawPitchRoll(0.75f, 0f, 0f)); break;
                    default: throw new ArgumentException(name);
                }
                Golden.MatchPackets($"Packets/SendZoneDetails/World-Rezone-{name}", FakeWorld.Drain(me),
                    $"What a re-zone queues, in its order (ClientBeginZoning, SendZoneDetails, ...), case {name} (ZoningGoldenTests).");
            });
        }

        public static IEnumerable<object[]> MoveCases => new[] { "Plain", "FacingIgnore", "Snapped" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(MoveCases))]
        public void TeleportToLocation_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession me = scene.AddPlayer(Me, "Mover", TickScene.GroundCentre);
            FakeWorld.Drain(me);
            Vector3 near = me.Player.Position + new Vector3(10f, 0.5f, -6f);
            switch (name)
            {
                case "Plain": Teleport.To(me.Player, near, snapToGround: false); break;
                case "FacingIgnore":
                    Teleport.To(me.Player, near, snapToGround: false, loadingScreen: false, facing: Quaternion.CreateFromYawPitchRoll(-1.25f, 0f, 0f),
                        ignoreTeleporter: 0x6600_0000_0000_0042ul, ignoreMs: 1500);
                    break;
                case "Snapped": Teleport.To(me.Player, near, snapToGround: true, loadingScreen: false); break;
                default: throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/ClientUpdate/L11-TeleportToLocation-{name}", FakeWorld.Drain(me),
                $"ClientUpdate 0x29 sub 0xC TeleportToLocation of a short move, case {name} (ZoningGoldenTests).");
        }

        public static IEnumerable<object[]> EntityCases => new[]
        {
            "RemovePlayer", "AddLightweightProp-Default", "AddLightweightProp-Full", "LightweightToFullProp-Default",
            "LightweightToFullProp-Neutral",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(EntityCases))]
        public void EntityPackets_MatchTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession me = world.Session(Me, "Viewer");
            FakeWorld.Drain(me);
            IWritable message = name switch
            {
                "RemovePlayer" => new PlayerUpdateRemovePlayer { Guid = 0x2B00_0000_0000_03E8 },
                "AddLightweightProp-Default" => new PlayerUpdateAddLightweightProp { Guid = 0x2B00_0000_0000_03E9, TransientId = 77 },
                "AddLightweightProp-Full" => new PlayerUpdateAddLightweightProp
                {
                    Guid = 0x4000_0000_0000_1234, TransientId = 0x1_2345, Name = "Crate", NameId = 512_345, ShowName = true,
                    Collidable = false, ControlMode = 2, Profile = 207, Enabled = false, ModelId = 1881,
                    Position = new Vector4(12.5f, 1003.25f, -88f, 1f), Rotation = new Vector4(0f, 0.38268343f, 0f, 0.9238795f),
                    Scale = new Vector4(1.5f, 1.5f, 1.5f, 1f), OwnerGuid = 0x7D11_0101, TintAlias = "GlobalTint_Coral",
                    AreaGuid = 0x5500_0000_0000_0007, StaticAreaId = 31, GroupGuid = 0x6600_0000_0000_0042,
                    SpawnAnimations = new uint[] { 848, 849 },
                },
                "LightweightToFullProp-Default" => new PlayerUpdateLightweightToFullProp { TransientId = 77 },
                "LightweightToFullProp-Neutral" => new PlayerUpdateLightweightToFullProp { TransientId = 0x1_2345, Disposition = 1 },
                _ => throw new ArgumentException(name),
            };
            me.EnqueueMessage(message);
            Golden.MatchPackets($"Packets/PlayerUpdate/L11-{name}", FakeWorld.Drain(me),
                $"PlayerUpdate 0x26 {name} queued alone, as the entity streams send it (ZoningGoldenTests).");
        }

        /// <summary>
        /// The end of a launch (<see cref="SafeEject.End"/> after the client's SafeEject report): PlayerUpdate 0x26 sub
        /// 0x51 UpdateCharacterStateDelta to the player only, clearing entity state bit 26 at once; a second End has
        /// nothing left to end and sends nothing.
        /// </summary>
        [Fact]
        public void SafeEjectEnd_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession me = world.Session(Me, "Launched");
            FakeWorld.Drain(me);
            SafeEject.Report(me.Player, 1);
            Assert.True(SafeEject.End(me.Player, "test"));
            Assert.False(SafeEject.End(me.Player, "test again"));
            Golden.MatchPackets("Packets/PlayerUpdate/L11-SafeEjectEnd", FakeWorld.Drain(me),
                "PlayerUpdate 0x26 sub 0x51 UpdateCharacterStateDelta that ends a launch: set 0, clear bit 26, time 0 (ZoningGoldenTests).");
        }
    }
}
