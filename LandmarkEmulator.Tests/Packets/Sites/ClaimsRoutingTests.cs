// ClaimsRoutingTests.cs: which Claims 0xF9 client subs the world reads through a model (rewrite Phase 4 lane L2). The
// old switch of Game/Sites/Claims.cs handled these subs; since the family's move each has its own model and handler,
// and only the subs other lanes own (0x41, 0x43) and the unhandled ones reach the family's fallback.
namespace LandmarkEmulator.Tests.Packets
{
    public sealed class ClaimsRoutingTests
    {
        /// <summary>The C→S subs the old switch read itself (the fallback keeps only 0x41, 0x43 and the unknown subs).</summary>
        private static readonly uint[] HandledByTheOldSwitch =
        {
            0x19, 0x1A, 0x1B, 0x1C, 0x1E, 0x20, 0x23, 0x27, 0x2A, 0x2B, 0x2C, 0x2D, 0x2E, 0x2F, 0x35, 0x40, 0x42, 0x44,
            0x45, 0x46, 0x60, 0x63,
        };

        /// <summary>Every sub the old switch read has a client-to-server model, and each such model has its handler.</summary>
        [Fact]
        public void EverySubTheOldSwitchRead_HasAModelAndAHandler()
        {
            var models = ProtocolAssembly.Assembly.GetTypes()
                .Select(t => (Type: t, Attribute: t.GetCustomAttribute<ZoneMessageAttribute>()))
                .Where(x => x.Attribute != null && !x.Attribute.IsLegacy() && x.Attribute.Family == ZoneBase.Claims
                    && x.Attribute.Direction == Direction.ToServer && x.Attribute.Sub is uint)
                .ToDictionary(x => x.Attribute.Sub.Value, x => x.Type);
            Assert.Empty(HandledByTheOldSwitch.Where(sub => !models.ContainsKey(sub)).Select(sub => $"0x{sub:X2}"));

            var handled = typeof(ZoneMessageManager).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Where(m => m.GetCustomAttribute<ZoneMessageHandlerAttribute>() != null && m.GetParameters().Length == 2)
                .Select(m => m.GetParameters()[1].ParameterType).ToHashSet();
            Assert.Empty(HandledByTheOldSwitch.Where(sub => !handled.Contains(models[sub])).Select(sub => models[sub].Name));
        }
    }
}
