// ClientUpdate 0x29 sub 0x20 (S→C): the respawn points the death window offers (rewrite Phase 4 lane L9: new form with
// a Read; a legacy-form, write-only model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientUpdate 0x20 RespawnLocations (S→C, client reader FUN_142b83ae0): the respawn points the death window offers.
    /// The client keeps the list; its "graveyard" button (Lua ShowGraveyardRespawn, FUN_1433878f0) shows when an entry
    /// has type 11, and ReviveAtGraveyard sends PlayerUpdate 0x3B Respawn with type 11.
    /// Record (FUN_142b95320): u64 guid, u8 type, vec4 position, 4 × u32, string name, u32, bool, u32, bool,
    /// u32 n × {u32, u32}. Only the guid, type, position and name are decoded; the server sends zeros for the rest.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.RespawnLocations, Direction.ToClient)]
    public sealed class ClientUpdateRespawnLocations : ZoneMessage
    {
        public class RespawnLocation : IZoneRecord
        {
            public ulong Guid { get; set; }
            /// <summary>Respawn type: 11 graveyard / safe point, 12 hub.</summary>
            public byte Type { get; set; } = 11;
            public Vector4 Position { get; set; }

            /// <summary>The four u32 after the position (not decoded; the server sends zeros).</summary>
            public uint[] Unknown1 { get; set; } = new uint[4];

            public string Name { get; set; } = "";

            /// <summary>Not decoded; the server sends 0, false, 0, false.</summary>
            public uint Unknown2 { get; set; }
            public bool Unknown3 { get; set; }
            public uint Unknown4 { get; set; }
            public bool Unknown5 { get; set; }

            /// <summary>The closing list of u32 pairs (not decoded; the server sends none).</summary>
            public List<(uint, uint)> Pairs { get; set; } = new();

            public void Read(GamePacketReader reader)
            {
                Guid = reader.ReadU64();
                Type = reader.ReadU8();
                Position = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
                Unknown1 = new uint[4];
                for (int i = 0; i < 4; i++)
                    Unknown1[i] = reader.ReadU32();
                Name = reader.ReadStr();
                Unknown2 = reader.ReadU32();
                Unknown3 = reader.ReadBool();
                Unknown4 = reader.ReadU32();
                Unknown5 = reader.ReadBool();
                Pairs = reader.ReadList(r => (r.ReadU32(), r.ReadU32()), 8);
            }

            public void Write(GamePacketWriter writer)
            {
                writer.Write(Guid);
                writer.Write(Type);
                writer.Write(Position);
                for (int i = 0; i < 4; i++)
                    writer.Write(Unknown1 != null && i < Unknown1.Length ? Unknown1[i] : 0u);
                writer.Write(Name ?? "");
                writer.Write(Unknown2);
                writer.Write(Unknown3);
                writer.Write(Unknown4);
                writer.Write(Unknown5);
                writer.Write((uint)(Pairs?.Count ?? 0));
                foreach ((uint a, uint b) in Pairs ?? new List<(uint, uint)>())
                {
                    writer.Write(a);
                    writer.Write(b);
                }
            }
        }

        public List<RespawnLocation> RespawnLocations { get; set; } = new();

        public override void Read(GamePacketReader reader) => RespawnLocations = reader.ReadRecords<RespawnLocation>(48);

        public override void Write(GamePacketWriter writer)
        {
            writer.Write((uint)RespawnLocations.Count);
            foreach (RespawnLocation location in RespawnLocations)
                location.Write(writer);
        }
    }
}
