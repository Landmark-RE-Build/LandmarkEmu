// PlayerUpdate 0x26 sub 0x73 (S→C): an entity switched on or off (Phase 4 lane L3; written by hand in
// Game/Fixtures/Props.Edit.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetEnabled, PlayerUpdate 0x26 sub 0x73, S→C (handler FUN_142f85dc0 → FUN_1430abea0) [P]. Layout:
    /// <c>{u64 entity, bool enabled}</c>. The client's own copy of a prop's on / off flag: Game/Fixtures/Props.SetEnabled
    /// sends it to everyone who sees the prop after a PropBase 0x1A SetPropEnable, so a pad or flinger switched off stops
    /// firing at once [I: live used it for this]. The client sends the same sub back (C→S,
    /// <see cref="PlayerUpdateSetEnabledFromClient"/>, only logged).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.SetEnabled, Direction.ToClient)]
    public sealed class PlayerUpdateSetEnabled : ZoneMessage
    {
        public ulong Entity { get; set; }
        public bool Enabled { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            Enabled = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            writer.WriteBool(Enabled);
        }
    }
}
