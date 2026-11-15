// FirstTimeEventBase 0x6D sub 4 (C→S): the client's debug command that turns first-time events on or off (rewrite
// Phase 4 lane L4; the layout Game/Progression/FirstTimeEvents.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FirstTimeEventEnablePacket, 0x6D sub 4, C→S, from the client's debug first-time event commands [P]. Layout:
    /// <c>{bool enabled}</c> (any byte but 0 is on). The server keeps the setting per character; it goes back to the
    /// client in SendSelfToClient (SendFirstTimeEvents).
    /// <para>Lenient, as the server always read it: an empty body reads with <see cref="ZoneMessage.Truncated"/> set (the
    /// server only logs it); bytes after the flag are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.FirstTimeEvent, FirstTimeEventSub.Enable, Direction.ToServer)]
    public sealed class FirstTimeEventEnable : ZoneMessage
    {
        public bool Enabled { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadBool(out bool enabled))
                Truncated = true;
            Enabled = enabled;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteBool(Enabled);
            }
            writer.WriteBytes(Tail);
        }
    }
}
