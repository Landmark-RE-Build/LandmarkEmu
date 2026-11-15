// CharacterSelectSession 0xF6 / 0xF7: logging out to character select. The response is a new-form model since Phase 4
// core step 3 (docs/packets/recipe.md), the request since rewrite step W3.8 (see its summary).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketCharacterSelectSessionRequest 0xF6, C→S: sent when the player logs out to character select (Lua Ui.Logout,
    /// channel 1). The client then waits for a <see cref="CharacterSelectSessionResponse"/> carrying a new login session.
    /// The client writes a u32 0xFFFFFFFE after the base (the sub table's number), which the server never read: the family
    /// has no sub in its header (Protocol/Zone/ZoneFamilies.cs) and this model reads nothing, so those four bytes stay the
    /// dispatcher's trailing-bytes warning on the real client's packet, as on the legacy path (rewrite step W3.8 kept it
    /// under the malformed-only rule; reading them is an OPEN-LEADS item). Handled by
    /// Network/Handlers/Sessions/CharacterSelectHandler.
    /// </summary>
    [ZoneMessage(ZoneBase.CharacterSelectSessionRequest, Direction.ToServer)]
    public sealed class CharacterSelectSessionRequest : ZoneMessage
    {
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }

    /// <summary>
    /// CharacterSelectSessionResponse 0xF7 (no sub), S→C: <c>{bool ok, string session}</c> (reader FUN_142bb57e0). On
    /// success the client stores <see cref="SessionId"/> as its login session and logs back in to the login server with
    /// it (0.589 client: PacketCharacterSelectSessionResponse). On failure it shuts down. Sent by the world
    /// (LocalWorldChannelService, Shutdown), and through <see cref="Ascii"/> by the world channel (Logout.Answer) and
    /// the gateway (GatewayClient.RelogAnswer; rewrite step W3.8: the gateway wrote it by hand before).
    /// </summary>
    [ZoneMessage(ZoneBase.CharacterSelectSessionResponse, Direction.ToClient)]
    public sealed class CharacterSelectSessionResponse : ZoneMessage
    {
        public bool Success { get; set; }
        public string SessionId { get; set; } = "";

        /// <summary>
        /// The answer the world channel and the gateway send: ok with <paramref name="sessionKey"/>, or not ok for null,
        /// with the key written in ASCII as both always wrote it by hand (every character outside ASCII is one '?', as
        /// Encoding.ASCII writes it, so the length is the key's length; the world's own senders write the model's UTF-8).
        /// The login service's keys are hex text, where both are the same bytes.
        /// </summary>
        public static CharacterSelectSessionResponse Ascii(string sessionKey)
            => new()
            {
                Success = sessionKey != null,
                SessionId = sessionKey == null ? "" : System.Text.Encoding.ASCII.GetString(System.Text.Encoding.ASCII.GetBytes(sessionKey)),
            };

        public override void Read(GamePacketReader reader)
        {
            Success = reader.ReadBool();
            SessionId = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Success);
            writer.WriteStr(SessionId);
        }
    }
}
