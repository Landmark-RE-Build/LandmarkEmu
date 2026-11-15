// Claims 0xF9 sub 0x2A (C→S): the owner renames a site (rewrite Phase 4 lane L2; the switch of Game/Sites/Claims.cs
// read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetItemName, ClaimsBase 0xF9 sub 0x2A (u8), C→S [P] (client writer FUN_142d073e0): <c>{u64 claim, str name, u8
    /// 1}</c>. Sent on every keystroke of the name box.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetItemName, Direction.ToServer)]
    public sealed class ClaimsSetItemName : ZoneMessage
    {
        public ulong Claim { get; set; }
        public string Name { get; set; } = "";
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Name = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteStr(Name);
            writer.WriteBytes(Tail);
        }
    }
}
