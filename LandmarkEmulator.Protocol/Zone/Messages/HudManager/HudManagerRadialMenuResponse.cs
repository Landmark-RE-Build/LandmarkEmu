// HudManager 0xDC sub 2 (S→C): the right-click menu's buttons (rewrite Phase 4 lane L12; written by hand in
// Game/ClientUi/RightClickMenus before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// HudPackets::PacketRadialMenuResponse, family 0xDC sub 2 (u8), S→C (0.589 FUN_143670ee0, and the 0.695 client's function) [P
    /// class]. Layout <c>{u64 target, u32 menu, u32 n × {u32 order, u32 button id, bool}, u32 request type}</c>: the
    /// answer to a RadialMenuRequest (sub 1) for that target, the menu kind, its buttons and the request type echoed. An
    /// empty list shows nothing. Sent by Game/ClientUi/RightClickMenus.
    /// </summary>
    [ZoneMessage(ZoneBase.HudManager, HudManagerSub.RadialMenuResponse, Direction.ToClient)]
    public sealed class HudManagerRadialMenuResponse : ZoneMessage
    {
        public ulong Target { get; set; }
        public uint Menu { get; set; }
        public List<HudManagerRadialMenuButton> Buttons { get; set; } = new();
        public uint RequestType { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Target = reader.ReadU64();
            Menu = reader.ReadU32();
            Buttons = reader.ReadRecords<HudManagerRadialMenuButton>(HudManagerRadialMenuButton.MinimumSize);
            RequestType = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Target);
            writer.WriteU32(Menu);
            writer.WriteRecords(Buttons);
            writer.WriteU32(RequestType);
        }
    }

    /// <summary>One button of a <see cref="HudManagerRadialMenuResponse"/>: <c>{u32 order, u32 button id, bool}</c>.</summary>
    public sealed class HudManagerRadialMenuButton : IZoneRecord
    {
        public const uint MinimumSize = 9;

        public uint Order { get; set; }
        public uint Id { get; set; }

        /// <summary>[?] true from the server (OPEN-LEADS).</summary>
        public bool Unknown0 { get; set; } = true;

        public void Read(GamePacketReader reader)
        {
            Order = reader.ReadU32();
            Id = reader.ReadU32();
            Unknown0 = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Order);
            writer.WriteU32(Id);
            writer.WriteBool(Unknown0);
        }
    }
}
