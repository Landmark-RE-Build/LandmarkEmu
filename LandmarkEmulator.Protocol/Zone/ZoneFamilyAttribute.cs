// The handler-side attributes of a sub-opcode family (rewrite step H1, decisions B4 / B5 in docs/refactor-plan.md).
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// Marks the handler class of a family: the class that holds its <see cref="ZoneSubMapAttribute"/> and
    /// <see cref="ZoneSubFallbackAttribute"/> methods (at most one of each). Only the base: the sub width, header extras
    /// and stats name are the family table's (<see cref="ZoneFamilies"/>). A family without such a class still
    /// dispatches its new-form models; this class adds the sub mapping and the fallback.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ZoneFamilyAttribute : Attribute
    {
        public ZoneBase Family { get; }

        public ZoneFamilyAttribute(ZoneBase family) => Family = family;
    }

    /// <summary>
    /// On one static method of a <see cref="ZoneFamilyAttribute"/> class, <c>uint Map(TSession session, uint wireSub)</c>:
    /// turns the sub the client sent into the sub the models are registered under, before the lookup (planned for
    /// InGamePurchase's 0x30 renumbering, the old Commerce.FromWire; Phase 4 lane L8 gave 0x30 a model of its own
    /// instead, so no family uses one today).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZoneSubMapAttribute : Attribute
    {
    }

    /// <summary>
    /// On one static method of a <see cref="ZoneFamilyAttribute"/> class, <c>void Fallback(TSession session,
    /// SubMessage message)</c>: receives every sub of the family that has no new-form model yet (the old
    /// <c>Handle(session, sub, body)</c> while the family migrates; afterwards what today's <c>default:</c> did).
    /// Without one, such subs go on to the legacy opcode path unchanged.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZoneSubFallbackAttribute : Attribute
    {
    }
}
