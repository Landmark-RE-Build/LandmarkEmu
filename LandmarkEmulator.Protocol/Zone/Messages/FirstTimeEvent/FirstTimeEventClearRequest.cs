// FirstTimeEventBase 0x6D sub 3 (C→S): the client's debug command that forgets seen events (rewrite Phase 4 lane L4;
// the layout Game/Progression/FirstTimeEvents.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FirstTimeEventClearRequest, 0x6D sub 3, C→S, from the client's debug first-time event commands [P]. Layout:
    /// <c>{u32 event}</c>, <see cref="All"/> = every event. The server forgets the event (or all) and answers with
    /// the StatePacket (sub 2) {event, clear = true}.
    /// <para>Lenient, as the server always read it: a body shorter than the event id reads with
    /// <see cref="ZoneMessage.Truncated"/> set (the server only logs it); bytes after the id are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.FirstTimeEvent, FirstTimeEventSub.ClearRequest, Direction.ToServer)]
    public sealed class FirstTimeEventClearRequest : ZoneMessage
    {
        /// <summary>Every event (the value the client sends to clear all).</summary>
        public const uint All = uint.MaxValue;

        /// <summary>The event to forget, or <see cref="All"/>.</summary>
        public uint Event { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU32(out uint id))
                Truncated = true;
            Event = id;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(Event);
            }
            writer.WriteBytes(Tail);
        }
    }
}
