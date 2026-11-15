// InstancedGame 0x10D: one player row of the scoreboard (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One player of <see cref="InstancedGameScoreboard"/> (+0x30): <c>{u32 team, u64 guid, name {u32 text id, str}, u32 n
    /// × f64 values (the player columns, "Param1".. in the window, sorted by the first), bool}</c>.
    /// </summary>
    public sealed class InstancedGameScoreboardPlayer : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 25;

        public uint Team { get; set; }
        public ulong Guid { get; set; }
        public uint NameId { get; set; }
        public string Name { get; set; } = "";
        public List<double> Values { get; set; } = new();
        public bool Unknown { get; set; }

        public void Read(GamePacketReader reader)
        {
            Team = reader.ReadU32();
            Guid = reader.ReadU64();
            NameId = reader.ReadU32();
            Name = reader.ReadStr();
            Values = reader.ReadList(r => r.ReadF64(), 8);
            Unknown = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Team);
            writer.WriteU64(Guid);
            writer.WriteU32(NameId);
            writer.WriteStr(Name ?? "");
            writer.WriteList(Values, (w, v) => w.WriteF64(v));
            writer.WriteBool(Unknown);
        }
    }
}
