// Command 0x1E sub 0x5A (C→S): the player entered or left build mode (rewrite Phase 5, lane L13; the Command handler's switch read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketBuilderMode, Command 0x1E sub 0x5A, C→S (0.695 FUN_1433bec40) [P] (the id table has no name at 0x5A; the
    /// coverage table lists the sub). Layout: <c>{u8 on, tail}</c>. The client wants no answer; the server puts the held
    /// item away and brings it back (Game/Construction/BuildModeHolster.cs). Read leniently, as before: an empty body sets
    /// <see cref="ZoneMessage.Truncated"/> and the server skips it.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, 0x5A, Direction.ToServer)]
    public sealed class CommandBuilderMode : ZoneMessage
    {
        public byte On { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU8(out byte on, 0);
            On = on;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU8(On);
            writer.WriteBytes(Tail);
        }
    }
}
