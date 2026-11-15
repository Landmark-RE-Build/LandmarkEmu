// WorldEditingGoldenTests.cs: the send-site goldens of WorldEditingBase 0x10C (u32 sub), recorded on the code before the
// server's own packets of the family got their models (Phase 4 lane L7, commit A of the per-family recipe,
// docs/packets/recipe.md). The client's cursor packets stay raw (the pre-dispatch fast path, B5).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// WorldEditingBase 0x10C of Game/Construction/WorldEditing and VoxelDestruction, as whole wire packets in the order
    /// each player's next flush sends them:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/WorldEditing/World-Cursor.txt</c>: a builder's box cursor (sub 1) relayed to a viewer in
    ///     range and not to a player far away, the same cursor again (not resent), the viewer walking out of range (a Clear,
    ///     sub 0 flag 0, built by the server with the builder's header value), the far player walking into range (the last
    ///     cursor), and the builder leaving (a Clear for whoever saw the cursor);</item>
    ///   <item><c>World-PlayEffect.txt</c>: PlayEffect (8) {u32 clock, u32 effect, vec4 min, vec4 max} of a destroyed and a
    ///     healed area, for a player near it, one mid re-zone and one far away, the same effect again within a second (not
    ///     sent) and a second later.</item>
    /// </list>
    /// Each packet is queued with a cell update behind it where the order matters: the server's 0x10C packets go out
    /// ahead of the packets queued in the same tick.
    /// </summary>
    public sealed class WorldEditingGoldenTests
    {
        private const uint Zone = 0x7D7490;   // a landscape no other test uses
        private const ulong Builder = 0x7D74_9001, Viewer = 0x7D74_9002, Far = 0x7D74_9003;
        private const uint HeaderValue = 0x0102_0304;

        /// <summary>A box cursor (sub 1): u16 0x010C, u32 sub, u32 header value, {vec4 min, vec4 max, string, u64 guid}.</summary>
        private static byte[] Box(ulong guid, float x)
        {
            var bytes = new List<byte> { 0x0C, 0x01 };
            bytes.AddRange(BitConverter.GetBytes(1u));
            bytes.AddRange(BitConverter.GetBytes(HeaderValue));
            foreach (float f in new[] { x, 1f, 2f, 1f, x + 4f, 5f, 6f, 1f })
                bytes.AddRange(BitConverter.GetBytes(f));
            bytes.AddRange(BitConverter.GetBytes(3u));
            bytes.AddRange("abc"u8.ToArray());
            bytes.AddRange(BitConverter.GetBytes(guid));
            return bytes.ToArray();
        }

        private static WorldSession At(FakeWorld world, ulong guid, string name, float x)
        {
            WorldSession s = world.Session(guid, name);
            var character = s.CharacterForTests;
            character.PositionX = x;
            character.ZoneId = Zone;
            s.Player.LoadingScreenDown = true;
            PlayerManager.PlayersForTests.Add(s.Player);
            FakeWorld.Drain(s);
            return s;
        }

        private static void Record(StringBuilder text, string step, params WorldSession[] players)
        {
            text.Append($"{step}:\n");
            foreach (WorldSession p in players)
            {
                List<byte[]> sent = FakeWorld.Drain(p);
                text.Append($"  {p.Player.CharacterName}: {sent.Count} packet(s)\n");
                foreach (byte[] packet in sent)
                    text.Append($"    {Convert.ToHexString(packet)}\n");
            }
        }

        /// <summary>A queued packet behind the server's 0x10C packets of the same tick (a system line stands in for the
        /// cell updates), so the golden shows that they go out first.</summary>
        private static void QueueBehind(params WorldSession[] players)
        {
            foreach (WorldSession p in players)
                p.Send(ShowSystemMessage.Of(1, "queued"));
        }

        [Fact]
        public void World_Cursor_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession builder = At(world, Builder, "Builder", 0f), viewer = At(world, Viewer, "Viewer", 50f),
                far = At(world, Far, "Far", 1000f);
            var text = new StringBuilder();
            try
            {
                WorldEditing.Received(builder.Player, Box(Builder, 0f));
                QueueBehind(viewer);
                WorldEditing.Update();
                Record(text, "Box", builder, viewer, far);

                world.Advance(200);
                WorldEditing.Received(builder.Player, Box(Builder, 0f));
                WorldEditing.Update();
                Record(text, "SameBoxAgain", builder, viewer, far);

                viewer.LastPositionForTests = new Vector3(500f, 0f, 0f);
                world.Advance(1100);
                QueueBehind(viewer);
                WorldEditing.Update();
                Record(text, "ViewerLeaves", builder, viewer, far);

                far.LastPositionForTests = new Vector3(60f, 0f, 0f);
                world.Advance(1100);
                WorldEditing.Update();
                Record(text, "FarComesNear", builder, viewer, far);

                QueueBehind(far);
                WorldEditing.Forget(builder.Player);
                Record(text, "BuilderLeaves", builder, viewer, far);
            }
            finally
            {
                foreach (WorldSession s in new[] { builder, viewer, far })
                {
                    PlayerManager.PlayersForTests.Remove(s.Player);
                    WorldEditing.Forget(s.Player);
                }
            }
            Golden.MatchText("Packets/WorldEditing/World-Cursor", text.ToString(),
                "What each player is sent of a builder's WorldEditingBase 0x10C cursor: relays and the server's Clear (WorldEditingGoldenTests).");
        }

        [Fact]
        public void World_PlayEffect_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession near = At(world, Builder, "Near", 10f), rezoning = At(world, Viewer, "Rezoning", 20f),
                far = At(world, Far, "Far", 1000f);
            rezoning.Player.RezoneTarget = new Vector3(0f, 0f, 0f);
            const ulong Area = 0x7D74_90A1;
            var min = new Vector3(-2f, 0.5f, -3f);
            var max = new Vector3(2f, 4.25f, 3f);
            var text = new StringBuilder();
            try
            {
                world.Advance(1234);
                QueueBehind(near);
                VoxelDestruction.PlayEffect(Zone, Area, min, max, VoxelDestruction.VolumeDeleteEffect);
                Record(text, "Destroy", near, rezoning, far);

                world.Advance(500);
                VoxelDestruction.PlayEffect(Zone, Area, min, max, VoxelDestruction.VolumeDeleteEffect);
                Record(text, "DestroyAgainWithinASecond", near, rezoning, far);

                VoxelDestruction.PlayEffect(Zone, Area, min, max, VoxelDestruction.VolumeHealEffect);
                Record(text, "Heal", near, rezoning, far);

                world.Advance(1000);
                VoxelDestruction.PlayEffect(Zone, Area, min, max, VoxelDestruction.VolumeDeleteEffect);
                Record(text, "DestroyASecondLater", near, rezoning, far);
            }
            finally
            {
                rezoning.Player.RezoneTarget = null;
                foreach (WorldSession s in new[] { near, rezoning, far })
                    PlayerManager.PlayersForTests.Remove(s.Player);
            }
            Golden.MatchText("Packets/WorldEditing/World-PlayEffect", text.ToString(),
                "What each player is sent of WorldEditingBase 0x10C sub 8 PlayEffect (WorldEditingGoldenTests).");
        }
    }
}
