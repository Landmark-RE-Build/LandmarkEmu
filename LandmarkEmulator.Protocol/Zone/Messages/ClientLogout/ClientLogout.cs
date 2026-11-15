// ClientLogout 0x14 (C→S, no sub): the client leaves the zone. On its new-form model since rewrite step W3.8 (the
// per-family recipe in docs/packets/recipe.md; a legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientLogout (0x14, empty), sent by BaseClient FUN_142c24730 when it leaves the zone (logout to character
    /// select, quit). The client then waits up to 2 s for the server to close the connection. The family has no sub
    /// (Protocol/Zone/ZoneFamilies.cs); the model reads nothing, so bytes after the base are the dispatcher's
    /// trailing-bytes warning, as they were on the legacy path. Handled by Network/Handlers/Sessions/CharacterSelectHandler.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientLogout, Direction.ToServer)]
    public sealed class ClientLogout : ZoneMessage
    {
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}
