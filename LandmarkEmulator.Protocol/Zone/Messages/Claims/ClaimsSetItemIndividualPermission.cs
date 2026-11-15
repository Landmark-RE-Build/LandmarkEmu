// Claims 0xF9 sub 0x2E (C→S): the owner sets a player's Special Access (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetItemIndividualPermission, ClaimsBase 0xF9 sub 0x2E (u8), C→S [P] (Lua Claims.SetAdvancedSecuritySettings
    /// FUN_1435e42a0 / DeleteAdvancedSecuritySetting FUN_1435e4400, writer FUN_1435e68c0): <c>{u64 claim, u8 (Lua arg 4
    /// / 3 as a bool; the shipped window passes false), str player name, u8 0, u32 mask, u8 1}</c>. Delete sends the
    /// mask 0x80000000.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetItemIndividualPermission, Direction.ToServer)]
    public sealed class ClaimsSetItemIndividualPermission : ZoneMessage
    {
        public ulong Claim { get; set; }
        /// <summary>Lua arg 4 / 3 as a bool (the shipped window passes false).</summary>
        public byte Unknown0 { get; set; }
        /// <summary>The player's name.</summary>
        public string Name { get; set; } = "";
        public byte Unknown1 { get; set; }
        /// <summary>0x80000000 removes the entry.</summary>
        public uint Mask { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Unknown0 = reader.ReadU8();
            Name = reader.ReadStr();
            Unknown1 = reader.ReadU8();
            Mask = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteU8(Unknown0);
            writer.WriteStr(Name);
            writer.WriteU8(Unknown1);
            writer.WriteU32(Mask);
            writer.WriteBytes(Tail);
        }
    }
}
