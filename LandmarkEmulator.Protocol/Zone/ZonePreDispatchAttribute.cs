// The pre-dispatch handlers of the receive path (rewrite step H4, decision B5 in docs/refactor-plan.md "Handlers"): the
// packets the server takes before any model is read (movement, the build cursor, telemetry), registered here instead of
// being tested inline in the session's receive code.
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// Where in the receive path a pre-dispatch handler is asked (the values start at 1, so the handler-table golden always
    /// names the stage). The path's order: PositionUpdateChannel, BeforeOpcode, BeforeModel, the new-form dispatcher and
    /// the legacy codec, UnknownOpcode (BeforeModel moved ahead of the dispatcher in Phase 4 core step 3; the values
    /// stayed). Each stage has at most one handler
    /// (<see cref="ZoneDispatcher{TSession}"/> refuses a second at start-up).
    /// </summary>
    public enum ZonePreDispatchStage
    {
        /// <summary>
        /// A packet on the PositionUpdate channel (movement), as it arrived. The session hands every such packet to the
        /// handler and nothing else ever sees it. <c>bool (TSession, byte[] packet)</c>.
        /// </summary>
        PositionUpdateChannel = 1,

        /// <summary>
        /// A zone packet after it was counted as received and before anything reads its opcode: the whole packet, header
        /// included. Taken: nothing else sees it. <c>bool (TSession, byte[] packet)</c>.
        /// </summary>
        BeforeOpcode = 2,

        /// <summary>
        /// A zone packet the new-form dispatcher left alone and whose opcode the legacy codec does not know: the packet from
        /// the codec's offset. Not taken: the session counts it unanswered and warns, as before.
        /// <c>bool (TSession, byte[] packet)</c>.
        /// </summary>
        UnknownOpcode = 3,

        /// <summary>
        /// A zone packet whose legacy opcode the codec knows, before any model is read (before the new-form dispatcher, so
        /// a family it takes may have new-form models): the opcode and the body after the codec's header. Taken: no model
        /// is read and no handler runs. <c>bool (TSession, ZoneMessageOpcode opcode, byte[] body)</c>.
        /// </summary>
        BeforeModel = 4,
    }

    /// <summary>
    /// Marks a public static method as the pre-dispatch handler of a <see cref="ZonePreDispatchStage"/>. It returns true
    /// when it took the packet (the receive path then stops), false to let the packet go on unchanged.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZonePreDispatchAttribute : Attribute
    {
        public ZonePreDispatchStage Stage { get; }

        public ZonePreDispatchAttribute(ZonePreDispatchStage stage) => Stage = stage;
    }
}
