// Claims 0xF9 sub 0x2D (C→S): the owner sets a site's Default Access (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetItemBasicPermissions, ClaimsBase 0xF9 sub 0x2D (u8), C→S [P] (Lua Claims.SetBasicSecuritySettings
    /// FUN_1435e4180, writer FUN_1435e6760): <c>{u64 claim, u32 public, u32 group, u32 guild, u8 1}</c>. Each mask is
    /// Lua args 2-4 turned from a level name into a mask by FUN_142dbd940 (nil / "" → 0).
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetItemBasicPermissions, Direction.ToServer)]
    public sealed class ClaimsSetItemBasicPermissions : ZoneMessage
    {
        public ulong Claim { get; set; }
        public uint Public { get; set; }
        public uint Group { get; set; }
        public uint Guild { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Public = reader.ReadU32();
            Group = reader.ReadU32();
            Guild = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteU32(Public);
            writer.WriteU32(Group);
            writer.WriteU32(Guild);
            writer.WriteBytes(Tail);
        }
    }
}
