// ChatBase 0x13 sub 0x1 (both directions): PacketChat (rewrite Phase 4, lane L1b; Game/Social/Chat.cs and
// SocialServer/ChatService.cs read and wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketChat, 0x13 sub 0x1, both directions [P class; 0.589 writer FUN_1432a93e0 and its two readers,
    /// 0.695 FUN_143356a90 and one more 0.695 function]: a chat line. Layout: <c>{u16 kind, u16 channel, u64 from, u64 to, NameBlock from
    /// name, NameBlock to name, str message, trailing}</c>.
    /// <list type="bullet">
    /// <item><see cref="Kind"/>: 0 a message; 2 "User '[target]' not found." (UI.ChatPacketInvalidTarget), 3 "User '[target]'
    /// is offline." (Chat.WhisperTargetOffline), both about the to name (client FUN_1432b7bc0 case 1).</item>
    /// <item><see cref="Channel"/>: the wire channel, ChatChannels.txt row - 1 (Game/Social/Chat.cs lists them).</item>
    /// <item><see cref="Trailing"/>: the client's block after the message (writer FUN_1433562c0, reader FUN_143356a90): the
    /// fixed <see cref="ChatTrailer"/> (<see cref="TrailingFixedLength"/> bytes), then on channel 9 a u16 public channel id
    /// and on channel 10 the room name string. The server passes it through unchanged and reads only the public channel id
    /// and the room name (<see cref="PublicChannelOf"/>, <see cref="RoomNameOf"/>).</item>
    /// </list>
    /// From the client the sender fields are ignored (the server fills in the real sender). Handled by WorldServer
    /// Network/Handlers/Social/ChatHandler (Game/Social/Chat.cs); sent by the world and by the social service
    /// (SocialServer/ChatService.cs). Strict up to the message, as the server always read it (a short body was dropped);
    /// everything after it is <see cref="Trailing"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.Chat, Direction.Both)]
    public sealed class PacketChat : ZoneMessage
    {
        /// <summary>The fixed part of <see cref="Trailing"/>: vec4, u64, u32 × 3, u8 × 2.</summary>
        public const int TrailingFixedLength = 16 + 8 + 4 + 4 + 4 + 1 + 1;

        /// <summary>The kinds the server uses: a message, "not found", "is offline".</summary>
        public const ushort KindMessage = 0, KindTargetNotFound = 2, KindTargetOffline = 3;

        public ushort Kind { get; set; }
        public ushort Channel { get; set; }
        public ulong FromGuid { get; set; }
        public ulong ToGuid { get; set; }
        public NameBlock FromName { get; set; } = new();
        public NameBlock ToName { get; set; } = new();
        public string Message { get; set; } = "";

        /// <summary>The client's trailing block, passed through unchanged (see the class summary).</summary>
        public byte[] Trailing { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// A line as the server writes it: the names as first names (null: empty), the trailing block as given (null:
        /// none).
        /// </summary>
        public static PacketChat Of(ushort kind, ushort channel, ulong from, string fromName, ulong to, string toName, string message,
            byte[] trailing)
            => new()
            {
                Kind = kind, Channel = channel, FromGuid = from, ToGuid = to, FromName = NameOf(fromName), ToName = NameOf(toName),
                Message = message, Trailing = trailing ?? Array.Empty<byte>(),
            };

        public override void Read(GamePacketReader reader)
        {
            Kind = reader.ReadU16();
            Channel = reader.ReadU16();
            FromGuid = reader.ReadU64();
            ToGuid = reader.ReadU64();
            FromName = reader.ReadRecord<NameBlock>();
            ToName = reader.ReadRecord<NameBlock>();
            Message = reader.ReadStr();
            Trailing = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU16(Kind);
            writer.WriteU16(Channel);
            writer.WriteU64(FromGuid);
            writer.WriteU64(ToGuid);
            writer.WriteRecord(FromName);
            writer.WriteRecord(ToName);
            writer.WriteStr(Message);
            writer.WriteBytes(Trailing);
        }

        /// <summary>A name as the server writes it: the first name, the rest empty (null: empty).</summary>
        public static NameBlock NameOf(string first) => new() { First = first ?? "" };

        /// <summary>
        /// The room a channel-10 line is for: the string after the fixed trailing block (the second field there is a u64,
        /// not a string: read as a string it shifted every later field by 4 bytes and lost the room name). Null when
        /// unreadable.
        /// </summary>
        public static string RoomNameOf(byte[] trailing)
        {
            try
            {
                var r = new GamePacketReader(trailing);
                r.ReadBytes(TrailingFixedLength);
                return r.ReadString();
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// The public channel a channel-9 line is for: the u16 after the fixed trailing block (client reader FUN_143356a90 →
        /// +0x20). <see cref="ushort.MaxValue"/> when missing (the client's default +0x20 is -1).
        /// </summary>
        public static ushort PublicChannelOf(byte[] trailing)
            => trailing != null && trailing.Length >= TrailingFixedLength + 2 ? BitConverter.ToUInt16(trailing, TrailingFixedLength) : ushort.MaxValue;
    }
}
