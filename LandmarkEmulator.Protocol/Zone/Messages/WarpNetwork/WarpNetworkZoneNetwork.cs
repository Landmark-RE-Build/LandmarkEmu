// WarpNetwork 0x113 sub 2 (S->C): a landscape's Local Travel network (rewrite Phase 4 lane L11; written by hand in
// Game/World/WarpNetwork.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WarpNetworkZoneNetwork, WarpNetwork 0x113 sub 2, S→C (0.695 reader FUN_1434504c0, handler FUN_1434530c0). Layout:
    /// <c>{u32 world, u32 zone, u32 n × layer, u32}</c>. The client files it by (world, zone) and looks it up by its own game
    /// +0x378cc / +0x378d0 (FUN_143454ec0). The Local Travel camera shows one layer: the tier of the cave tile the player
    /// stands in (FUN_142e03940 → FUN_143f34cb0; 0 on the surface), switched with Lua Teleport.SetCurrentLayer; while it is
    /// open the warp manager gives every node of that layer a HUD marker (FUN_1433905f0, indicator category 0x13). Sent
    /// for the player's landscape (Game/World/WarpNetwork.SendNetwork).
    /// </summary>
    [ZoneMessage(ZoneBase.WarpNetwork, WarpNetworkSub.ZoneNetwork, Direction.ToClient)]
    public sealed class WarpNetworkZoneNetwork : ZoneMessage
    {
        /// <summary>The world id the client asked with.</summary>
        public uint World { get; set; }
        /// <summary>The landscape.</summary>
        public uint Zone { get; set; }
        public List<WarpNetworkLayer> Layers { get; set; } = new();
        /// <summary>The u32 after the layers [?]; sent 0.</summary>
        public uint Unknown { get; set; }

        public override void Read(GamePacketReader reader)
        {
            World = reader.ReadU32();
            Zone = reader.ReadU32();
            Layers = reader.ReadRecords<WarpNetworkLayer>(WarpNetworkLayer.MinimumSize);
            Unknown = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(World);
            writer.WriteU32(Zone);
            writer.WriteRecords(Layers);
            writer.WriteU32(Unknown);
        }
    }

    /// <summary>One layer of a <see cref="WarpNetworkZoneNetwork"/>. Layout: <c>{i32 layer, u32 n × node, i32 layer}</c>.</summary>
    public sealed class WarpNetworkLayer : IZoneRecord
    {
        /// <summary>The layer, the node count and the layer again.</summary>
        public const uint MinimumSize = 12;

        /// <summary>The layer id: 0 the surface (the Spire's hub), else the cave tier.</summary>
        public int Layer { get; set; }
        public List<WarpNetworkNode> Nodes { get; set; } = new();
        /// <summary>The layer id once more after the nodes (the server sends the same value).</summary>
        public int LayerAgain { get; set; }

        public void Read(GamePacketReader reader)
        {
            Layer = reader.ReadI32();
            Nodes = reader.ReadRecords<WarpNetworkNode>(WarpNetworkNode.MinimumSize);
            LayerAgain = reader.ReadI32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteI32(Layer);
            writer.WriteRecords(Nodes);
            writer.WriteI32(LayerAgain);
        }
    }

    /// <summary>
    /// One node of a <see cref="WarpNetworkLayer"/>. Layout: <c>{u64 key, u64 node id, u32 type (1 = hub), u32 biome, u64
    /// cell, f32 x, y, z (local metres), i32 location key}</c>. Node ids are entity guids: a click picks the entity under
    /// the cursor (FUN_142fb55e0).
    /// </summary>
    public sealed class WarpNetworkNode : IZoneRecord
    {
        /// <summary>Two u64, two u32, a u64, three f32 and an i32.</summary>
        public const uint MinimumSize = 48;

        /// <summary>The node's key (the server sends the node id).</summary>
        public ulong Key { get; set; }
        /// <summary>The node id (its entity guid).</summary>
        public ulong Node { get; set; }
        /// <summary>1 = hub (the Spire), 2 = portal crystal.</summary>
        public uint Type { get; set; }
        public uint Biome { get; set; }
        /// <summary>The terrain cell it stands in.</summary>
        public ulong Cell { get; set; }
        /// <summary>Where it stands (local metres).</summary>
        public Vector3 Position { get; set; }
        /// <summary>
        /// Node +0x24 [P field, I value]: the node's location key (reader FUN_143502390; default -2, DAT_145262608). Its only
        /// reader is FUN_143505c90 (lookup by guid), whose callers in ControllerLocalTravel feed it into the confirm cost
        /// FUN_143504a80, which adds HubCost when the from and to keys differ. It is not a "discovered" flag (the client
        /// keeps no discovery state). The server's key is the node's layer (0 = the Spire hub on the surface, cave tier for
        /// a crystal), the same key its cost compares; HubCost is 0 in the shipped data, so the window shows no change.
        /// Source: trace/0695/agent-leads3-c.md L130.
        /// </summary>
        public int LocationKey { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadU64();
            Node = reader.ReadU64();
            Type = reader.ReadU32();
            Biome = reader.ReadU32();
            Cell = reader.ReadU64();
            Position = new Vector3(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            LocationKey = reader.ReadI32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Key);
            writer.WriteU64(Node);
            writer.WriteU32(Type);
            writer.WriteU32(Biome);
            writer.WriteU64(Cell);
            writer.WriteF32(Position.X);
            writer.WriteF32(Position.Y);
            writer.WriteF32(Position.Z);
            writer.WriteI32(LocationKey);
        }
    }
}
