// ChatBase 0x13 sub 0x5 (S→C): TellEcho (rewrite Phase 4, lane L1b; Game/Social/Chat.cs and SocialServer/ChatService.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TellEchoPacket, 0x13 sub 0x5, S→C [P class; 0.589 reader FUN_1432aa700, handler FUN_1432c0f90, and the 0.695 client's]: the
    /// sender's own copy of a tell, "Chat.WhisperEchoFormat" "To [X]: …". Layout: <c>{u64 target, NameBlock target name, str
    /// message, bool}</c>; the server sends the bool as false (its meaning is open: <see cref="Unknown"/>). Sent by the world
    /// (Game/Social/Chat.cs) and the social service (SocialServer/ChatService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.TellEcho, Direction.ToClient)]
    public sealed class TellEcho : ZoneMessage
    {
        public ulong TargetGuid { get; set; }
        public NameBlock TargetName { get; set; } = new();
        public string Message { get; set; } = "";

        /// <summary>The trailing bool (sent false; meaning open).</summary>
        public bool Unknown { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TargetGuid = reader.ReadU64();
            TargetName = reader.ReadRecord<NameBlock>();
            Message = reader.ReadStr();
            Unknown = reader.ReadU8() != 0;
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(TargetGuid);
            writer.WriteRecord(TargetName);
            writer.WriteStr(Message);
            writer.WriteBool(Unknown);
        }
    }
}
