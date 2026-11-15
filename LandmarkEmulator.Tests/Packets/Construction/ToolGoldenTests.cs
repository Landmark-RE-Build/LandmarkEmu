// ToolGoldenTests.cs: the send-site and request goldens of ToolBase 0x117 (u8 sub), recorded on the code before the
// family got its models (Phase 4 lane L7, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// ToolBase 0x117 (u8 sub) of Game/Construction/Building, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Tool/World-Activate.txt</c>: the build tool the server remembers after each Activate (1)
    ///     {u8 by item, u32 item, u32 tool} fed through the receive path (by tool, by item, an over-long body, a short body,
    ///     an empty one, an unknown sub), with what the sender was sent;</item>
    ///   <item><c>World-UndoStack.hex</c>: UndoStackChange (2) {u32 undo, u32 redo, u32 n × str} after two remembered prop
    ///     moves, then after an undo and a redo the server refuses (the prop is gone; VoxelConstruction sub 3).</item>
    /// </list>
    /// </summary>
    public sealed class ToolGoldenTests
    {
        private const ulong Builder = 0x7D70_0001;

        private static byte[] Wire(byte sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.ToolBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] Activate(byte byItem, uint item, uint tool)
            => new[] { byItem }.Concat(BitConverter.GetBytes(item)).Concat(BitConverter.GetBytes(tool)).ToArray();

        [Fact]
        public void World_Activate_MatchesTheGolden()
        {
            var cases = new (string Name, byte Sub, byte[] Body)[]
            {
                ("ByTool", 1, Activate(0, 0, 10)),
                ("ByItem", 1, Activate(1, 0x1234, 0)),
                ("Trailing", 1, Activate(0, 0, 6).Concat(new byte[] { 9, 9, 9 }).ToArray()),
                ("Short", 1, Activate(0, 0, 3).Take(8).ToArray()),
                ("Empty", 1, Array.Empty<byte>()),
                ("UnknownSub", 3, Activate(0, 0, 5)),
            };
            var text = new StringBuilder();
            using var world = new FakeWorld(deterministic: true);
            WorldSession builder = world.Session(Builder, "Builder");
            FakeWorld.Drain(builder);
            foreach ((string name, byte sub, byte[] body) in cases)
            {
                FakeWorld.FeedUnchecked(builder, Wire(sub, body));
                List<byte[]> sent = FakeWorld.Drain(builder);
                text.Append($"{name}: tool {Building.ActiveTool(builder.Player)}, {sent.Count} packet(s)\n");
                foreach (byte[] packet in sent)
                    text.Append($"  {Convert.ToHexString(packet)}\n");
            }
            Golden.MatchText("Packets/Tool/World-Activate", text.ToString(),
                "The build tool remembered after each ToolBase 0x117 sub 1 Activate case, and what the sender was sent (ToolGoldenTests).");
        }

        [Fact]
        public void World_UndoStack_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession builder = world.Session(Builder, "Builder");
            FakeWorld.Drain(builder);
            var before = new Props.Transform(new Vector4(1, 2, 3, 1), new Vector4(0, 0, 0, 1), Vector4.One);
            var after = new Props.Transform(new Vector4(4, 5, 6, 1), new Vector4(0, 0, 0, 1), Vector4.One);
            Building.RememberPropMove(builder.Player, new object(), 0x7D7F_0001, before, after);
            Building.RememberPropMove(builder.Player, new object(), 0x7D7F_0002, before, after);
            FakeWorld.FeedUnchecked(builder, ZoneWire.Of(ZoneMessageOpcode.VoxelConstructionBase,
                new byte[] { 3 }.Concat(BitConverter.GetBytes(0u)).ToArray()));
            FakeWorld.FeedUnchecked(builder, ZoneWire.Of(ZoneMessageOpcode.VoxelConstructionBase,
                new byte[] { 3 }.Concat(BitConverter.GetBytes(1u)).ToArray()));
            Golden.MatchPackets("Packets/Tool/World-UndoStack", FakeWorld.Drain(builder),
                "ToolBase 0x117 sub 2 UndoStackChange after two prop moves, a refused undo and a refused redo (ToolGoldenTests).");
        }
    }
}
