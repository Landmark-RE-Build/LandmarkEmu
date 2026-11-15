// Command 0x1E sub 0x4ED (C→S): the admin prop wipe (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketDeleteAllProps, Command 0x1E sub 0x4ED, C→S (writer FUN_143389990) [P]: header only, no body;
    /// /prop reset_zone_and_wipe_db_forever_with_no_undo. Layout: <c>{tail}</c> (bytes the server never read).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.DeleteAllProps, Direction.ToServer)]
    public sealed class CommandDeleteAllProps : ZoneMessage
    {
        /// <summary>The body, as it came (the server only logs it).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
