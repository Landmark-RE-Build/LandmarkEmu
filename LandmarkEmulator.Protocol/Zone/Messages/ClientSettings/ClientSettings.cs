// ClientSettings 0xE9 (S→C, no sub): the help and shop addresses (rewrite Phase 4 lane L12; written field by field in
// Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientSettings, family 0xE9 without a sub, S→C (0.695 reader FUN_142bb06d0) [P]. Layout <c>{str help url,
    /// str shop url, str shop url, u32, bool}</c>: the help address (+0x10, Lua Ui.OpenSupportUrl) and two shop addresses
    /// (+0x28, +0x40). The capture this replaced still pointed at PlanetSide 2's site; the server sends its own pages
    /// (Game/Sessions/ZoneIn, from the commerce showcase address), then 1 and false. docs/unknowns.md: no reachable
    /// binding reads the addresses (help uses local HelpPages, the store ClientConfig MarketplaceUrl).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientSettings, Direction.ToClient)]
    public sealed class ClientSettings : ZoneMessage
    {
        public string HelpUrl { get; set; } = "";
        public string ShopUrl { get; set; } = "";
        public string ShopUrl2 { get; set; } = "";

        /// <summary>[?] u32 after the addresses; 1 from the server (OPEN-LEADS).</summary>
        public uint Unknown0 { get; set; } = 1;

        /// <summary>[?] the closing bool; false from the server (OPEN-LEADS).</summary>
        public bool Unknown1 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            HelpUrl = reader.ReadStr();
            ShopUrl = reader.ReadStr();
            ShopUrl2 = reader.ReadStr();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(HelpUrl);
            writer.WriteStr(ShopUrl);
            writer.WriteStr(ShopUrl2);
            writer.WriteU32(Unknown0);
            writer.WriteBool(Unknown1);
        }
    }
}
