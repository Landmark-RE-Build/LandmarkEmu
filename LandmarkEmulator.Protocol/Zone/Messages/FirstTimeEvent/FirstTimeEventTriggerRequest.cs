// FirstTimeEventBase 0x6D sub 1 (C→S): the client asks for a first-time event (rewrite Phase 4 lane L4; the layout
// Game/Progression/FirstTimeEvents.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FirstTimeEventTriggerRequest, 0x6D sub 1, C→S [P]. Layout: <c>{u32 event}</c>. Sent by Lua
    /// Ui.TriggerFirstTimeEvent (the ClientTimerDefinitions.txt timers GrapplingHookRecipe, PulverizerRecipe,
    /// CombatPrototypePopup) when the client's first-time event manager is on and the event is not seen yet (0.695
    /// FUN_143580bf0). The server shows the event once (Game/Progression/FirstTimeEvents.Trigger).
    /// <para>Lenient, as the server always read it: a body shorter than the event id reads with
    /// <see cref="ZoneMessage.Truncated"/> set (the server only logs it); bytes after the id are <see cref="Tail"/>,
    /// which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.FirstTimeEvent, FirstTimeEventSub.TriggerRequest, Direction.ToServer)]
    public sealed class FirstTimeEventTriggerRequest : ZoneMessage
    {
        /// <summary>The event (a row of the client's FirstTimeEvents.txt).</summary>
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
