// UpdatePropInteractionState 0xFD (C→S, no sub): a prop setting changed in its settings window (Phase 4 lane L3; read
// by hand in Game/Fixtures/PropSettings.Handle before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdatePropInteractionState 0xFD, C→S, no sub: the client sends the server's state layout back when a setting
    /// changes in a prop's settings window (behaviour 2). The whole layout (0.695 reader FUN_142b94680) [P]:
    /// <c>{u64 prop, u32 behaviour, i32 key, state {u32 value, u32 previous, u64, u32 n × i32, u32 n × str}, bool}</c>;
    /// behaviours: 0 simple animation, 1 composite effect, 2 setting, 3 Morpheme request, 4 restriction, 5 graphics. The
    /// server reads the first 20 bytes, <c>{u64 prop, u32 behaviour, i32 key hash (Game/Fixtures/PropSettings.KeyHash),
    /// i32 value}</c>, and keeps the rest (previous, the lists, the bool) as <see cref="Tail"/>. The server's S→C
    /// states are <see cref="UpdatePropInteractionState"/>.
    /// <para>Lenient: a body shorter than 20 bytes reads as <see cref="ZoneMessage.Truncated"/> with every byte in
    /// <see cref="Tail"/> and the fields 0; the server ignores it without a warning (as the old reader returned on a
    /// short body; <see cref="Write"/> always writes the four fields, so a truncated request does not write back as it
    /// came). Handled by Game/Fixtures/PropSettings.Change.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.UpdatePropInteractionState, Direction.ToServer)]
    public sealed class UpdatePropInteractionStateRequest : ZoneMessage
    {
        /// <summary>The bytes of the four fields the server reads.</summary>
        public const int FieldsSize = 20;

        public ulong Prop { get; set; }
        public uint Behaviour { get; set; }
        public int Key { get; set; }
        public int Value { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < FieldsSize)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Prop = reader.ReadU64();
            Behaviour = reader.ReadU32();
            Key = reader.ReadI32();
            Value = reader.ReadI32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Prop);
                writer.WriteU32(Behaviour);
                writer.WriteI32(Key);
                writer.WriteI32(Value);
            }
            writer.WriteBytes(Tail);
        }
    }
}
