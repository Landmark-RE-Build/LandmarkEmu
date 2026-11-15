// PlayerUpdate 0x26 sub 0x4D (S→C): who manages an entity's movement (Phase 4 lane L3; written by hand in
// Game/Fixtures/Props.Platforms.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ManagedObject, PlayerUpdate 0x26 sub 0x4D, S→C (reader FUN_142c29910, exactly 30 bytes with the header; handler
    /// FUN_142cdd450 → FUN_142d3b580) [P]. Layout: <c>{u64 object, u64 old manager, u64 new manager}</c>. Every client
    /// takes local management of every prop it spawns and then drops the server's position updates for it; the server
    /// sends this with old manager = the viewer's own player guid and new manager 0 (nobody: the server drives it) right
    /// after each spawn of a moving platform part, so the client removes it from its managed set and clears +0xF4
    /// (trace/0695/agent-platform-collision.md §9; Game/Fixtures/Props.Platforms.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.ManagedObject, Direction.ToClient)]
    public sealed class PlayerUpdateManagedObject : ZoneMessage
    {
        public ulong Object { get; set; }
        public ulong OldManager { get; set; }
        public ulong NewManager { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Object = reader.ReadU64();
            OldManager = reader.ReadU64();
            NewManager = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Object);
            writer.WriteU64(OldManager);
            writer.WriteU64(NewManager);
        }
    }
}
