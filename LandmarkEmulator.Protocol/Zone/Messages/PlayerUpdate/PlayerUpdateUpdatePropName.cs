// PlayerUpdate 0x26 sub 0x7C (S→C): a prop entity's shown name (Phase 4 lane L3; written by hand in
// Game/Fixtures/Props.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdatePropName, PlayerUpdate 0x26 sub 0x7C, S→C (0.695 reader FUN_142c4de60, FUN_142cdfa60 case 0x7b; 0.589 reader
    /// FUN_142bb4650, PlayerUpdate_Dispatch case 0x7b) [P]. Layout: <c>{u64 prop, str name}</c>: the prop entity's shown
    /// name; an empty name is replaced by the text of the spawn's NameId (+0x4e98 = spawn +0x58, 0 on the server's
    /// props). Sent for a renamed prop, and for the build menu's label (Game/Fixtures/Props.MenuName.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.UpdatePropName, Direction.ToClient)]
    public sealed class PlayerUpdateUpdatePropName : ZoneMessage
    {
        public ulong Prop { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteStr(Name);
        }
    }
}
