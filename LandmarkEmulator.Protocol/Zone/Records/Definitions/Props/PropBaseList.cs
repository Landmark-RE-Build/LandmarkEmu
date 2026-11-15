// PropBaseList.cs: the body of the PropBase 0x0A prop definition list (ListReply) after its u8 sub (rewrite step S2,
// the definition codecs; docs/refactor-plan.md, "Static data"). The server sends the captured list at zone-in.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The prop definition list, PropBase 0xED sub 0x0A (ListReply; 0.695 reader FUN_142faa9b0, the 0.589 client reads
    /// it with the same code), from the byte after the sub: u64 <see cref="PlayerGuid"/>, the reply status
    /// (<see cref="Success"/>; <see cref="ErrorCode"/> and <see cref="Unknown28"/> only when it is false), u32 count, then
    /// the <see cref="PropBaseEntry"/> records in wire order. The client asks for it with PropBase 0x09 RequestList, but
    /// live sent it at zone-in; the captured list has 1,982 entries and ends exactly at the end of the packet.
    ///
    /// <para><b>Envelope fields.</b> <see cref="PlayerGuid"/>, <see cref="Success"/>, <see cref="ErrorCode"/> and
    /// <see cref="Unknown28"/> are not per prop; the definition JSON keeps them verbatim in its envelope.</para>
    /// </summary>
    public sealed class PropBaseList : IZoneRecord
    {
        /// <summary>The PropBase base header's u64 (the player the reply is for). The captured list carries
        /// 0x4B561BAE72200691, apparently the capturing player's guid; the server sends it unchanged to every player,
        /// while the tint palette (<see cref="PropTintPalette.PlayerGuid"/>) gets the recipient's guid. Which one live
        /// sent is an open lead (OPEN-LEADS L163, "PropBase u64 vs SendTintList"); keep the value as captured.</summary>
        public ulong PlayerGuid { get; set; }

        /// <summary>The reply status bool (true in the capture). False puts <see cref="ErrorCode"/> and
        /// <see cref="Unknown28"/> on the wire.</summary>
        public bool Success { get; set; } = true;

        /// <summary>Reply +0x24: the error code; on the wire only when <see cref="Success"/> is false.</summary>
        public uint ErrorCode { get; set; }

        /// <summary>Reply +0x28: a u64 that follows the error code (meaning not traced); on the wire only when
        /// <see cref="Success"/> is false.</summary>
        public ulong Unknown28 { get; set; }

        /// <summary>The prop definitions, in wire order (the order is kept: the client gets them as captured).</summary>
        public List<PropBaseEntry> Entries { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            PlayerGuid = reader.ReadULong();
            PropReplyStatus.Read(reader, out bool success, out uint errorCode, out ulong unknown28);
            Success = success;
            ErrorCode = errorCode;
            Unknown28 = unknown28;
            uint count = reader.ReadUInt();
            Entries = new List<PropBaseEntry>();
            for (uint i = 0; i < count; i++)
            {
                var entry = new PropBaseEntry();
                entry.Read(reader);
                Entries.Add(entry);
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(PlayerGuid);
            PropReplyStatus.Write(writer, Success, ErrorCode, Unknown28);
            writer.Write((uint)Entries.Count);
            foreach (PropBaseEntry entry in Entries)
                entry.Write(writer);
        }
    }
}
