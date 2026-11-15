// The title record of the PlayerTitle packets (rewrite Phase 4 lane L4; the layout Game/Progression/Titles.cs wrote by
// hand): PlayerUpdate 0x1C PlayerTitle and PlayerTitleBase Add.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A player title {u32 id, u32 type, u32 name text} (0.695 reader FUN_142c25e20) [P]: type 1 = prefix
    /// ("PlayerTitleFormatPrefix", "Blockhead Name"), 2 = suffix ("Name the Dramatic"; the title text itself starts with
    /// a space or a comma). The client data has no title table: the id is that of the item that grants the title, the
    /// name text the one next to the item's name. All 0 = no title.
    /// </summary>
    public sealed class PlayerTitleEntry : IZoneRecord
    {
        /// <summary>Bytes on the wire.</summary>
        public const uint MinimumSize = 12;

        public uint Id { get; set; }
        public uint Type { get; set; }
        public uint NameId { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            Type = reader.ReadU32();
            NameId = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(Type);
            writer.WriteU32(NameId);
        }
    }
}
