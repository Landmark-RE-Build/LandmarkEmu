// TeleportBase 0xFC sub 5 (S->C): the travel queue's turn (rewrite Phase 4 lane L11; written by hand in
// Game/World/TravelQueue.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PostQueueNotify (PacketTeleportPostQueueNotify), TeleportBase 0xFC sub 5, S→C (0.695 reader FUN_14316daa0; the
    /// handler FUN_1431726c0 takes <see cref="Text2"/> when it is not 0, else <see cref="Text"/>). Layout: <c>{u32, u32
    /// text, u32, u32 text2}</c>. With no Lua answer to GameEvents:OnPlayerTeleportPostQueueNotify (none in the shipped UI
    /// or ScriptsBase.bin) the client looks the text up and adds a Game Action Queue item GaqItemTeleportToZoneRequest
    /// ("GAQTeleportToZone", FUN_1433db960 → FUN_1433db970 → ctor FUN_1433d8c20; vtable 144767230), shown as "Teleport to
    /// &lt;text&gt;?"; its Accept sends <see cref="TeleportToQueuedLocation"/> (Game/World/TravelQueue, OPEN-LEADS L60).
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.PostQueueNotify, Direction.ToClient)]
    public sealed class TeleportPostQueueNotify : ZoneMessage
    {
        /// <summary>The first u32 [?: the client's handler does not read it]; sent 0.</summary>
        public uint Unknown0 { get; set; }
        /// <summary>The item's text (a text id).</summary>
        public uint Text { get; set; }
        /// <summary>The third u32 [?: the client's handler does not read it]; sent 0.</summary>
        public uint Unknown8 { get; set; }
        /// <summary>A second text, taken instead of <see cref="Text"/> when it is not 0; sent 0.</summary>
        public uint Text2 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Text = reader.ReadU32();
            Unknown8 = reader.ReadU32();
            Text2 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Text);
            writer.WriteU32(Unknown8);
            writer.WriteU32(Text2);
        }
    }
}
