// FirstTimeEventBase 0x6D sub 5 (S→C): runs a Lua function for a first-time event, then marks it (rewrite Phase 4 lane
// L4; the layout Game/Progression/FirstTimeEvents.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FirstTimeEventScriptPacket, 0x6D sub 5, S→C [P] (0.695 FUN_14357f000 / FUN_143580670). Layout:
    /// <c>{str function, str params, u32 event, bool clear}</c>. The client runs the Lua function with the
    /// comma-separated params ("Table.Method" calls Table:Method), then marks the event seen (clear = false) or unseen,
    /// as <see cref="FirstTimeEventState"/> does; while loading it queues the packet. The server sends
    /// <c>ShowHelpWindow</c> with "size,page,position" for an event with a help page (the client's own
    /// ShowHelpWindow(size, page, position), Scripts/global.lua; Game/Progression/FirstTimeEvents.Trigger).
    /// </summary>
    [ZoneMessage(ZoneBase.FirstTimeEvent, FirstTimeEventSub.Script, Direction.ToClient)]
    public sealed class FirstTimeEventScript : ZoneMessage
    {
        public string Function { get; set; } = "";
        public string Parameters { get; set; } = "";
        public uint Event { get; set; }
        public bool Clear { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Function = reader.ReadStr();
            Parameters = reader.ReadStr();
            Event = reader.ReadU32();
            Clear = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Function);
            writer.WriteStr(Parameters);
            writer.WriteU32(Event);
            writer.WriteBool(Clear);
        }
    }
}
