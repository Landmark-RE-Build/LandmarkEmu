// ClientUpdate 0x29 sub 0x2C (S→C): calculated stat values on an entity (rewrite Phase 4 lane L9: new form with a
// Read; a legacy-form, write-only model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Sets calculated stat values on an entity; this is what fills the client's ClientCalculatedStatManager
    /// (0.589 client: ClientUpdatePacketUpdateCalculatedStats). Layout: <c>{u64 entity, u32 count, count × {u32 stat, f32
    /// value}}</c> [P].
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.UpdateCalculatedStats, Direction.ToClient)]
    public sealed class ClientUpdateUpdateCalculatedStats : ZoneMessage
    {
        public ulong Guid { get; set; }
        public List<(uint StatId, float Value)> Stats { get; private set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Stats = reader.ReadList(r => (r.ReadU32(), r.ReadF32()), 8);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.Write(Guid);
            writer.Write((uint)Stats.Count);
            foreach ((uint statId, float value) in Stats)
            {
                writer.Write(statId);
                writer.Write(value);
            }
        }
    }
}
