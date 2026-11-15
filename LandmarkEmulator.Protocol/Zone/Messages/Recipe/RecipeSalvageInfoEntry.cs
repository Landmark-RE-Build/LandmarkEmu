// One salvage slot of a Recipe 0x42 sub 0x18 SalvagingStartRequest (rewrite Phase 4 lane L5).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::SalvageInfoEntry, one entry of <see cref="RecipeSalvagingStartRequest"/> [P: the client's builder
    /// fills an Array&lt;SalvageInfoEntry&gt;]. Layout: <c>{u64 item guid, str, str, u32, u32}</c>; the server
    /// uses the guid only. The two strings and the two u32 are not traced yet (<see cref="Unknown1"/> ..
    /// <see cref="Unknown4"/>, OPEN-LEADS).
    /// </summary>
    public sealed class RecipeSalvageInfoEntry : IZoneRecord
    {
        /// <summary>The smallest entry: a guid, two empty strings and two u32.</summary>
        public const uint MinimumSize = 24;

        public ulong Guid { get; set; }
        public string Unknown1 { get; set; } = "";
        public string Unknown2 { get; set; } = "";
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Unknown1 = reader.ReadStr();
            Unknown2 = reader.ReadStr();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Unknown1);
            writer.WriteStr(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Unknown4);
        }
    }
}
