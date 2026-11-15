// Command 0x1E sub 0x02 (S→C): the /who answer (rewrite Phase 5, lane L13; the layout Game/Social/Who.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketWhoReply, Command 0x1E sub 0x02, S→C (0.695 reader FUN_143383a70, entries FUN_143385c40, handler
    /// FUN_1433bc350) [P]. Layout: <c>{u32 n, CommandWhoReplyEntry × n, bool namesOnly}</c>. The client prints
    /// "------------------------ Who Results ------------------------" and one "  - name" line per entry; an admin client
    /// also gets ", Zone: [id] name" and the position of entities it has. <see cref="NamesOnly"/> (+0x40 of the packet) is
    /// always false from the server. The 0.695 client has the reply but no request class (OPEN-LEADS L67 a): /who is a
    /// world command of the server's own (Game/Social/Who.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.WhoReply, Direction.ToClient)]
    public sealed class CommandWhoReply : ZoneMessage
    {
        public List<CommandWhoReplyEntry> Players { get; set; } = new();
        public bool NamesOnly { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Players = reader.ReadRecords<CommandWhoReplyEntry>(CommandWhoReplyEntry.MinimumSize);
            NamesOnly = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Players);
            writer.WriteBool(NamesOnly);
        }
    }
}
