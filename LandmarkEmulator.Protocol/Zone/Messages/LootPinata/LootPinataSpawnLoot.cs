// LootPinataBase 0xFB sub 1 (S→C): a loot pinata drops into the world (Phase 4 lane L3; written by hand in
// Game/Npc/LootPinatas.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SpawnLoot, LootPinataBase 0xFB sub 1 (u8), S→C (reader FUN_1430775a0, handler FUN_14307a310; pinata constructor
    /// FUN_143078130) [P]. Layout: <c>{u32 loot id, u32 pinata, f32 x, f32 y, f32 z, u32 item, u32 unknown, u32 count,
    /// f32 unknown, u64 owner, str unknown, u32 kind, u32 a, u32 b, u32 c}</c>.
    /// <list type="bullet">
    ///   <item><see cref="Pinata"/>: the LootPinata.txt model (5 loot bag, 21 stone, 79 plain wood, 85 cotton ...).</item>
    ///   <item><see cref="Item"/> / <see cref="Unknown0"/> / <see cref="Count"/> / <see cref="Unknown1"/>: the pickup's
    ///     item definition (+0x1c4, looked up in the item definitions), a looked-up id (+0x1c8; the server sends 0 =
    ///     default), the count (+0x1cc) and a float (+0x1d0; the server sends 1). The client checks the item and count
    ///     before scooping it up (FUN_143079860: can the bag or the resource / Collections container take them?).</item>
    ///   <item><see cref="Owner"/>: who it flies to; 0 = ownerless (claimed with RequestClaimOwnerlessLoot).</item>
    ///   <item><see cref="Unknown2"/>: a string the server sends empty [?].</item>
    ///   <item><see cref="Kind"/>: 0 keeps the position; 3 = harvest (tells the action manager).</item>
    ///   <item><see cref="A"/>, <see cref="B"/>, <see cref="C"/>: the pinata's +0x64 / +0x68 / +0x6C; for an ownerless
    ///     pinata the client reads them as floats (throw angle, heading and speed, so every viewer sees the same bag land
    ///     in the same place; 0x143123311-0x14312341a); kind-specific numbers otherwise.</item>
    /// </list>
    /// </summary>
    [ZoneMessage(ZoneBase.LootPinata, LootPinataSub.SpawnLoot, Direction.ToClient)]
    public sealed class LootPinataSpawnLoot : ZoneMessage
    {
        public uint LootId { get; set; }
        public uint Pinata { get; set; }
        public Vector3 Position { get; set; }
        public uint Item { get; set; }
        public uint Unknown0 { get; set; }
        public uint Count { get; set; }
        public float Unknown1 { get; set; } = 1f;
        public ulong Owner { get; set; }
        public string Unknown2 { get; set; } = "";
        public uint Kind { get; set; }
        public uint A { get; set; }
        public uint B { get; set; }
        public uint C { get; set; }

        public override void Read(GamePacketReader reader)
        {
            LootId = reader.ReadU32();
            Pinata = reader.ReadU32();
            Position = new Vector3(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Item = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Count = reader.ReadU32();
            Unknown1 = reader.ReadF32();
            Owner = reader.ReadU64();
            Unknown2 = reader.ReadStr();
            Kind = reader.ReadU32();
            A = reader.ReadU32();
            B = reader.ReadU32();
            C = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(LootId);
            writer.WriteU32(Pinata);
            writer.WriteF32(Position.X);
            writer.WriteF32(Position.Y);
            writer.WriteF32(Position.Z);
            writer.WriteU32(Item);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Count);
            writer.WriteF32(Unknown1);
            writer.WriteU64(Owner);
            writer.WriteStr(Unknown2);
            writer.WriteU32(Kind);
            writer.WriteU32(A);
            writer.WriteU32(B);
            writer.WriteU32(C);
        }
    }
}
