// Inventory 0x2D sub 0x12 (S→C): an item tooltip (rewrite Phase 4 lane L5; a hand-built body behind the InventoryBase opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketItemTooltipReply, Inventory 0x2D sub 0x12, S→C (reader FUN_142e784e0, shown by FUN_143463610; 0.695:
    /// reader FUN_142f17070, item record FUN_142f17a30 at reply +0x18) [P]. The tooltip is built from an item record whose
    /// blob is the item definition exactly as in the item definitions packet; the client parses it. A definition tooltip
    /// (hovering a collection entry) is keyed by definition id, an instance tooltip by guid. What the item shows
    /// (<see cref="ItemTooltip"/>) is made by the game module from the item definition (Game/Inventory/ItemTooltips.cs) and
    /// mapped onto the record by <see cref="Of"/>.
    /// <para>Layout: <c>{bool definition tooltip, bool full, record}</c>; the record (FUN_142e78e10; offsets in the record):
    /// <c>{u32 name, u32 description, u32 image set, u32, u32 definition id, list&lt;u32&gt; categories (+0x180),
    /// list&lt;u32&gt; (+0x198), list&lt;u32&gt; display categories (+0x1b0), list&lt;u32&gt; keywords, u32 blob length,
    /// blob, u32, u32, u32, u64 guid (+0x100), u32 (+0x114), u32 (+0x118), list&lt;stat&gt; (+0xc0), u64 (+0x108), u32
    /// (+0x110), u64 FraudTimer (+0x120), u8 flags (+0x128), str (+0x130), u32, u32, u32, u8, bool optional block, str,
    /// str, u32, list related items, u32 tooltip flags (reply +0x1c8)}</c>. The fields the server always writes as 0 or
    /// empty are <c>UnknownNN</c> (OPEN-LEADS: the tooltip record's unnamed fields).</para>
    /// <para>Read is strict and decodes only what the server writes: an optional block (its flag set) or a related item
    /// throws (InvalidDataException), as their layouts are not traced yet.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ItemTooltipReply, Direction.ToClient)]
    public sealed class InventoryTooltipReply : ZoneMessage
    {
        /// <summary>A definition tooltip (keyed by definition id), else an instance tooltip (keyed by guid).</summary>
        public bool DefinitionTooltip { get; set; }
        /// <summary>The full tooltip (a definition tooltip, a mail attachment's) or the short one.</summary>
        public bool Full { get; set; }

        /// <summary>The item's name text id.</summary>
        public uint NameId { get; set; }
        /// <summary>The item's description text id.</summary>
        public uint DescriptionId { get; set; }
        /// <summary>The item's image set id.</summary>
        public uint ImageSetId { get; set; }
        /// <summary>The u32 after the image set (always 0 from the server).</summary>
        public uint Unknown0 { get; set; }
        /// <summary>The definition id the client keys definition tooltips by.</summary>
        public uint DefinitionId { get; set; }
        /// <summary>The definition's categories (tooltip +0x180).</summary>
        public List<uint> Categories { get; set; } = new();
        /// <summary>The second int list (tooltip +0x198; always empty from the server).</summary>
        public List<uint> Unknown1 { get; set; } = new();
        /// <summary>
        /// The third int list (tooltip +0x1b0): the categories the tooltip names on its "Categories" line and picks its
        /// display category from (FUN_1436a5ac0), which decides which stat lines show (FUN_1436a3a80). The server sends the
        /// definition's categories again.
        /// </summary>
        public List<uint> DisplayCategories { get; set; } = new();
        /// <summary>The fourth int list: the tooltip's keywords (KeywordDefinitions ids).</summary>
        public List<uint> Keywords { get; set; } = new();
        /// <summary>
        /// The blob after its u32 length: a "has definition" byte (1; FUN_143463610 skips it), then the compressed
        /// definition, exactly as in the item definitions packet.
        /// </summary>
        public byte[] Blob { get; set; } = Array.Empty<byte>();
        /// <summary>The three u32 after the blob (record +0xf4..+0xfc; always 0 from the server).</summary>
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        /// <summary>Record +0x100: the item instance guid instance tooltips are keyed by (0 for a definition tooltip).</summary>
        public ulong ItemGuid { get; set; }
        /// <summary>Record +0x114 and +0x118 (always 0 from the server).</summary>
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        /// <summary>The stat lines (record +0xc0, FUN_142e78ba0).</summary>
        public List<InventoryTooltipStat> Stats { get; set; } = new();
        /// <summary>
        /// Record +0x108 → ItemTooltipInfo +0x160 (the tooltip builder FUN_14376a020's "ExpirationTime" [I]); not sent yet
        /// (always 0).
        /// </summary>
        public ulong Unknown7 { get; set; }
        /// <summary>Record +0x110 → ItemTooltipInfo +0x158 (always 0 from the server).</summary>
        public uint Unknown8 { get; set; }
        /// <summary>
        /// Record +0x120 → ItemTooltipInfo +0x178 (filler FUN_143763a20) = "FraudTimer": the builders FUN_143768120 /
        /// FUN_14376a020 add the Lua field only when it differs from the zero global DAT_14548da10, and the item tooltip
        /// (TooltipItemDocumentClass.updateFraudTimerRemaining, also the 0.695 CraftingWidget upgrade panel) shows
        /// UI.TradableInWithTime 562375 "Tradable in %TIME" with os_difftime(FraudTimer, os_time()): Unix seconds of the
        /// moment the item becomes tradeable (<see cref="FraudTimerOf"/>; trace/0695/agent-leadsC.md L184). Not padding.
        /// </summary>
        public ulong FraudTimer { get; set; }
        /// <summary>Record +0x128 flags (0x80 = obsolete item; 0 from the server).</summary>
        public byte Flags { get; set; }
        /// <summary>Record +0x130 (always empty from the server).</summary>
        public string Unknown9 { get; set; } = "";
        /// <summary>The three u32 and the u8 after it (always 0 from the server).</summary>
        public uint Unknown10 { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public byte Unknown13 { get; set; }
        /// <summary>The two strings and the u32 after the optional block (always empty / 0 from the server).</summary>
        public string Unknown14 { get; set; } = "";
        public string Unknown15 { get; set; } = "";
        public uint Unknown16 { get; set; }
        /// <summary>
        /// Tooltip flags (reply +0x1c8, the last field; FUN_1436a9020 hands it to FUN_1434655a0, which writes one line per
        /// bit: 0x40 NoSale, 0x20 NoTrade, 0x10 RemovedOnUse, 8 NoDelete, 4 NoUpgrade, 2 UniqueEquip, 1 NoSalvage).
        /// </summary>
        public uint TooltipFlags { get; set; }

        /// <summary>The smallest stat line: five 4-byte fields.</summary>
        private const uint StatSize = 20;

        /// <summary>
        /// The reply for <paramref name="definition"/>: its display data, the categories (as the first and the third list),
        /// the keywords, the blob ("has definition" byte, then the definition), the stat lines (each value sent as value,
        /// value and base value), the fraud timer of an instance tooltip, and the tooltip flags the definition settles.
        /// </summary>
        /// <param name="fraudTimer">
        /// Unix seconds when the item becomes tradeable, 0 when it is (<see cref="FraudTimerOf"/>); always 0 for a
        /// definition tooltip, which has no instance.
        /// </param>
        public static InventoryTooltipReply Of(bool definitionTooltip, bool full, ItemTooltip definition, ulong itemGuid, ulong fraudTimer = 0)
        {
            var blob = new byte[definition.RawData.Length + 1];
            blob[0] = 1;
            definition.RawData.CopyTo(blob, 1);
            return new InventoryTooltipReply
            {
                DefinitionTooltip = definitionTooltip,
                Full = full,
                NameId = definition.NameId,
                DescriptionId = definition.DescriptionId,
                ImageSetId = definition.ImageSetId,
                DefinitionId = definition.Id,
                Categories = definition.Categories.ToList(),
                DisplayCategories = definition.Categories.ToList(),
                Keywords = definition.Keywords.ToList(),
                Blob = blob,
                ItemGuid = itemGuid,
                // Gathering tools show harvesting area, speed and damage; the stat line (FUN_143466d50) prints the name text
                // and the value (formatted by the stat's CalculatedStatDefinitions.txt row), in another colour when
                // value != base.
                Stats = definition.Stats.Select(s => new InventoryTooltipStat
                    { Id = s.Id, NameText = s.NameText, Value = s.Value, Unknown0 = s.Value, BaseValue = s.Value }).ToList(),
                FraudTimer = definitionTooltip ? 0ul : fraudTimer,
                // The live server filled the flags; the only one the definition settles for sure is NoTrade (first flag byte
                // bit 7, the same bit the client's Lua NoTrade reads). Other definition bits: byte 0 bit 3 on 2,180
                // stackable items, bit 6 on founder tools and trophies; byte 1 bit 1 on 97 gathering tools, bit 3 on Lumens
                // and builder's bags, bit 4 on 690 items the client doesn't warn about in overflow (FUN_142e83a30); byte 2
                // bit 7 on the 21 accessories = UniqueEquip (ItemDefinition.UniqueEquip, inferred from that exact split;
                // TASKS 6.54).
                TooltipFlags = (definition.NoTrade ? 0x20u : 0u) | (definition.UniqueEquip ? 0x02u : 0u),
            };
        }

        /// <summary>
        /// The tooltip's FraudTimer (record +0x120) for an item that may be traded only after
        /// <paramref name="tradeableAfter"/> (a store purchase's wait, ItemState.TradeableAfter / StoreTradeWaitHours): that
        /// moment as Unix seconds while it is still ahead, else 0 (no line). The client compares it with its own os.time().
        /// </summary>
        public static ulong FraudTimerOf(System.DateTime? tradeableAfter, System.DateTime utcNow)
            => tradeableAfter is System.DateTime t && t > utcNow
                ? (ulong)new System.DateTimeOffset(System.DateTime.SpecifyKind(t, System.DateTimeKind.Utc)).ToUnixTimeSeconds() : 0ul;

        public override void Read(GamePacketReader reader)
        {
            DefinitionTooltip = reader.ReadBool();
            Full = reader.ReadBool();
            NameId = reader.ReadU32();
            DescriptionId = reader.ReadU32();
            ImageSetId = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            DefinitionId = reader.ReadU32();
            Categories = reader.ReadList(r => r.ReadU32(), 4);
            Unknown1 = reader.ReadList(r => r.ReadU32(), 4);
            DisplayCategories = reader.ReadList(r => r.ReadU32(), 4);
            Keywords = reader.ReadList(r => r.ReadU32(), 4);
            uint blobLength = reader.ReadU32();
            if (blobLength > reader.BytesRemaining)
                throw new InvalidDataException($"a tooltip blob of {blobLength} bytes, {reader.BytesRemaining} bytes left");
            Blob = reader.ReadBytes(blobLength);
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            ItemGuid = reader.ReadU64();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
            Stats = reader.ReadRecords<InventoryTooltipStat>(StatSize);
            Unknown7 = reader.ReadU64();
            Unknown8 = reader.ReadU32();
            FraudTimer = reader.ReadU64();
            Flags = reader.ReadU8();
            Unknown9 = reader.ReadStr();
            Unknown10 = reader.ReadU32();
            Unknown11 = reader.ReadU32();
            Unknown12 = reader.ReadU32();
            Unknown13 = reader.ReadU8();
            if (reader.ReadBool())
                throw new InvalidDataException("a tooltip record with its optional block (not decoded yet)");
            Unknown14 = reader.ReadStr();
            Unknown15 = reader.ReadStr();
            Unknown16 = reader.ReadU32();
            uint related = reader.ReadU32();
            if (related != 0)
                throw new InvalidDataException($"a tooltip with {related} related items (not decoded yet)");
            TooltipFlags = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(DefinitionTooltip);
            writer.WriteBool(Full);
            writer.WriteU32(NameId);
            writer.WriteU32(DescriptionId);
            writer.WriteU32(ImageSetId);
            writer.WriteU32(Unknown0);
            writer.WriteU32(DefinitionId);
            writer.WriteList(Categories, (w, v) => w.WriteU32(v));
            writer.WriteList(Unknown1, (w, v) => w.WriteU32(v));
            writer.WriteList(DisplayCategories, (w, v) => w.WriteU32(v));
            writer.WriteList(Keywords, (w, v) => w.WriteU32(v));
            writer.WriteU32((uint)Blob.Length);
            writer.WriteBytes(Blob);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteU64(ItemGuid);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteRecords(Stats);
            writer.WriteU64(Unknown7);
            writer.WriteU32(Unknown8);
            writer.WriteU64(FraudTimer);
            writer.WriteU8(Flags);
            writer.WriteStr(Unknown9);
            writer.WriteU32(Unknown10);
            writer.WriteU32(Unknown11);
            writer.WriteU32(Unknown12);
            writer.WriteU8(Unknown13);
            writer.WriteBool(false);             // the optional block: absent
            writer.WriteStr(Unknown14);
            writer.WriteStr(Unknown15);
            writer.WriteU32(Unknown16);
            writer.WriteU32(0u);                 // related items: none
            writer.WriteU32(TooltipFlags);
        }
    }

    /// <summary>
    /// What an item tooltip shows (<see cref="InventoryTooltipReply.Of"/>): the item definition's display data and blob,
    /// the keywords and the stat lines. Plain data; Game/Inventory/ItemTooltips.cs fills it from the definition.
    /// </summary>
    public sealed class ItemTooltip
    {
        public uint Id { get; set; }
        public uint NameId { get; set; }
        public uint DescriptionId { get; set; }
        public uint ImageSetId { get; set; }
        /// <summary>The definition's categories (written twice: the first and the third int list).</summary>
        public List<uint> Categories { get; set; } = new();
        /// <summary>KeywordDefinitions ids (the fourth int list).</summary>
        public List<uint> Keywords { get; set; } = new();
        /// <summary>The definition exactly as in the item definitions packet.</summary>
        public byte[] RawData { get; set; }
        /// <summary>The stat lines (record +0xc0).</summary>
        public List<Stat> Stats { get; set; } = new();
        /// <summary>Tooltip flag 0x20 NoTrade.</summary>
        public bool NoTrade { get; set; }
        /// <summary>Tooltip flag 0x02 UniqueEquip.</summary>
        public bool UniqueEquip { get; set; }

        /// <summary>One stat line: the stat id, its name text and its value (sent as value, value and base value).</summary>
        public readonly record struct Stat(uint Id, uint NameText, float Value);
    }
}
