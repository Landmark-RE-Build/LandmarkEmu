// Command 0x1E sub 0x4CC (C→S): the admin monitor's zone population (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Monitor.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketZonePlayerCount, Command 0x1E sub 0x4CC, C→S [P]: u32 0 at +0x20 (builder FUN_1432262a0, only from
    /// the monitor draw FUN_14321e590 behind +0x342A8; sender FUN_14321ccd0). Its reply would fill monitor +0x34288 ("Zone
    /// Pop: %i"), which nothing in the exe writes, so it has no reader [P]; the implied reply body is a u32 count [I].
    /// Layout: <c>{tail}</c> (the u32 is only logged).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ZonePlayerCount, Direction.ToServer)]
    public sealed class CommandZonePlayerCount : ZoneMessage
    {
        /// <summary>The body, as it came (the server only logs it).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
