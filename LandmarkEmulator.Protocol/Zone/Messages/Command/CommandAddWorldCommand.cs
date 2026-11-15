// Command 0x1E sub 0x45 (S→C): one server command the client adds (rewrite Phase 5, lane L13; Game/Operations/DynamicCommands.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketAddWorldCommand, Command 0x1E sub 0x45, S→C (0.695 reader FUN_143391be0, handler FUN_1433baf00 case 0x45) [P]. Layout:
    /// <c>{str name}</c>. The client makes the name an alias of its own <c>__sendworldcommand</c>, so typing "/name …" sends
    /// <see cref="CommandExecuteCommand"/> (the name's hash and the rest of the line) on channel 1 (World). Sent by
    /// Game/Operations/DynamicCommands.cs.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.AddWorldCommand, Direction.ToClient)]
    public sealed class CommandAddWorldCommand : ZoneMessage
    {
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader) => Name = reader.ReadStr();

        public override void Write(GamePacketWriter writer) => writer.WriteStr(Name);
    }
}
