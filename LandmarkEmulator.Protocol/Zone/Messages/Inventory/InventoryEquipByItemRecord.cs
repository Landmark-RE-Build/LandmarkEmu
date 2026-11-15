// Inventory 0x2D sub 0x8 (C→S): equip a list of item records (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketEquipByItemRecord, Inventory 0x2D sub 8, C→S (0.695 FUN_142fcbbb0) [P]. Layout: <c>{List&lt;ItemRecord&gt;}</c>,
    /// kept whole in <see cref="Tail"/>: sent by the store screen's EquipStoreBundle (FUN_1435e8d40 → FUN_14324b820, a bundle of
    /// the Daybreak-served store pages) and the requisition reply handler FUN_1431d3260; no shipped UI calls it. Logged until
    /// decisions 6.59 / 6.60 settle the store (open lead L137).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.EquipByItemRecord, Direction.ToServer)]
    public sealed class InventoryEquipByItemRecord : ZoneMessage
    {
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
