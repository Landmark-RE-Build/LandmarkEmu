// Inspect 0x91 sub 1 (S→C): StartInspect, the answer to RequestInspectPlayer (rewrite Phase 4 lane L10, the per-family
// recipe in docs/packets/recipe.md; written by hand in Game/Characters/Inspect.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// StartInspectPacket, InspectBase 0x91 sub 1, S→C (0.695 reader FUN_142c4e670 / body FUN_142c2f8c0; trace/0695/
    /// packets-695.md §2): <c>{u64 character, u32 n, n bytes of blob}</c>. The client parses the blob into an InspectProxy
    /// (FUN_143089c10) and shows it in InspectWidget (Character.InspectData). The blob, in order:
    /// <list type="number">
    /// <item>u32 n × {u32 key, u32 value}: profile entries (L28; the server sends none).</item>
    /// <item>u32 Luminary Score.</item>
    /// <item>u32 number of build sites.</item>
    /// <item>u32 n × u64 site id (the client counts those its gallery knows as NumberOfGalleryListings).</item>
    /// <item>string bio.</item>
    /// <item>u32 (InspectProxy +0x110, meaning not found: L28; 0).</item>
    /// <item>u32 n × {i32 equipment slot, item record (FUN_142c208e0 = the 0.589 record), item definition (u16 packed
    /// size, u16 size, LZ4 ClientItemDefinition, FUN_142c19850)}: the equipped items.</item>
    /// <item>u32 (InspectProxy +0x11c, L28; 0).</item>
    /// </list>
    /// Built by Game.Characters.Inspect.Start.
    /// </summary>
    [ZoneMessage(ZoneBase.Inspect, InspectSub.StartInspect, Direction.ToClient)]
    public sealed class InspectStartInspect : ZoneMessage
    {
        /// <summary>The inspected character.</summary>
        public ulong Character { get; set; }
        /// <summary>Profile entries {u32 key, u32 value} (L28: none sent).</summary>
        public List<InspectProfileEntry> ProfileEntries { get; set; } = new();
        /// <summary>The inspected character's Luminary Score.</summary>
        public uint LuminaryScore { get; set; }
        /// <summary>The number of build sites (the server sends the length of <see cref="BuildSites"/>).</summary>
        public uint BuildSiteCount { get; set; }
        /// <summary>The build site ids.</summary>
        public List<ulong> BuildSites { get; set; } = new();
        public string Bio { get; set; } = "";
        /// <summary>InspectProxy +0x110, meaning not found (L28); the server sends 0.</summary>
        public uint Unknown110 { get; set; }
        /// <summary>The equipped items.</summary>
        public List<InspectEquippedItem> Equipped { get; set; } = new();
        /// <summary>InspectProxy +0x11c, meaning not found (L28); the server sends 0.</summary>
        public uint Unknown11C { get; set; }
        /// <summary>Blob bytes after the last field (none from the server).</summary>
        public byte[] BlobTail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Character = reader.ReadU64();
            var blob = new GamePacketReader(reader.ReadBytes(reader.ReadU32()));
            ProfileEntries = blob.ReadList(InspectProfileEntry.Read, InspectProfileEntry.MinimumSize);
            LuminaryScore = blob.ReadU32();
            BuildSiteCount = blob.ReadU32();
            BuildSites = blob.ReadList(r => r.ReadU64(), 8);
            Bio = blob.ReadStr();
            Unknown110 = blob.ReadU32();
            Equipped = blob.ReadList(InspectEquippedItem.Read, InspectEquippedItem.MinimumSize);
            Unknown11C = blob.ReadU32();
            BlobTail = blob.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            byte[] blob = GamePacketWriter.Build(w =>
            {
                w.WriteList(ProfileEntries, (x, e) => e.Write(x));
                w.WriteU32(LuminaryScore);
                w.WriteU32(BuildSiteCount);
                w.WriteList(BuildSites, (x, s) => x.WriteU64(s));
                w.WriteStr(Bio);
                w.WriteU32(Unknown110);
                w.WriteList(Equipped, (x, e) => e.Write(x));
                w.WriteU32(Unknown11C);
                w.WriteBytes(BlobTail);
            });
            writer.WriteU64(Character);
            writer.WriteU32((uint)blob.Length);
            writer.WriteBytes(blob);
        }
    }

    /// <summary>A profile entry of <see cref="InspectStartInspect"/>: <c>{u32 key, u32 value}</c> (L28).</summary>
    public sealed class InspectProfileEntry
    {
        public const uint MinimumSize = 8;
        public uint Key { get; set; }
        public uint Value { get; set; }

        public static InspectProfileEntry Read(GamePacketReader reader) => new() { Key = reader.ReadU32(), Value = reader.ReadU32() };

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Key);
            writer.WriteU32(Value);
        }
    }

    /// <summary>
    /// An equipped item of <see cref="InspectStartInspect"/>: <c>{i32 equipment slot, item record, item definition entry
    /// {u16 packed size, u16 size, LZ4 block}}</c>. The item record is <see cref="InventoryItem"/> as
    /// <see cref="InventoryItem.WriteRecord"/> writes it (without the login list's extra byte); the definition entry is
    /// the one of the login list (Records/Definitions/Items/ItemDefinitionList).
    /// </summary>
    public sealed class InspectEquippedItem
    {
        /// <summary>The slot and the definition entry's two sizes (the item record is longer still).</summary>
        public const uint MinimumSize = 4 + 4;
        /// <summary>The item definition's EquipmentSlotDefinitions id.</summary>
        public uint Slot { get; set; }
        public InventoryItem Item { get; set; } = new();
        /// <summary>The definition entry's decompressed size.</summary>
        public ushort DefinitionSize { get; set; }
        /// <summary>The definition entry's LZ4 block (its length is the entry's packed size).</summary>
        public byte[] DefinitionBlock { get; set; } = Array.Empty<byte>();

        /// <summary>An entry from an item and its definition's login-list entry ({u16 packed size, u16 size, block}).</summary>
        public static InspectEquippedItem Of(uint slot, InventoryItem item, byte[] definitionEntry)
        {
            var reader = new GamePacketReader(definitionEntry);
            ushort packed = reader.ReadU16();
            ushort size = reader.ReadU16();
            return new InspectEquippedItem { Slot = slot, Item = item, DefinitionSize = size, DefinitionBlock = reader.ReadBytes(packed) };
        }

        public static InspectEquippedItem Read(GamePacketReader reader)
        {
            var entry = new InspectEquippedItem { Slot = reader.ReadU32() };
            entry.Item.Read(reader);
            // InventoryItem.Read takes the login list's extra byte after an owned item of containers 0-11; this record
            // has none (InventoryItem.WriteRecord), so the byte goes back.
            if (entry.Item.HasExtra)
                reader.ReverseBytePosition(1);
            ushort packed = reader.ReadU16();
            entry.DefinitionSize = reader.ReadU16();
            entry.DefinitionBlock = reader.ReadBytes(packed);
            return entry;
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Slot);
            Item.WriteRecord(writer);
            writer.WriteU16((ushort)DefinitionBlock.Length);
            writer.WriteU16(DefinitionSize);
            writer.WriteBytes(DefinitionBlock);
        }
    }
}
