// Ui 0x32 sub 0x17 (C→S): a UI event the client reports (rewrite Phase 4 lane L12, the per-family recipe in
// docs/packets/recipe.md; a case of the legacy UiRequest before, retired in Phase 5 wave D1).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UIEventTriggeredPacket, UiBase 0x32 sub 0x17 (u8), client → server [P: coverage table; the events from the Flash
    /// UI's Ui.UIEventTriggered]. Layout after the sub: <c>{u32 event id}</c> (e.g. 0x1A when the inventory opens). It
    /// needs no reply: Network/Handlers/ClientUi/UiHandler hands the event to the tutorial goals (Achievements.UiEvent),
    /// the store (Commerce.UiEvent) and the first-time help (FirstTimeEvents.UiEvent).
    /// <para>Lenient, as the server always read it: a body shorter than the event id is kept whole as <see cref="Tail"/>
    /// with <see cref="ZoneMessage.Truncated"/> set (the handler then does nothing); bytes after the id are the Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Ui, UiSub.EventTriggered, Direction.ToServer)]
    public sealed class UiEventTriggered : ZoneMessage
    {
        /// <summary>The UI event id (0 when the body was too short).</summary>
        public uint EventId { get; set; }

        /// <summary>The bytes after the event id, or the whole short body.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                Truncated = true;
            else
                EventId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (docs/packets/recipe.md).
            if (!Truncated)
                writer.WriteU32(EventId);
            writer.WriteBytes(Tail);
        }
    }
}
