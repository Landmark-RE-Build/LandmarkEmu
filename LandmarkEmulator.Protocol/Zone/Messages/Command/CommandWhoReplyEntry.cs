// One player of the /who answer (CommandWhoReply, Command 0x1E sub 0x02; rewrite Phase 5, lane L13).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WhoData (0.695 reader FUN_143385c40) [P]: <c>{string name, i8, u32 zone id, u32, u32, u32, u64 guid}</c>. The i8
    /// (+0x40) is handed to the Lua hook OnReceiveWho; zone id at +0x44, guid at +0x58. The i8 and the three u32 have no
    /// meaning found in the client and are sent as 0 [I].
    /// </summary>
    public sealed class CommandWhoReplyEntry : IZoneRecord
    {
        public const uint MinimumSize = 29;

        public string Name { get; set; } = "";
        public byte Unknown0 { get; set; }
        public uint Zone { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public ulong Guid { get; set; }

        public void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            Unknown0 = reader.ReadU8();
            Zone = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Guid = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteU8(Unknown0);
            writer.WriteU32(Zone);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU64(Guid);
        }
    }
}
