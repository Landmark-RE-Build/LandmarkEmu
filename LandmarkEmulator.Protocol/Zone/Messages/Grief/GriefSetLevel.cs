// GriefBase 0xC0 sub 2 (S→C): the grief level changed (rewrite Phase 4 lane L9; written by hand in Game/Combat/Grief.cs
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GriefSetLevel (the client's SetGriefLevel), 0xC0 sub 2, S→C (reader 0.695 FUN_142ee1ce0, disassembled: the two i32
    /// go to FUN_142ee1850 as old / new) [P]. Layout: <c>{i32 old, i32 new}</c>. The client prints "You have entered / left
    /// grief level %d" (levels 1-3) and calls HudHandler:OnGriefLevelChanged(old, new); level 4 and up lock the knife,
    /// quick-use slots and the fire modes that are not grief-immune (Game/Combat/Grief.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Grief, GriefSub.SetLevel, Direction.ToClient)]
    public sealed class GriefSetLevel : ZoneMessage
    {
        public int Old { get; set; }
        public int New { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Old = reader.ReadI32();
            New = reader.ReadI32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteI32(Old);
            writer.WriteI32(New);
        }
    }
}
