// Claims 0xF9: one Special Access entry of the claim record (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One Special Access entry of <see cref="ClaimsRecord"/>: <c>{u64 player or guild, u32 permission mask}</c>.
    /// </summary>
    public sealed class ClaimsAccessEntry : IZoneRecord
    {
        public const uint MinimumSize = 12;

        public ulong Guid { get; set; }
        public uint Mask { get; set; }

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Mask = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteU32(Mask);
        }
    }
}
