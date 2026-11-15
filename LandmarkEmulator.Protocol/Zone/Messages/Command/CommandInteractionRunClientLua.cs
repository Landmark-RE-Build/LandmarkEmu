// Command 0x1E sub 0x53 (S→C): run a Lua function in the client (rewrite Phase 5, lane L13; Game/ClientUi/ClientLua.cs built it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketInteractionRunClientLua, Command 0x1E sub 0x53, S→C (reader 0.695 FUN_1432d5aa0, handled by
    /// FUN_143311920) [P]. Layout: <c>{str function, f32 a, f32 b, f32 c}</c>. The client calls the function by name
    /// (FUN_142e3d110) with the three numbers; a "Table:Method" name is a method call (the table is passed as self).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.InteractionRunClientLua, Direction.ToClient)]
    public sealed class CommandInteractionRunClientLua : ZoneMessage
    {
        public string Function { get; set; } = "";
        public float A { get; set; }
        public float B { get; set; }
        public float C { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Function = reader.ReadStr();
            A = reader.ReadF32();
            B = reader.ReadF32();
            C = reader.ReadF32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Function);
            writer.WriteF32(A);
            writer.WriteF32(B);
            writer.WriteF32(C);
        }
    }
}
