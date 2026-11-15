// CorrectNpcHeights 0x114 (C→S, no sub): the client's NPC height corrections (rewrite Phase 4 lane L10, the per-family
// recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketCorrectNpcHeights (0x114, C→S, both builds; 0.695 sender FUN_1433278c0, a callback of the client's batched
    /// actor queries, posted through FUN_1433229e0): u32 game time, Array&lt;u64 character guid&gt;, Array&lt;f32 height&gt;.
    /// One entry per NPC actor (entity type 0x10) whose movement component reports a pending height correction; the
    /// height comes from the actor's physics result (+0x34). The tools' catalogue listed it as S→C: it is client-built.
    /// Layout: <c>{u32 game time, u32 n, n × u64 guid, u32 m, m × f32 height}</c>. Handled by Game.Npc.Creatures.CorrectHeights.
    /// <para>Lenient as the server always read it: each list stops where the body has no whole element left (and
    /// <see cref="ZoneMessage.Truncated"/> is set, the count Read found kept for Write); the counts themselves and the
    /// game time are read strictly (a body too short for them throws and the packet is dropped). Bytes after the heights
    /// are left unread (the dispatcher's trailing-bytes warning, as before).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.CorrectNpcHeights, Direction.ToServer)]
    public sealed class CorrectNpcHeights : ZoneMessage
    {
        /// <summary>The client's game time when it measured the heights.</summary>
        public uint GameTime { get; set; }
        /// <summary>The NPCs' character guids.</summary>
        public List<ulong> Guids { get; set; } = new();
        /// <summary>The corrected heights, one per guid (the handler pairs them by index).</summary>
        public List<float> Heights { get; set; } = new();

        /// <summary>The counts the body gave (Write repeats them for a short body, which held fewer elements).</summary>
        private uint guidCount, heightCount;

        public override void Read(GamePacketReader reader)
        {
            GameTime = reader.ReadU32();
            guidCount = reader.ReadU32();
            for (uint i = 0; i < guidCount && reader.BytesRemaining >= 8; i++)
                Guids.Add(reader.ReadU64());
            heightCount = reader.ReadU32();
            for (uint i = 0; i < heightCount && reader.BytesRemaining >= 4; i++)
                Heights.Add(reader.ReadF32());
            Truncated = Guids.Count < guidCount || Heights.Count < heightCount;
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: the counts it gave and the elements it held (docs/packets/recipe.md "Strict or lenient").
            writer.WriteU32(GameTime);
            writer.WriteU32(Truncated ? guidCount : (uint)Guids.Count);
            foreach (ulong guid in Guids)
                writer.WriteU64(guid);
            writer.WriteU32(Truncated ? heightCount : (uint)Heights.Count);
            foreach (float height in Heights)
                writer.WriteF32(height);
        }
    }
}
