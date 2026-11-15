// PlayerUpdate 0x26 sub 0x43 (S→C): a revive channel broke off (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Health.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// StopRevive, PlayerUpdate 0x26 sub 0x43, S→C (reader FUN_142bb4370) [P]. Layout: <c>{u64 dead, u64 reviver, bool}</c>.
    /// Hides the reviver's bar (FUN_142ea23c0) and clears the dead player's record (FUN_142e2b210). The server always
    /// sends the bool false; what true would mean is not decoded. Sent by Game/Combat/Health when a revive breaks off
    /// (the reviver dies, leaves or walks away, the dead player respawns).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.StopRevive, Direction.ToClient)]
    public sealed class PlayerUpdateStopRevive : ZoneMessage
    {
        public ulong Dead { get; set; }
        public ulong Reviver { get; set; }

        /// <summary>Not decoded; the server sends false.</summary>
        public bool Unknown10 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Dead = reader.ReadU64();
            Reviver = reader.ReadU64();
            Unknown10 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Dead);
            writer.WriteU64(Reviver);
            writer.WriteBool(Unknown10);
        }
    }
}
