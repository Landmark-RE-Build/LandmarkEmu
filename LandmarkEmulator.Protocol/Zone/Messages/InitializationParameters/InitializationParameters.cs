// InitializationParameters 0x9F (S->C, no sub): the environment name of the login burst (rewrite step W3.2; a
// legacy-form model before, whose client-side reading stays in InitializationParametersLegacyRead).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InitializationParameters 0x9F (S→C, no sub), the client's PacketInitializationParameters {string environment}: the
    /// environment name. The server sends "live" (<see cref="Live"/>) in the login burst (Game/Sessions/WorldEntry), right
    /// after SendZoneDetails.
    /// </summary>
    [ZoneMessage(ZoneBase.InitializationParameters, Direction.ToClient)]
    public sealed class InitializationParameters : ZoneMessage
    {
        /// <summary>The environment the server reports: "live", as the live server did.</summary>
        public const string LiveEnvironment = "live";

        public string Environment { get; set; } = "";

        /// <summary>The packet of the login burst: environment "live".</summary>
        public static InitializationParameters Live() => new() { Environment = LiveEnvironment };

        public override void Read(GamePacketReader reader)
        {
            Environment = reader.ReadString();
        }

        public override void Write(GamePacketWriter writer) => writer.Write(Environment);
    }
}
