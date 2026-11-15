// Command 0x1E sub 0x20 (C→S): ignore or stop ignoring a player (rewrite step W0.7, the second pilot family's request;
// the world's Game/Social/Ignores.cs and the social service read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketIgnoreRequest, Command 0x1E sub 0x20, C→S (the class's functions in the 0.695 and 0.589
    /// clients) [P: captured from the client]. Layout: <c>{u64 guid, NameBlock name, u8 ignore, tail}</c>.
    /// <list type="bullet">
    ///   <item><see cref="Guid"/>: the character, or 0 when the client ignores by name (Lua Ui.IgnorePlayer; the
    ///     right-click menu's Ignore / Stop ignoring and Ui.IgnorePlayerByGuid / StopIgnoringPlayerByGuid send the
    ///     guid).</item>
    ///   <item><see cref="Name"/>: the name as typed (first and last part).</item>
    ///   <item><see cref="Ignore"/>: 1 ignore, 0 stop ignoring; any value but 0 ignores (the server always read it as
    ///     <c>byte != 0</c>).</item>
    ///   <item><see cref="Tail"/>: bytes after the request, which the server never read (kept, so a longer body still
    ///     reads without a warning, as before).</item>
    /// </list>
    /// A body too short for these fields does not read and the dispatcher drops it (as both readers dropped it). The
    /// world hands the request to the social service (in process: Game/Social/Ignores.Request; remote: the bytes the
    /// client sent, <see cref="ZoneMessage.Source"/>), which answers with <see cref="IgnoreAdd"/> / <see cref="IgnoreRemove"/>
    /// or a system line.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.IgnoreRequest, Direction.ToServer)]
    public sealed class CommandIgnoreRequest : ZoneMessage
    {
        public ulong Guid { get; set; }
        public NameBlock Name { get; set; } = new();
        public byte Ignore { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadRecord<NameBlock>();
            Ignore = reader.ReadU8();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteRecord(Name);
            writer.WriteU8(Ignore);
            writer.WriteBytes(Tail);
        }
    }
}
