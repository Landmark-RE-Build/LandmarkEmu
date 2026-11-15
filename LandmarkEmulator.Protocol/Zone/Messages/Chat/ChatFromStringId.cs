// ChatBase 0x13 sub 0x4 (S→C): ChatFromStringId (rewrite Phase 4, lane L1b, the Chat family's model; its senders,
// Game/Characters/Emotes.cs and, through it, Game/Games/StoryTools, belong to other lanes and send it since wave D).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ChatPacketFromStringId, 0x13 sub 0x4, S→C [P class; 0.589 reader FUN_1432a9950, 0.695 FUN_143356860, handler
    /// FUN_143364980 case 4]: a line from a text id spoken by an entity. Layout: <c>{u64 speaker, u32 text, bool emote
    /// (+0x24), bool (+0x25), bool bubble (+0x26), u32 bubble colour (+0x28), u64 target (+0x38), u64 owner (+0x30), u32
    /// elapsed (+0x40)}</c>. The client fills [*speaker*] / [*target*] / [*owner*] / [*player*] from those entities and
    /// prints nothing when it does not know the speaker; with the bubble set it shows an overhead bubble in the colour (0
    /// white, 1 red, 2 yellow, 3 green, 4 blue); with the emote flag clear the line goes to Say, set to Emote (within the
    /// emote range). The +0x25 bool is passed through to the chat add (meaning open: <see cref="Unknown25"/>). Sent by the
    /// world's emotes (Game/Characters/Emotes.cs, whose notes have the presentation in full).
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.FromStringId, Direction.ToClient)]
    public sealed class ChatFromStringId : ZoneMessage
    {
        public ulong Speaker { get; set; }
        public uint TextId { get; set; }
        public bool Emote { get; set; }

        /// <summary>The bool at +0x25, passed to the client's chat add as its 4th argument (sent false; meaning open).</summary>
        public bool Unknown25 { get; set; }

        public bool Bubble { get; set; }
        public uint BubbleColour { get; set; }
        public ulong Target { get; set; }
        public ulong Owner { get; set; }
        public uint Elapsed { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Speaker = reader.ReadU64();
            TextId = reader.ReadU32();
            Emote = reader.ReadU8() != 0;
            Unknown25 = reader.ReadU8() != 0;
            Bubble = reader.ReadU8() != 0;
            BubbleColour = reader.ReadU32();
            Target = reader.ReadU64();
            Owner = reader.ReadU64();
            Elapsed = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Speaker);
            writer.WriteU32(TextId);
            writer.WriteBool(Emote);
            writer.WriteBool(Unknown25);
            writer.WriteBool(Bubble);
            writer.WriteU32(BubbleColour);
            writer.WriteU64(Target);
            writer.WriteU64(Owner);
            writer.WriteU32(Elapsed);
        }
    }
}
