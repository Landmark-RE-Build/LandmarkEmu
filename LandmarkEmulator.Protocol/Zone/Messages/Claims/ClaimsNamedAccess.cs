// Claims 0xF9: one row of the claim record's named Special Access list (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One row of the named Special Access list of <see cref="ClaimsRecord"/> (elements FUN_142d022d0): <c>{u64 player,
    /// str name, u32 access, bool}</c>.
    /// </summary>
    public sealed class ClaimsNamedAccess : IZoneRecord
    {
        public const uint MinimumSize = 17;

        public ulong Guid { get; set; }
        public string Name { get; set; } = "";
        public uint Access { get; set; }
        public bool Unknown0 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
            Access = reader.ReadU32();
            Unknown0 = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
            writer.WriteU32(Access);
            writer.WriteBool(Unknown0);
        }
    }
}
