// PropTintPalette.cs: the body of the PropBase 0x17 AvailableTintsReply (the prop tint palette) after its u8 sub
// (rewrite step S2, the definition codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The prop tint palette, PropBase 0xED sub 0x17 AvailableTintsReply (the 0.695 client's reader, a
    /// PropPacketAvailableTintsPacketReply), from the byte after the sub: u64 <see cref="PlayerGuid"/>, the reply status
    /// (<see cref="Success"/>; <see cref="ErrorCode"/> and <see cref="Unknown28"/> only when it is false), the tint groups
    /// (u32 count, <see cref="PropTintGroup"/> each) and the tints (u32 count, <see cref="PropTintValue"/> each). The
    /// client accepts the reply only when it reads to its last byte. The server sends it at login and whenever the
    /// build tray's tint tab asks (AvailableTintsRequest 0x18). Captured: 1 group, 59 tints, 3,066 bytes with the sub.
    ///
    /// <para><b>Envelope fields.</b> <see cref="PlayerGuid"/>, <see cref="Success"/>, <see cref="ErrorCode"/> and
    /// <see cref="Unknown28"/> are not per tint; the definition JSON keeps them verbatim in its envelope.</para>
    /// </summary>
    public sealed class PropTintPalette : IZoneRecord
    {
        /// <summary>The PropBase base header's u64: the player the palette is sent to. A per-send value: the sender sets
        /// it to the recipient's guid (as the server does today, writing over these bytes of the captured palette). The
        /// capture holds 0x4B561BAE72200691, the same u64 as the captured prop list (<see cref="PropBaseList.PlayerGuid"/>,
        /// which the server sends unchanged; OPEN-LEADS L163, "PropBase u64 vs SendTintList"); it only matters for the
        /// dump round trip and is kept as captured.</summary>
        public ulong PlayerGuid { get; set; }

        /// <summary>The reply status bool (true in the capture). False puts <see cref="ErrorCode"/> and
        /// <see cref="Unknown28"/> on the wire.</summary>
        public bool Success { get; set; } = true;

        /// <summary>Reply +0x24: the error code; on the wire only when <see cref="Success"/> is false.</summary>
        public uint ErrorCode { get; set; }

        /// <summary>Reply +0x28: a u64 that follows the error code (meaning not traced); on the wire only when
        /// <see cref="Success"/> is false.</summary>
        public ulong Unknown28 { get; set; }

        /// <summary>The tint groups, in wire order.</summary>
        public List<PropTintGroup> Groups { get; set; } = new();

        /// <summary>The tints, in wire order.</summary>
        public List<PropTintValue> Tints { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            PlayerGuid = reader.ReadULong();
            PropReplyStatus.Read(reader, out bool success, out uint errorCode, out ulong unknown28);
            Success = success;
            ErrorCode = errorCode;
            Unknown28 = unknown28;
            uint groups = reader.ReadUInt();
            Groups = new List<PropTintGroup>();
            for (uint i = 0; i < groups; i++)
            {
                var group = new PropTintGroup();
                group.Read(reader);
                Groups.Add(group);
            }
            uint tints = reader.ReadUInt();
            Tints = new List<PropTintValue>();
            for (uint i = 0; i < tints; i++)
            {
                var tint = new PropTintValue();
                tint.Read(reader);
                Tints.Add(tint);
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(PlayerGuid);
            PropReplyStatus.Write(writer, Success, ErrorCode, Unknown28);
            writer.Write((uint)Groups.Count);
            foreach (PropTintGroup group in Groups)
                group.Write(writer);
            writer.Write((uint)Tints.Count);
            foreach (PropTintValue tint in Tints)
                tint.Write(writer);
        }
    }
}
