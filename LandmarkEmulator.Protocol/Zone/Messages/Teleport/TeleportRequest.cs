// TeleportBase 0xFC sub 4 (C->S): travel to a landscape (rewrite Phase 4 lane L11; a legacy request model of the whole family, its sub and raw body, before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TeleportRequest, TeleportBase 0xFC sub 4, C→S: the Landscapes window (Lua Teleport.TeleportToLocation, FUN_1435e7ff0 → FUN_143173750),
    /// which first stores world and zone in the client's teleport manager (DAT_145431448 +0x30 / +0x34; nothing else
    /// writes them, and the travel queue's Accept and Cancel send them back). Another world's landscape hands the player
    /// over to that world (B.10); this world's may make the player wait in the travel queue (Game/World/Travel.Request,
    /// TravelQueue, OPEN-LEADS L60). Layout: <c>{u32 world, u32 zone}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than 8 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server ignores it); bytes after the zone are <see cref="Tail"/>, which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.Request, Direction.ToServer)]
    public sealed class TeleportRequest : ZoneMessage
    {
        /// <summary>The fields' size: the server read them only when the body had all of them.</summary>
        private const uint Size = 8;

        /// <summary>The world the client lists the landscape under (its id; the client's own is game +0x378cc).</summary>
        public uint World { get; set; }
        /// <summary>The landscape (zone id).</summary>
        public uint Zone { get; set; }
        /// <summary>Bytes after the zone, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                World = reader.ReadU32();
                Zone = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(World);
                writer.WriteU32(Zone);
            }
            writer.WriteBytes(Tail);
        }
    }
}
