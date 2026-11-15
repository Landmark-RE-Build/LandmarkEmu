// Inspect 0x91 sub 2 (C→S): StopInspect (rewrite Phase 4 lane L10, the per-family recipe in docs/packets/recipe.md;
// read by the legacy SubRequest8 model InspectRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// StopInspect, InspectBase 0x91 sub 2, C→S (0.695): the inspect window closed. It needs no answer. The server
    /// reads nothing of the body; whatever it holds is <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Inspect, InspectSub.StopInspect, Direction.ToServer)]
    public sealed class InspectStopInspect : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
