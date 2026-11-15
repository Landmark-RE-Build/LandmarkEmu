// Claims 0xF9: the site-game block of the claim record and of ClaimInfoUpdate (rewrite Phase 4 lane L2; the Games lane
// fills it from its game in Game/Games/InstancedGames.Network.cs GameInfo).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A build site's game as the claim record and ClaimInfoUpdate carry it (0.589 FUN_142cffe50; 0.695 FUN_142d9fc20
    /// adds the last u32) [P]: <c>{u64 game, u32 state, bool can join, u32 queued, u32 min players, u32 players, u32
    /// difficulty, u32 max players, bool, u32 name text, str name, u32, u32 team count}</c>. The walk-on fill (part_0069
    /// ~20740) reads the entry as +0x148 state, +0x154 max, +0x158 min, +0x15c team count, +0x160 current, +0x164
    /// difficulty; the walk-on window FUN_142dc9660 offers "Switch Team" only when the team count is at least 2. All
    /// zero for a site without a game.
    /// </summary>
    public sealed class ClaimsGameInfo : IZoneRecord
    {
        public ulong Game { get; set; }
        public uint State { get; set; }
        public bool CanJoin { get; set; }
        public uint Queued { get; set; }
        public uint MinPlayers { get; set; }
        public uint Players { get; set; }
        public uint Difficulty { get; set; }
        public uint MaxPlayers { get; set; }
        public bool Unknown0 { get; set; }
        public uint NameId { get; set; }
        public string Name { get; set; } = "";
        public uint Unknown1 { get; set; }
        public uint TeamCount { get; set; }

        public void Read(GamePacketReader reader)
        {
            Game = reader.ReadU64();
            State = reader.ReadU32();
            CanJoin = reader.ReadBool();
            Queued = reader.ReadU32();
            MinPlayers = reader.ReadU32();
            Players = reader.ReadU32();
            Difficulty = reader.ReadU32();
            MaxPlayers = reader.ReadU32();
            Unknown0 = reader.ReadBool();
            NameId = reader.ReadU32();
            Name = reader.ReadStr();
            Unknown1 = reader.ReadU32();
            TeamCount = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Game);
            writer.WriteU32(State);
            writer.WriteBool(CanJoin);
            writer.WriteU32(Queued);
            writer.WriteU32(MinPlayers);
            writer.WriteU32(Players);
            writer.WriteU32(Difficulty);
            writer.WriteU32(MaxPlayers);
            writer.WriteBool(Unknown0);
            writer.WriteU32(NameId);
            writer.WriteStr(Name);
            writer.WriteU32(Unknown1);
            writer.WriteU32(TeamCount);
        }
    }
}
