// ClientUpdate 0x29 sub 2 (S→C): an item added to the player's inventory (rewrite Phase 4 lane L9: new form with a
// Read; a legacy-form, write-only model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Adds an item to the player's inventory. The body is a length-prefixed blob: a "has item" byte, then the same
    /// item record SendSelfToClient uses (0.589 client). Layout: <c>{u32 blob length, blob {bool definition follows,
    /// [definition], item}}</c>. The server never sends the definition (the client has every one from login); a blob that
    /// carries one is not decoded and is kept whole in <see cref="Blob"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.ItemAdd, Direction.ToClient)]
    public sealed class ClientUpdateItemAdd : ZoneMessage
    {
        public InventoryItem Item { get; set; }

        /// <summary>A read blob whose leading bool says a definition follows (not decoded): written back as it was.</summary>
        public byte[] Blob { get; set; }

        public override void Read(GamePacketReader reader)
        {
            byte[] blob = reader.ReadBytes(reader.ReadU32());
            var inner = new GamePacketReader(blob);
            if (inner.ReadBool())
            {
                Blob = blob;
                Item = null;
                return;
            }
            Blob = null;
            if (inner.BytesRemaining == 0)
            {
                Item = null;   // as the server writes a message without an item
                return;
            }
            Item = new InventoryItem();
            Item.Read(inner);
        }

        public override void Write(GamePacketWriter writer)
        {
            if (Blob != null)
            {
                writer.Write((uint)Blob.Length);
                writer.WriteBytes(Blob);
                return;
            }
            var blobWriter = new GamePacketWriter();
            // Leading bool: an item definition follows (LZ4 chunk, client FUN_142b800a0) before the item. The client
            // already has every definition from login, so only the item is sent.
            blobWriter.Write(false);
            Item?.Write(blobWriter);
            writer.Write((uint)blobWriter.Count);
            writer.WriteBytes(blobWriter.ToArray());
        }
    }
}
