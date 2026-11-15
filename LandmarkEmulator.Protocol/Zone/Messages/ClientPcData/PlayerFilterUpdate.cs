// ClientPcData 0xDD sub 4 (C→S): one change to the player's bag filters (rewrite Phase 5 wave D2, lane L12: a new-form
// model; before, a body class the legacy ClientPcDataRequest's handler parsed with TryParse).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerFilterUpdatePacket, ClientPcData 0xDD sub 4 (u8), client → server, Zone channel 0 [P]: the client reports one
    /// change to its bag filters (InventoryFilters::ClientInventoryFilterManager, player +0x7ae60). Body after the u8 sub,
    /// as the writer FUN_142fc3d20 writes it: u32 FilterId (+0x18), string FilterName (+0x20), string FilterString
    /// (+0x38), u32 Op (+0x50); strings are u32 length + characters, no terminator (FUN_142d4b510). Layout:
    /// <c>{u32 filter id, str name, str filter, u32 op}</c>. Constructor FUN_142fc8110 (base 0xDD, sub 4), sender
    /// FUN_142fd2d40 (zone send helper FUN_142fc5850, channel 0), called by the manager's
    /// <list type="bullet">
    /// <item>AddFilter FUN_142efd5e0 (vtable slot 1; Lua ClientInventory.AddFilter(id, name, filterString), native
    /// FUN_1435df160): Op 0 with the filter's id (id 0 from Lua means "new": it gets the manager's NextFilterId, which is
    /// then counted up; an id at or above NextFilterId moves NextFilterId past it), the name and the filter string. Sent
    /// only when both strings are non-empty; an existing id is updated in place. With an empty string and an existing id
    /// the filter is removed instead (Op 1); otherwise nothing is sent.</item>
    /// <item>RemoveFilter FUN_142efd330 (slot 2; Lua ClientInventory.RemoveFilter(id), FUN_1435df100): Op 1 with the id and
    /// the removed filter's name and string; only for an id it has (id 0 never).</item>
    /// <item>ResetFilters FUN_142efd4f0 (slot 3; Lua ClientInventory.ResetFilters(), FUN_1435df270): every filter removed,
    /// Op 2 with id 0 and two copies of the same constant string (DAT_144c40a60; [I] the empty string — the server
    /// ignores both). NextFilterId is not reset.</item>
    /// </list>
    /// Every sender checks that the player exists (DAT_145431a20 != 0). The server applies it in Game.Items.InventoryFilters
    /// and sends no reply (the client's 0xDD reader has no sub 4).
    /// <para>Lenient, and never throws (the lengths come from the client), as the server always read it: a body that is
    /// short, has a length running past its end, or has bytes left over (the client writes exactly these four fields) does
    /// not read; it is kept whole as <see cref="Tail"/> with <see cref="ZoneMessage.Truncated"/> set, and the fields keep
    /// their defaults (the server logs it and changes nothing).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientPcData, ClientPcDataSub.PlayerFilterUpdate, Direction.ToServer)]
    public sealed class PlayerFilterUpdate : ZoneMessage
    {
        /// <summary>The Op values (FUN_142fd2d40's second argument at its three callers) [P].</summary>
        public const uint AddOrUpdate = 0, Remove = 1, Reset = 2;

        public uint FilterId { get; set; }
        public string FilterName { get; set; } = "";
        public string FilterString { get; set; } = "";
        public uint Op { get; set; }
        /// <summary>The byte lengths of the two strings as sent (UTF-8 here; checked against the server's caps).</summary>
        public int FilterNameBytes { get; private set; }
        public int FilterStringBytes { get; private set; }

        /// <summary>The whole body when it did not read (<see cref="ZoneMessage.Truncated"/>); empty otherwise.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            byte[] body = reader.ReadToEnd();
            if (TryParse(body, out PlayerFilterUpdate update))
            {
                FilterId = update.FilterId;
                FilterName = update.FilterName;
                FilterString = update.FilterString;
                Op = update.Op;
                FilterNameBytes = update.FilterNameBytes;
                FilterStringBytes = update.FilterStringBytes;
                Tail = Array.Empty<byte>();
            }
            else
            {
                Truncated = true;
                Tail = body;
            }
        }

        /// <summary>
        /// Reads the body (after the sub byte). False when it is short, a length runs past the end, or bytes are left over
        /// (the client writes exactly these four fields). Never throws: the lengths come from the client.
        /// </summary>
        public static bool TryParse(byte[] body, out PlayerFilterUpdate update)
        {
            update = null;
            if (body == null)
                return false;
            int at = 0;
            if (!TryU32(body, ref at, out uint id) || !TryString(body, ref at, out string name, out int nameBytes)
                || !TryString(body, ref at, out string filter, out int filterBytes) || !TryU32(body, ref at, out uint op)
                || at != body.Length)
                return false;
            update = new PlayerFilterUpdate
            {
                FilterId = id, FilterName = name, FilterString = filter, Op = op,
                FilterNameBytes = nameBytes, FilterStringBytes = filterBytes
            };
            return true;
        }

        private static bool TryU32(byte[] body, ref int at, out uint value)
        {
            value = 0;
            if (body.Length - at < 4)
                return false;
            value = BitConverter.ToUInt32(body, at);
            at += 4;
            return true;
        }

        private static bool TryString(byte[] body, ref int at, out string value, out int length)
        {
            value = "";
            length = 0;
            if (!TryU32(body, ref at, out uint size) || size > (uint)(body.Length - at))
                return false;
            length = (int)size;
            value = length == 0 ? "" : Encoding.UTF8.GetString(body, at, length);
            at += length;
            return true;
        }

        /// <summary>
        /// The body as the client writes it (for tests and tools; the server never sends this packet). A body that did not
        /// read writes back exactly what Read consumed, its <see cref="Tail"/> (docs/packets/recipe.md "Write mirrors Read").
        /// </summary>
        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(FilterId);
                writer.WriteStr(FilterName);
                writer.WriteStr(FilterString);
                writer.WriteU32(Op);
            }
            writer.WriteBytes(Tail);
        }
    }
}
