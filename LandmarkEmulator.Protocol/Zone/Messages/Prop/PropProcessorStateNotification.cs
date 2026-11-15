// PropBase 0xED sub 0x0C (C→S): the client's placement tool reports its state (Phase 4 lane L3; ignored in
// Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PropProcessorStateNotification, PropBase 0xED sub 0x0C (u8), C→S [P]. Layout: <c>{u32 state, u64, u32}</c>: the
    /// client's placement tool reporting its state. Informational: no reply, and unlike every other prop request it
    /// leaves the build menu's name label up (it is the prop tool's own state report, not a menu action).
    /// <para>Lenient: a body shorter than the 16 bytes reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>); the server ignores it either way. <see cref="Write"/> always writes the three fields.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.PropProcessorStateNotification, Direction.ToServer)]
    public sealed class PropProcessorStateNotification : ZoneMessage
    {
        public uint State { get; set; }
        /// <summary>A u64 the server never read [?].</summary>
        public ulong Unknown4 { get; set; }
        /// <summary>A u32 the server never read [?].</summary>
        public uint UnknownC { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 16)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            State = reader.ReadU32();
            Unknown4 = reader.ReadU64();
            UnknownC = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(State);
                writer.WriteU64(Unknown4);
                writer.WriteU32(UnknownC);
            }
            writer.WriteBytes(Tail);
        }
    }
}
