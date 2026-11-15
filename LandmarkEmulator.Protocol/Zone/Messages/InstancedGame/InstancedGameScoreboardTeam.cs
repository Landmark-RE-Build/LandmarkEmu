// InstancedGame 0x10D: one team row of the scoreboard (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One team of <see cref="InstancedGameScoreboard"/> (+0x18): <c>{u32 id, name {u32 text id, str}, u32 n × f64 values
    /// (the team columns), bool}</c>.
    /// </summary>
    public sealed class InstancedGameScoreboardTeam : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 17;

        public uint Id { get; set; }
        public uint NameId { get; set; }
        public string Name { get; set; } = "";
        public List<double> Values { get; set; } = new();
        public bool Unknown { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            NameId = reader.ReadU32();
            Name = reader.ReadStr();
            Values = reader.ReadList(r => r.ReadF64(), 8);
            Unknown = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(NameId);
            writer.WriteStr(Name ?? "");
            writer.WriteList(Values, (w, v) => w.WriteF64(v));
            writer.WriteBool(Unknown);
        }
    }
}
