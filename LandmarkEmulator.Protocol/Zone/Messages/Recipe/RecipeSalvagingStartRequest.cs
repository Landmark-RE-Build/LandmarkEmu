// Recipe 0x42 sub 0x18 (C→S): salvage the items in the slots (rewrite Phase 4 lane L5; read by hand in
// Game/Items/Salvaging before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeSalvagingStartRequestPacket, Recipe 0x42 sub 0x18, C→S (built by the 0.695 client) [P]. Layout:
    /// <c>{u32 recipe, u32 n, n × RecipeSalvageInfoEntry}</c>. As the server always read it, at most 16 entries are read
    /// (more are left in <see cref="Tail"/>), and the count on the wire is kept as it came, so the body writes back the same.
    /// A body that does not read is dropped by the dispatcher with a warning (before, the system caught the read and
    /// logged it at debug level). Answered by the start response (Recipe sub 2) (Game/Items/Salvaging.Start).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.SalvagingStartRequest, Direction.ToServer)]
    public sealed class RecipeSalvagingStartRequest : ZoneMessage
    {
        /// <summary>The most entries the server reads.</summary>
        public const int MaxEntries = 16;

        /// <summary>The count as it came (it can be more than the entries read); 0 for a model built in code.</summary>
        private uint wireCount;

        /// <summary>The salvage recipe.</summary>
        public uint RecipeId { get; set; }
        /// <summary>The slots' items (at most <see cref="MaxEntries"/>).</summary>
        public List<RecipeSalvageInfoEntry> Entries { get; set; } = new();
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            RecipeId = reader.ReadU32();
            wireCount = reader.ReadU32();
            Entries = new List<RecipeSalvageInfoEntry>();
            for (uint i = 0; i < wireCount && i < MaxEntries; i++)
                Entries.Add(reader.ReadRecord<RecipeSalvageInfoEntry>());
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(RecipeId);
            writer.WriteU32(Math.Max(wireCount, (uint)Entries.Count));
            foreach (RecipeSalvageInfoEntry entry in Entries)
                entry.Write(writer);
            writer.WriteBytes(Tail);
        }
    }
}
