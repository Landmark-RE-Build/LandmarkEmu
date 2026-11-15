// Command 0x1E sub 0x3B (C→S): /afk (rewrite Phase 5, lane L13; the Command handler's switch passed the body on as bytes).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketAFKRequest, Command 0x1E sub 0x3B, C→S [P]. Layout: <c>{tail}</c>: the player typed /afk. The server reads no field: it toggles their away state and tells the landscape (Game/Sessions/Afk.cs). Whatever the body holds is the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.AFK, Direction.ToServer)]
    public sealed class CommandAfk : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
