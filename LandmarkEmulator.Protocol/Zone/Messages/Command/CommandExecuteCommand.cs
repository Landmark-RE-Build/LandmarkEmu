// Command 0x1E sub 0x47 (C→S): a command added one at a time was typed (rewrite Phase 5, lane L13; Game/Operations/DynamicCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketExecuteCommand, Command 0x1E sub 0x47, C→S (0.695 ctor FUN_143397d00: +0x20 u32, +0x28 string; sent by
    /// FUN_1433b6900 on channel 1 or FUN_1433b6fb0 on channel 0) [P layout fields; the u32-then-string wire order is the
    /// struct order, I]. Layout: <c>{u32 hash, str line, tail}</c>: the hash of a name the server added with
    /// <see cref="CommandAddWorldCommand"/> / <see cref="CommandAddZoneCommand"/> and the rest of the typed line. Read
    /// strictly: a body that ends early is dropped (Game/Operations/DynamicCommands.cs runs the command).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ExecuteCommand, Direction.ToServer)]
    public sealed class CommandExecuteCommand : ZoneMessage
    {
        public uint Hash { get; set; }
        public string Line { get; set; } = "";
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Hash = reader.ReadU32();
            Line = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Hash);
            writer.WriteStr(Line);
            writer.WriteBytes(Tail);
        }
    }
}
