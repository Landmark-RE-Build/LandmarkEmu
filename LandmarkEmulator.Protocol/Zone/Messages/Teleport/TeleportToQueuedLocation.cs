// TeleportBase 0xFC sub 6 (C->S): the travel queue's Accept (rewrite Phase 4 lane L11; read in Game/World/TravelQueue.cs by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TeleportToQueuedLocation, TeleportBase 0xFC sub 6, C→S, on the World channel: the travel queue's Accept: the Game Action Queue item GaqItemTeleportToZoneRequest's Accept (slot 4,
    /// FUN_1433da3b0 → FUN_1433fcec0(1); Lua Teleport.TeleportToQueuedLocation FUN_143173a90), which also closes the queue
    /// dialog (FUN_14368acd0, OnQueueShow(0)). Layout: <c>{u32 world, u32 zone}</c>,
    /// the client's teleport manager +0x30 / +0x34 (its last <see cref="TeleportRequest"/>). The world-channel back end's
    /// (trace/architecture/world-channel-service.md §3.6): the handler hands this model to the world channel seam, whose
    /// local back end, Game/World/TravelQueue (OPEN-LEADS L60), takes the model's world and zone (since wave D).
    /// <para>Lenient, as the server always read it: the world is read when 4 bytes are there and the zone when 8 are (0
    /// otherwise, with <see cref="ZoneMessage.Truncated"/> set); bytes after them are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.ToQueuedLocation, Direction.ToServer)]
    public sealed class TeleportToQueuedLocation : ZoneMessage
    {
        public uint World { get; set; }
        public uint Zone { get; set; }
        /// <summary>Bytes after the zone, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the two fields Read found, for Write's mirror (both for a model built in code).</summary>
        private int fields = 2;

        public override void Read(GamePacketReader reader)
        {
            fields = 0;
            if (reader.TryReadU32(out uint world))
            {
                fields = 1;
                if (reader.TryReadU32(out uint zone))
                {
                    fields = 2;
                    Zone = zone;
                }
            }
            World = world;
            Truncated = fields < 2;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: only the fields Read found, then the Tail (docs/packets/recipe.md "Strict or lenient").
            int written = Truncated ? fields : 2;
            if (written >= 1)
                writer.WriteU32(World);
            if (written >= 2)
                writer.WriteU32(Zone);
            writer.WriteBytes(Tail);
        }
    }
}
