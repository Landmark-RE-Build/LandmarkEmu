// InstancedGame 0x10D sub 0x15 (S→C): the players of a game and their teams (rewrite Phase 4 lane L6; written by hand
// in Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameTeamMembersPacket, 0x10D sub 0x15 (0.589 0x14), S→C [P] (reader 0.589 FUN_14342bf40 / 0.695
    /// FUN_1434dc380, handler 0.589 FUN_1434390e0 / 0.695 FUN_1434e97c0). Layout: <c>{u32 n, n ×
    /// <see cref="InstancedGameTeamMember"/>}</c>, kept in a map by guid (manager +0x2b8).
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.TeamMembers, Direction.ToClient)]
    public sealed class InstancedGameTeamMembers : ZoneMessage
    {
        public List<InstancedGameTeamMember> Members { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Members = reader.ReadRecords<InstancedGameTeamMember>(InstancedGameTeamMember.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Members);
        }
    }
}
