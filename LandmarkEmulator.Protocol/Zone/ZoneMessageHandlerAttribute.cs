namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// Marks the handler of a zone packet (docs/refactor-plan.md, "Packet models"): a bare <c>[ZoneMessageHandler]</c> on
    /// a static method taking the session and a new-form model. It is bound by the model's type
    /// (<see cref="ZoneDispatcher{TSession}"/>), whose attribute gives the family, sub and direction.
    /// <para>The legacy form, <c>[ZoneMessageHandler(ZoneMessageOpcode.X)]</c> (bound by opcode through the world
    /// server's message table, ZoneMessageManager), lost its constructor in rewrite step W3.5: no handler had used it
    /// since step W3.8 moved the last three onto new-form models. <see cref="Opcode"/> and <see cref="IsLegacy"/> stay
    /// for the readers of that table, which is now always empty; they go when the table does.</para>
    /// The protocol filter (a ClientProtocol argument) went with the move into this project: one protocol exists and
    /// every handler allowed it.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class ZoneMessageHandlerAttribute : Attribute
    {
        /// <summary>The legacy form's opcode: always 0 since that form's constructor is gone.</summary>
        public ZoneMessageOpcode Opcode { get; }

        /// <summary>The handler form: bound by the type of the method's model parameter.</summary>
        public ZoneMessageHandlerAttribute()
        {
        }

        /// <summary>The legacy form (bound by opcode): always false since that form's constructor is gone.</summary>
        public bool IsLegacy() => Opcode != 0;
    }
}
