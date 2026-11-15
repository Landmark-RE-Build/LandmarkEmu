// Command 0x1E sub 0x16 (C→S): the player selected another player (rewrite Phase 5, lane L13; the Command handler's switch ignored it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketPlayerSelect, Command 0x1E sub 0x16, C→S [P]: sent when the player selects another player. The server
    /// has never answered or read it; <see cref="Tail"/> keeps the whole body (its layout is not decoded here).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.PlayerSelect, Direction.ToServer)]
    public sealed class CommandPlayerSelect : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
