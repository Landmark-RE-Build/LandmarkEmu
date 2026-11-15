// InstancedGame 0x10D sub 0x12 (S→C): the overhead labels of the control points (rewrite Phase 4 lane L6; written by
// hand in Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGamePropStatePacket, 0x10D sub 0x12 (0.589 0x11), S→C [P] (the 0.695 client's reader, handler
    /// FUN_1434e8ea0; trace/0695/agent-leads2-a.md L32). Layout: <c>{bool clear all, u32 n, n ×
    /// <see cref="InstancedGamePropStateEntry"/>}</c>. It puts the client's overhead "InstancedGameObject" indicator
    /// (HudIndicators row 22) over each control point, labelled with its holder.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PropState, Direction.ToClient)]
    public sealed class InstancedGamePropState : ZoneMessage
    {
        public bool ClearAll { get; set; }
        public List<InstancedGamePropStateEntry> Entries { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            ClearAll = reader.ReadBool();
            Entries = reader.ReadRecords<InstancedGamePropStateEntry>(InstancedGamePropStateEntry.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(ClearAll);
            writer.WriteRecords(Entries);
        }
    }
}
