// Command 0x1E sub 0x25 (S→C): the players-on-the-map answer (rewrite Phase 5, lane L13; Game/Sessions/PlayerPositions.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketRequestPlayerPositionsReply, Command 0x1E sub 0x25, S→C (0.695 reader FUN_1433831b0; the 0.589 reader
    /// FUN_1432d63c0 is the same) [P]. Layout: <c>{u64 player (+0x20), bool (+0x28), bool (+0x29), u32 n ×
    /// <see cref="CommandPlayerPosition"/>}</c> (list reader FUN_1433880c0). The client's Command dispatcher (case 0x25)
    /// reads it and frees the list: nothing is stored or shown. The server echoes the request's guid and flags
    /// (Game/Sessions/PlayerPositions.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.RequestPlayerPositionsReply, Direction.ToClient)]
    public sealed class CommandRequestPlayerPositionsReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public bool First { get; set; }
        public bool Second { get; set; }
        public List<CommandPlayerPosition> Players { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            First = reader.ReadBool();
            Second = reader.ReadBool();
            Players = reader.ReadRecords<CommandPlayerPosition>(CommandPlayerPosition.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteBool(First);
            writer.WriteBool(Second);
            writer.WriteRecords(Players);
        }
    }
}
