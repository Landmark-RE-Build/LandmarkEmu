// WarpNetwork 0x113 sub 4 (C->S): the Local Travel network asked for, or a warp (rewrite Phase 4 lane L11; a legacy
// request model of the whole family, its sub and raw body, and a hand reader in Game/World/WarpNetwork.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WarpNetworkClientRequest, WarpNetwork 0x113 sub 4, C→S (0.695 FUN_1434545a0 / FUN_143454620). Layout: <c>{u32
    /// type, u32 zone (the landscape, client game +0x378d0), u32 world (the server, +0x378cc), u64 from node, u64 to
    /// node}</c> (seen: 1, 416, 2 at login on landscape 416 of world 2). Type 1 at ClientFinishedLoading (and Lua
    /// UpdateZoneNetwork): send the network (<see cref="WarpNetworkZoneNetwork"/>); type 2 from Teleport.TravelConfirmation
    /// / Lua WarpToNode: warp from → to (Game/World/WarpNetwork.Request).
    /// <para>Lenient, as the server always read it: a body shorter than 12 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server ignores it); the from and to nodes are read only
    /// when all 8 bytes of each are there (0 otherwise); bytes after them are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.WarpNetwork, WarpNetworkSub.ClientRequest, Direction.ToServer)]
    public sealed class WarpNetworkClientRequest : ZoneMessage
    {
        /// <summary>Type, zone and world: the server read the request only when the body had them.</summary>
        private const uint Size = 12;

        /// <summary>1 = send the network, 2 = warp.</summary>
        public uint Type { get; set; }
        /// <summary>The landscape the client files the network under.</summary>
        public uint Zone { get; set; }
        /// <summary>The world id the client uses.</summary>
        public uint World { get; set; }
        /// <summary>The node the player warps from (0 when the body ends before it).</summary>
        public ulong From { get; set; }
        /// <summary>The node the player warps to (0 when the body ends before it).</summary>
        public ulong To { get; set; }
        /// <summary>Bytes after the last node read, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the two nodes Read found, for Write's mirror (both for a model built in code).</summary>
        private int nodes = 2;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Type = reader.ReadU32();
                Zone = reader.ReadU32();
                World = reader.ReadU32();
                nodes = 0;
                if (reader.TryReadU64(out ulong from))
                {
                    From = from;
                    nodes = 1;
                    if (reader.TryReadU64(out ulong to))
                    {
                        To = to;
                        nodes = 2;
                    }
                }
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail; a body without its nodes: only the nodes Read found
            // (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(Type);
                writer.WriteU32(Zone);
                writer.WriteU32(World);
                if (nodes >= 1)
                    writer.WriteU64(From);
                if (nodes >= 2)
                    writer.WriteU64(To);
            }
            writer.WriteBytes(Tail);
        }
    }
}
