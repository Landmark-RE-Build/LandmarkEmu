// Command 0x1E sub 0x42A (S→C): the echo of the admin /clienttime (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketClientTime, Command 0x1E sub 0x42A, S→C: <see cref="CommandClientTimeRequest"/> echoed to the
    /// sender. Read by FUN_143381ee0 → handler FUN_1433ba260 (admin-gated by the admin-player flag +0x7b0d8, mode − 1 &lt; 7),
    /// which applies it to the client's own clock, ClientGameTimeManager DAT_1454319a0 (the 7-entry jump table at
    /// 0x1433ba644; agent-leads-sweep.md L106) [P]. Layout: <c>{u32 mode, u32 a, u32 b, u32 c}</c>, as the request.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ClientTime, Direction.ToClient)]
    public sealed class CommandClientTime : ZoneMessage
    {
        public uint Mode { get; set; }
        public uint A { get; set; }
        public uint B { get; set; }
        public uint C { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Mode = reader.ReadU32();
            A = reader.ReadU32();
            B = reader.ReadU32();
            C = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Mode);
            writer.WriteU32(A);
            writer.WriteU32(B);
            writer.WriteU32(C);
        }
    }
}
