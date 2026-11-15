// PropBase 0xED sub 3 (C→S): the owner confirmed where a prop goes (Phase 4 lane L3; read by hand in
// Game/Fixtures/Props.Placement.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Save, PropBase 0xED sub 3 (u8), C→S (writer FUN_142f08c10) [P]. Layout: <c>{u32, u8, u64 prop, u32, six vec4,
    /// u8, u64, u8}</c>, the vectors at +0x30 +0x40 +0x50 +0x70 +0x80 +0x90: seen as the position, the rotation
    /// quaternion and the scale, then the transform before the move. The client repeats it while the placement gizmo
    /// is open; answered with <see cref="PropSaveReply"/>.
    /// <para>Read from the end, so the header length does not matter: the bytes before the last
    /// <see cref="BodyLength"/> are <see cref="Lead"/> (none from the 0.695 client). A body shorter than
    /// <see cref="BodyLength"/> reads as <see cref="ZoneMessage.Truncated"/> (every byte in <see cref="Tail"/>); the server
    /// logs it as a short save, as the old reader did.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.Save, Direction.ToServer)]
    public sealed class PropSave : ZoneMessage
    {
        /// <summary>The size of the body after any leading bytes: u32, u8, u64, u32, six vec4, u8, u64, u8.</summary>
        public const int BodyLength = 4 + 1 + 8 + 4 + 6 * 16 + 1 + 8 + 1;

        /// <summary>Bytes before the last <see cref="BodyLength"/> (never read).</summary>
        public byte[] Lead { get; set; } = Array.Empty<byte>();
        /// <summary>A u32 the server only logs [?].</summary>
        public uint Unknown0 { get; set; }
        /// <summary>A u8 the server only logs [?] (1 in the dev command's saves).</summary>
        public byte Unknown4 { get; set; }
        public ulong Prop { get; set; }
        /// <summary>A u32 the server only logs [?].</summary>
        public uint UnknownD { get; set; }
        public Vector4 Position { get; set; }
        public Vector4 Rotation { get; set; }
        public Vector4 Scale { get; set; }
        public Vector4 PreviousPosition { get; set; }
        public Vector4 PreviousRotation { get; set; }
        public Vector4 PreviousScale { get; set; }
        /// <summary>The u8, u64 and u8 at the end (never read) [?].</summary>
        public byte Unknown71 { get; set; }
        public ulong Unknown72 { get; set; }
        public byte Unknown7A { get; set; }
        /// <summary>A body shorter than <see cref="BodyLength"/>, whole (<see cref="ZoneMessage.Truncated"/>).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The six vectors in wire order.</summary>
        public Vector4[] Vectors => new[] { Position, Rotation, Scale, PreviousPosition, PreviousRotation, PreviousScale };

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < BodyLength)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Lead = reader.ReadBytes(reader.BytesRemaining - BodyLength);
            Unknown0 = reader.ReadU32();
            Unknown4 = reader.ReadU8();
            Prop = reader.ReadU64();
            UnknownD = reader.ReadU32();
            Position = ReadVector(reader);
            Rotation = ReadVector(reader);
            Scale = ReadVector(reader);
            PreviousPosition = ReadVector(reader);
            PreviousRotation = ReadVector(reader);
            PreviousScale = ReadVector(reader);
            Unknown71 = reader.ReadU8();
            Unknown72 = reader.ReadU64();
            Unknown7A = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteBytes(Lead);
                writer.WriteU32(Unknown0);
                writer.WriteU8(Unknown4);
                writer.WriteU64(Prop);
                writer.WriteU32(UnknownD);
                foreach (Vector4 v in Vectors)
                    writer.Write(v);
                writer.WriteU8(Unknown71);
                writer.WriteU64(Unknown72);
                writer.WriteU8(Unknown7A);
            }
            writer.WriteBytes(Tail);
        }

        private static Vector4 ReadVector(GamePacketReader reader)
            => new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
    }
}
