// PlayerUpdate 0x26 sub 0x77 (C→S): EmoteStringById (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a raw-body model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EmoteStringById, PlayerUpdate 0x26 sub 0x77, C→S (built by the client's /sit, FUN_1433080a0, e.g.
    /// "Emote.SitOther"): an emote line by text id, which the client has already printed for itself. The server logs the
    /// body and relays the text id, the body's last u32 (<see cref="TextId"/>), to the players nearby
    /// (Game.Characters.Emotes.RelayEmoteText). The fields before it are not read, so the body is kept whole
    /// (<see cref="Body"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.EmoteStringById, Direction.ToServer)]
    public sealed class PlayerUpdateEmoteStringById : ZoneMessage
    {
        /// <summary>The whole body.</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>The emote's text id, the body's last u32; null for a body shorter than four bytes.</summary>
        public uint? TextId => Body.Length >= 4 ? BitConverter.ToUInt32(Body, Body.Length - 4) : null;

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
