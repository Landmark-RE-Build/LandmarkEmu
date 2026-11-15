// Command 0x1E sub 0x17 (C→S): the client let go of the entity it was interacting with (rewrite Phase 5, lane L13; the Command handler's switch logged it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketFreeInteractionNpc, Command 0x1E sub 0x17, C→S [P]: the interaction ended on the client (window closed,
    /// walked away). No reply; the server keeps no interaction lock and only logs the body, so <see cref="Tail"/> keeps
    /// all of it (its layout is not decoded here).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.FreeInteractionNpc, Direction.ToServer)]
    public sealed class CommandFreeInteractionNpc : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
