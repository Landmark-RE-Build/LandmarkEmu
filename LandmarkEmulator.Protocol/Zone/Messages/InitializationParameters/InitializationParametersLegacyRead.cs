// InitializationParameters 0x9F from the client (rewrite step W3.2): the legacy reader the server-to-client model
// InitializationParameters had, kept so a client that sends this server-only packet meets the receive path it always met
// (read, no handler); the base sweep (Golden/Sweep/0x009F-InitializationParameters.txt) pins that.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The legacy-form reader of InitializationParameters (0x9F) on the legacy path: one string, as the old model read it
    /// (a short body throws). No handler: the server counts it unanswered, as before. The model the server sends is
    /// <see cref="InitializationParameters"/>; this reader goes when the family's legacy path is retired (its sweep row
    /// "zero4", a well-formed empty string, would change: docs/packets/recipe.md "Retire").
    /// </summary>
    [ZoneMessage(ZoneMessageOpcode.InitializationParameters)]
    public class InitializationParametersLegacyRead : IReadable
    {
        public string Environment { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Environment = reader.ReadString();
        }
    }
}
