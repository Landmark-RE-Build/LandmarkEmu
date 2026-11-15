// The zone opcode codec: an opcode enum value and its wire bytes, both ways (docs/protocol.md, sections 1.3 and 1.6).
// Rewrite step W0.3 moved it here from WorldSession (docs/refactor-plan.md, "Packet models").
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// Writes and reads the opcode at the start of a zone packet: the enum value as the client writes it (bases are
    /// u16 on the wire; PlayerUpdate 0x26 carries a u32 sub, whose header comes from the family table,
    /// <see cref="ZoneFamilies"/>). The world server, the services' tunnel path, the admin monitor and the capture parser
    /// use it.
    /// </summary>
    public static class ZoneOpcodeCodec
    {
        /// <summary>
        /// The wire bytes of an opcode: the enum value's bytes without leading zeros (ChatBase 0x1300 → 13 00), except
        /// for a family whose family-table entry widens the enum's sub (<see cref="ZoneFamily.WidensEnumSub"/>): its
        /// value gives the family's whole header for the sub byte it holds. That is PlayerUpdate 0x26, whose sub-opcode
        /// the 0.695 client reads as a u32 [P]: header writer FUN_142c13350 writes u16 base + 4 bytes (0.589 FUN_142b79bb0
        /// wrote 1), the S→C dispatcher FUN_142cdfa60 reads <c>*(int *)</c> after the u16 (0.589 FUN_142c45fa0 read a
        /// <c>char</c>); trace/0695/packets-695.md "Changed layouts" A1. The enum keeps a PlayerUpdate sub as one byte
        /// (0x2600ss "…Wire" or 0x2600ss00), so 26 00 ss becomes 26 00 ss 00 00 00 here, and a 4-byte value (0x2600ss00)
        /// gives the same 6 bytes: nothing is written after the u32 sub. Before the wire audit (2026-10-17,
        /// trace/0695/audit-wire-a.md M3) the 4th enum byte was copied after it, which shifted CustomizationChange's guid
        /// by one byte. (Until rewrite step W3.4 the codec knew PlayerUpdate's base and width itself.)
        /// </summary>
        public static byte[] GetOpcodeBytes(ZoneMessageOpcode? opcode)
        {
            byte[] bytes = EnumBytes(opcode);
            if (bytes.Length >= 3 && WidenedFamily(bytes[0], bytes[1]) is ZoneFamily family)
                return family.Header(bytes[2]);         // PlayerUpdate: 26 00 ss 00 00 00 (u32 sub, little endian)
            return bytes;
        }

        /// <summary>
        /// The family whose u16 base is the wire bytes <paramref name="low"/> <paramref name="high"/>, when its entry in
        /// the family table widens the enum's sub (PlayerUpdate 0x26, bytes 26 00); null for every other base.
        /// </summary>
        private static ZoneFamily WidenedFamily(byte low, byte high)
            => ZoneFamilies.TryGet((ZoneBase)(ushort)(low | high << 8), out ZoneFamily family) && family.WidensEnumSub ? family : null;

        /// <summary>
        /// The enum value's bytes, big-endian, leading zeros dropped (the opcode as the enum stores it), but never fewer than
        /// the u16 base: DebugDrawBase 0x0001 is wire bytes 00 01, and dropping its zero left a one-byte opcode the client
        /// cannot read (GetOpcode has no one-byte form either).
        /// </summary>
        private static byte[] EnumBytes(ZoneMessageOpcode? opcode)
        {
            var hexOpcode = $"{opcode:X}";
            // Two-byte bases stored as their wire bytes (InstancedGameBase 0x0D01) print with an odd digit count.
            if (hexOpcode.Length % 2 != 0)
                hexOpcode = "0" + hexOpcode;
            hexOpcode = hexOpcode.PadLeft(4, '0');
            int position = 0;
            List<byte> hexBytes = new();
            while (position < hexOpcode.Length)
            {
                var opByte = hexOpcode.Substring(position, 2);
                byte num = byte.Parse(opByte, System.Globalization.NumberStyles.AllowHexSpecifier);

                if (hexBytes.Count == 0 && num == 0 && hexOpcode.Length - position > 4)
                {
                    position += 2;
                    continue;
                }

                hexBytes.Add(num);
                position += 2;
            }

            return hexBytes.ToArray();
        }

        /// <summary>
        /// The opcode at the start of a zone packet, matched against the enum as 2, 3 or 4 wire bytes read big-endian
        /// (bases are u16 on the wire: ChatBase 0x1300 = bytes 13 00, KnownPropBase 0x1501 = bytes 15 01).
        /// There is no one-byte form: it used to be tried first and, once DebugDrawBase (wire bytes 00 01) was given
        /// the value 0x0001, it caught every packet starting with byte 01 (Notifications, bytes 01 00: the answers to
        /// group / guild popups were dropped as unreadable DebugDraw packets).
        /// A family whose family-table entry widens the enum's sub (<see cref="ZoneFamily.WidensEnumSub"/>: PlayerUpdate
        /// 0x26) is read the 0.695 way (<see cref="GetOpcodeBytes"/>): its header from the family table (u16 base, u32
        /// sub), then the body; the sub is looked up as the enum's 0x2600ss, else 0x2600ss00, and the body starts after the
        /// header (6 bytes).
        /// </summary>
        public static (ZoneMessageOpcode?, int) GetOpcode(byte[] data)
        {
            if (data.Length >= 2 && WidenedFamily(data[0], data[1]) is ZoneFamily family)
            {
                // Every PlayerUpdate sub of both clients fits a byte (0.695's highest is 0x80 SetPlayerBio); a larger one is
                // no packet the client builds, and a packet shorter than the header names nothing.
                if (!family.TryReadHeader(data, out uint sub, out _) || sub > 0xFF)
                    return (null, 0);
                uint enumBase = (uint)(data[0] << 8 | data[1]);   // the base as the enum holds it: 0x2600
                if (Enum.IsDefined(typeof(ZoneMessageOpcode), enumBase << 8 | sub))
                    return ((ZoneMessageOpcode)(enumBase << 8 | sub), family.HeaderLength);
                if (Enum.IsDefined(typeof(ZoneMessageOpcode), enumBase << 16 | sub << 8))
                    return ((ZoneMessageOpcode)(enumBase << 16 | sub << 8), family.HeaderLength);
                return (null, 0);
            }
            if (data.Length > 1)
            {
                uint opcode = (uint)((data[0] << 8) + data[1]);
                if (Enum.IsDefined(typeof(ZoneMessageOpcode), opcode))
                    return ((ZoneMessageOpcode)opcode, 2);

                if (data.Length > 2)
                {
                    opcode = (uint)((data[0] << 16) + (data[1] << 8) + data[2]);
                    if (Enum.IsDefined(typeof(ZoneMessageOpcode), opcode))
                        return ((ZoneMessageOpcode)opcode, 3);

                    if (data.Length > 3)
                    {
                        opcode = (uint)((data[0] << 24) + (data[1] << 16) + (data[2] << 8) + data[3]);
                        if (Enum.IsDefined(typeof(ZoneMessageOpcode), opcode))
                            return ((ZoneMessageOpcode)opcode, 4);
                    }
                }
            }

            return (null, 0);
        }
    }
}
