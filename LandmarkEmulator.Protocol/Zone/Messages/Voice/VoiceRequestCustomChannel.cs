// VoiceBase 0xB9 sub 6 (C→S): a player asks for a custom voice room (rewrite Phase 4, lane L1b; the legacy
// VoiceRequest read it before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoiceRequestCustomChannel, 0xB9 sub 6, C→S (0.695 FUN_1430d3640 → writer FUN_1430cb3f0; 0.589 FUN_143025040)
    /// [P]: <c>{str room name, str password}</c> (two strings after the header, FUN_142d4b510 ×2), sent when the player
    /// asks for a custom voice room (Lua <c>Voice.RequestCustomRoom(roomName[, password])</c>, FUN_1435fa200, or the voice
    /// console command "join &lt;Name&gt; [Password]", FUN_1430d1b00). The client keeps no pending state for it (no flag,
    /// no timer: the writer only sends), so not answering never hangs anything. Handled by
    /// <c>WorldServer.Network.Handlers.VoiceHandler</c>.
    /// <para>Lenient, as the server always read it: a body shorter than two string lengths (8 bytes) sets
    /// <see cref="ZoneMessage.Truncated"/> and reads no room (the request is still answered); with 8 bytes or more both
    /// strings are read strictly (a bad length throws and the packet is dropped). Bytes after them are the
    /// <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Voice, VoiceSub.RequestCustomChannel, Direction.ToServer)]
    public sealed class VoiceRequestCustomChannel : ZoneMessage
    {
        /// <summary>The room the player asked for ("" when the body was short).</summary>
        public string RoomName { get; set; } = "";
        /// <summary>Its password (empty when none).</summary>
        public string Password { get; set; } = "";
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = reader.BytesRemaining < 8;
            if (!Truncated)
            {
                RoomName = reader.ReadStr();
                Password = reader.ReadStr();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed no string, only the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteStr(RoomName);
                writer.WriteStr(Password);
            }
            writer.WriteBytes(Tail);
        }
    }
}
