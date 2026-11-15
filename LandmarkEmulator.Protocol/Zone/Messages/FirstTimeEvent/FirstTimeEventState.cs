// FirstTimeEventBase 0x6D sub 2 (S→C): marks a first-time event seen or unseen (rewrite Phase 4 lane L4; the layout
// Game/Progression/FirstTimeEvents.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FirstTimeEventStatePacket, 0x6D sub 2, S→C [P] (0.695 FUN_1435802c0 applies the mark). Layout:
    /// <c>{u32 event, bool clear}</c>: only marks the event in the client's seen set (ClientPcData +0x75090): seen
    /// (clear = false) or unseen (true); clear with event <c>0xFFFFFFFF</c> forgets every event. Sent for an event
    /// without a help page (Game/Progression/FirstTimeEvents.Trigger) and as the answer to a
    /// <see cref="FirstTimeEventClearRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.FirstTimeEvent, FirstTimeEventSub.State, Direction.ToClient)]
    public sealed class FirstTimeEventState : ZoneMessage
    {
        public uint Event { get; set; }
        public bool Clear { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Event = reader.ReadU32();
            Clear = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Event);
            writer.WriteBool(Clear);
        }
    }
}
