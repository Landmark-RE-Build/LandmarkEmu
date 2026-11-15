namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// Marks a zone packet model with its place on the wire (docs/refactor-plan.md, "Packet models"), in one of two forms:
    /// <list type="bullet">
    ///   <item><b>Legacy</b>, <c>[ZoneMessage(ZoneMessageOpcode.X)]</c>: one opcode enum value. The world server's message
    ///   table makes a factory for a readable model under that opcode (client packets) and sends a writable one with it.
    ///   <see cref="PrependSize"/>: the body goes out behind its own u32 length (no model asks for it since step W3.2
    ///   moved SendSelfToClient). Three readers keep this form (InitializationParametersLegacyRead and the two
    ///   ReferenceData*LegacyRead): moving them would change well-formed sweep rows, so step W3.5 left it.</item>
    ///   <item><b>New</b>, <c>[ZoneMessage(ZoneBase.Claims, ClaimsSub.X, Direction.ToServer)]</c> or
    ///   <c>[ZoneMessage(ZoneBase.ShowSystemMessage, Direction.ToClient)]</c> for a family without a sub: the family, the
    ///   sub and the direction (<see cref="ZoneMessageRegistry"/>; the header width comes from <see cref="ZoneFamilies"/>).</item>
    /// </list>
    /// The protocol filter (a ClientProtocol argument) went with the move into this project: one protocol exists and
    /// every model allowed it.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class ZoneMessageAttribute : Attribute
    {
        /// <summary>The legacy form's opcode (0 in the new form).</summary>
        public ZoneMessageOpcode Opcode { get; }
        public bool PrependSize { get; }
        /// <summary>The new form's family (0 in the legacy form).</summary>
        public ZoneBase Family { get; }
        /// <summary>The new form's sub, or null for a family without a sub (and in the legacy form).</summary>
        public uint? Sub { get; }
        /// <summary>The new form's direction (<see cref="Direction.Both"/> in the legacy form, which had none).</summary>
        public Direction Direction { get; }

        public ZoneMessageAttribute(ZoneMessageOpcode opcode, bool prependSize = false)
        {
            Opcode = opcode;
            PrependSize = prependSize;
        }

        /// <summary>A message of a family with a sub-opcode.</summary>
        public ZoneMessageAttribute(ZoneBase family, uint sub, Direction direction)
        {
            Family = family;
            Sub = sub;
            Direction = direction;
        }

        /// <summary>A message of a family without a sub-opcode.</summary>
        public ZoneMessageAttribute(ZoneBase family, Direction direction)
        {
            Family = family;
            Direction = direction;
        }

        /// <summary>The legacy form (an opcode enum value), not the new one (family, sub, direction).</summary>
        public bool IsLegacy() => Family == 0;
    }
}
