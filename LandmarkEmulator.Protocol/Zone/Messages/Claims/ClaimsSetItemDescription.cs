// Claims 0xF9 sub 0x2B (C→S): the owner sets a site's welcome message (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetItemDescription, ClaimsBase 0xF9 sub 0x2B (u8), C→S [P] (Lua Claims.SetClaimWelcomeMessage, writer
    /// FUN_142d331a0): <c>{u64 claim, str text}</c>. Sent on every keystroke of the message box.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetItemDescription, Direction.ToServer)]
    public sealed class ClaimsSetItemDescription : ZoneMessage
    {
        public ulong Claim { get; set; }
        public string Text { get; set; } = "";
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Text = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteStr(Text);
            writer.WriteBytes(Tail);
        }
    }
}
