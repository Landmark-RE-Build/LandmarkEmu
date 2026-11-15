// InstancedGame 0x10D sub 7 (S→C): a kill feed or status feed line (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameEventPacket, 0x10D sub 7, S→C [P] (reader 0.589 FUN_143427430 / 0.695 FUN_1434d6eb0, handler 0.589
    /// FUN_143437440 / 0.695 FUN_1434e7900). Layout (0.695): <c>{u32 type, i32 team (+0x1c), i32 other team (+0x20, -1
    /// none), u64 actor, u64 other actor, str target name (+0x38), str source name (+0x50), u32 object text id (+0x68), i32
    /// point count (+0x6c)}</c> (0.589 ended with the text id). Types: 1 enemy kill, 2 team kill, 3 self kill, 4
    /// environment kill, 7 flag taken, 8 flag captured, 9 control point taken, 10 / 11 (0.695 only) point grants to a
    /// player / a team. The client adds a feed line and plays its sound; the teams are the client's numbers, named
    /// through InstancedGame.Teams.DefaultName_&lt;id&gt; and coloured palette[id % 11] (-1 FFFFFF). The handler names
    /// "targetPlayer" / "sourcePlayer" from the actors' entities and uses the strings only for an actor it does not
    /// know; the text id fills "object" (empty when 0), the point count the point-grant lines.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.Event, Direction.ToClient)]
    public sealed class InstancedGameEvent : ZoneMessage
    {
        public uint Type { get; set; }
        public int Team { get; set; }
        public int OtherTeam { get; set; }
        public ulong Actor { get; set; }
        public ulong OtherActor { get; set; }
        public string TargetName { get; set; } = "";
        public string SourceName { get; set; } = "";
        public uint ObjectTextId { get; set; }
        public int PointCount { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            Team = reader.ReadI32();
            OtherTeam = reader.ReadI32();
            Actor = reader.ReadU64();
            OtherActor = reader.ReadU64();
            TargetName = reader.ReadStr();
            SourceName = reader.ReadStr();
            ObjectTextId = reader.ReadU32();
            PointCount = reader.ReadI32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteI32(Team);
            writer.WriteI32(OtherTeam);
            writer.WriteU64(Actor);
            writer.WriteU64(OtherActor);
            writer.WriteStr(TargetName ?? "");
            writer.WriteStr(SourceName ?? "");
            writer.WriteU32(ObjectTextId);
            writer.WriteI32(PointCount);
        }
    }
}
