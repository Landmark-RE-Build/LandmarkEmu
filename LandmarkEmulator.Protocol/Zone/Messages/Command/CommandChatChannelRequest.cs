// Command 0x1E subs 0x22 / 0x23 (C→S): turn a public chat channel on or off (rewrite Phase 5, lane L13; the world's
// Game/Social/PublicChannels.cs and the social service's ChatService read them by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The shared layout of CommandPacketChatChannelOn (<see cref="CommandChatChannelOn"/>, sub 0x22) and
    /// CommandPacketChatChannelOff (<see cref="CommandChatChannelOff"/>, sub 0x23), C→S [P]: <c>{string channel, tail}</c>,
    /// sent only by Lua Ui.ChannelOn / Ui.ChannelOff. The client has no answer class. Read strictly (a body without the
    /// string is dropped, as both readers dropped it); <see cref="Tail"/>: bytes the server never read.
    /// </summary>
    public abstract class CommandChatChannelRequest : ZoneMessage
    {
        public string Channel { get; set; } = "";
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>True for ChatChannelOn (join), false for ChatChannelOff (leave).</summary>
        public abstract bool On { get; }

        public override void Read(GamePacketReader reader)
        {
            Channel = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Channel);
            writer.WriteBytes(Tail);
        }
    }
}
