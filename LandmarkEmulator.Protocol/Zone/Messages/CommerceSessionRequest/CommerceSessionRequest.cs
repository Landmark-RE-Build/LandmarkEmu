// CommerceSessionRequest 0x77 (C→S, no sub): the client asks for a commerce session ticket (rewrite Phase 5 wave D1, lane
// L8; a telemetry family, docs/packets/recipe.md "Telemetry families": the pre-dispatch intercept still takes it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceSessionRequest, 0x77, C→S, no sub [P the client's sender, through ClientInGamePurchaseManager's vtable
    /// slot 15]: a session ticket for the Spice REST payment requests (fund wallet, cards, redeem code). The
    /// sender's packet object carries no field, so the body is empty; whatever arrives is kept in <see cref="Tail"/>.
    /// Answered with <see cref="CommerceSessionResponse"/> <c>{false, ""}</c>, so the client fails that request at once.
    /// <para>Not reached yet: the telemetry intercept (Network/Handlers/Core/TelemetryHandler, before the dispatcher) takes
    /// the family, records the body and sends the answer. Its handler (Network/Handlers/Economy/CommerceSessionHandler)
    /// does the same, for when the family leaves the intercept.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.CommerceSessionRequest, Direction.ToServer)]
    public sealed class CommerceSessionRequest : ZoneMessage
    {
        /// <summary>The body (empty in what the client sends), kept as it came.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
