// InstancedGame 0x10D: one entry of the team member list (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One entry of <see cref="InstancedGameTeamMembers"/> (reader 0.695 FUN_1434d7e10): <c>{u64 guid (+0x00), i32
    /// (+0x08), str name (+0x10), i32 team (+0x28)}</c>. The team is the client's number: 0 = free for all, teams from 1,
    /// -1 = none (the local player's entry with a team != -1 ends observer mode). The client reads +0x28 for hostility
    /// (FUN_142ea9630: team 0 → everyone is an enemy when InstancedGames_PvPAllowed is set), friendliness (FUN_142ea8f90),
    /// the team colour (palette index: 0 AF7FAF, 1 0034f8, 2 ff0000, 3 D4AB1F, 4 00cc00) and the walk-on window
    /// (FUN_142dc9660). The server writes the team in the +0x08 field too.
    /// </summary>
    public sealed class InstancedGameTeamMember : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 20;

        public ulong Guid { get; set; }
        public int Unknown8 { get; set; }
        public string Name { get; set; } = "";
        public int Team { get; set; }

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Unknown8 = reader.ReadI32();
            Name = reader.ReadStr();
            Team = reader.ReadI32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteI32(Unknown8);
            writer.WriteStr(Name ?? "");
            writer.WriteI32(Team);
        }
    }
}
