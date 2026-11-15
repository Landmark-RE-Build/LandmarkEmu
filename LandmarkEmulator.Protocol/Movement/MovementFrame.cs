// MovementFrame.cs: one movement body, the frame of the gateway's PositionUpdate channel (channel 2) and the movement
// block of Position 0x7F and LightweightToFullPc 0x5B (rewrite step W3.3, docs/refactor-plan.md "Packet models": the
// movement frame codec; was WorldServer/Network/PositionUpdate.cs, the movement-body writer of Creatures.Network.cs and
// MovementFanout.TimeOf). The relay copies frames as bytes; this wraps them without a copy.
using System.Buffers.Binary;

namespace LandmarkEmulator.Protocol.Movement
{
    /// <summary>
    /// A movement body as bytes: what a client sends on its PositionUpdate channel and what the server relays to the
    /// other clients inside Position 0x7F (and puts in LightweightToFullPc 0x5B). A struct over the client's own array,
    /// so passing one along allocates nothing; the reads below look at the bytes in place.
    /// </summary>
    /// <remarks>
    /// Layout (the 0.695 client's reader, the same for 0x7F and the 0x5B block; serializer FUN_142c141c0) [P]:
    /// <c>u8 type, u32 time (the sender's ms clock), u8 version</c>, then per type values packed as signed ints with
    /// 2-bit length (<see cref="MovementPacking"/>), each divided by 10^precision:
    /// <list type="bullet">
    /// <item>0 (full): position (3, p2), rotation (4, p5), velocity (3, p5), 4 (p2), 4 (p2), 1 (p1), 1 (p5), the state
    /// word (an unsigned int with 2-bit length, <see cref="TryReadState"/>), then one more signed int (+0x84; the client's
    /// switch falls through from type 0 into type 5);</item>
    /// <item>1: the state word alone;</item>
    /// <item>2: position (3, p2), velocity (3, p5);</item>
    /// <item>3: rotation quaternion x, y, z, w (4, p5), 4 (p2);</item>
    /// <item>4: 4 (p2), 1 (p1), 1 (p5);</item>
    /// <item>5: the one signed int (+0x84);</item>
    /// <item>any other type: nothing after the header.</item>
    /// </list>
    /// When the state word has bit 0x10000000 (standing on a supporting entity; only types 0 and 1 carry the word), 4
    /// more signed ints follow: the offset from that entity (3 × value / 100) and its transient id (docs/protocol.md 4.3).
    /// </remarks>
    public readonly struct MovementFrame
    {
        /// <summary>Where the packed values start: after the type byte, the u32 time and the version byte.</summary>
        public const int FieldsOffset = 6;

        /// <summary>
        /// Movement state bit 0x2000000: the character is sitting [P]. The writer FUN_142ca4ce0 copies it from the
        /// character's flag +0x1461 bit 0x4, which the client's own /sit sets (FUN_1433b4e90 → FUN_142ec31e0; the client
        /// then sits in movement mode 6, FUN_142ecd1d0 → FUN_142eadb50 → FUN_142ea4a70, AnimationSelection 351). An
        /// observer applies it in FUN_142ea8bb0: set → the same flag, so that client sits the character too; cleared while
        /// set → FUN_142e93b20 stands it up (selection 478) and clears the flag. The bit is in the full-body mask
        /// 0x201f810, so each change goes out as a type-0 body (kept as the player's last full movement for newcomers).
        /// The flag is only cleared on the sitting client by moving / jumping (FUN_142e93b20) or by
        /// RequestAnimationSelection's clear-sit bool (FUN_142ec9840): a server animation alone leaves it set.
        /// </summary>
        public const uint SittingState = 0x2000000;

        /// <summary>State word bit 0x10000000: standing on a supporting entity; the platform block follows the body.</summary>
        public const uint OnSupportState = 0x10000000;

        /// <summary>The body's bytes (the array it was made from; never copied).</summary>
        public byte[] Bytes { get; }

        public MovementFrame(byte[] bytes) => Bytes = bytes;

        /// <summary>The body's length in bytes.</summary>
        public int Length => Bytes.Length;

        /// <summary>
        /// The body's time: the u32 after its type byte (the client's serializer FUN_142c141c0 writes u8 type, u32 time,
        /// u8, then the type's fields; the server's own bodies, <see cref="Full"/>, have the same head) [P]. 0 for a body
        /// too short to have one.
        /// </summary>
        public uint Time => TimeOf(Bytes);

        /// <summary><see cref="Time"/> of a body held as bytes; 0 for null or a body too short to have one.</summary>
        public static uint TimeOf(byte[] movement)
            => movement != null && movement.Length >= 5 ? BinaryPrimitives.ReadUInt32LittleEndian(movement.AsSpan(1, 4)) : 0u;

        /// <summary>
        /// The position (types 0 and 2) and rotation (types 0 and 3) of the body; false for a type without either or a
        /// body too short for them.
        /// </summary>
        public bool TryRead(out Vector3? position, out Quaternion? rotation)
        {
            byte[] data = Bytes;
            position = null;
            rotation = null;
            if (data.Length <= FieldsOffset)
                return false;

            int offset = FieldsOffset;
            switch (data[0])
            {
                case 0x00:
                    if (!MovementPacking.TryReadVector3(data, ref offset, 2, out Vector3 fullPosition)
                        || !MovementPacking.TryReadQuaternion(data, ref offset, out Quaternion fullRotation))
                        return false;
                    position = fullPosition;
                    rotation = fullRotation;
                    return true;
                case 0x02:
                    if (!MovementPacking.TryReadVector3(data, ref offset, 2, out Vector3 movedPosition))
                        return false;
                    position = movedPosition;
                    return true;
                case 0x03:
                    if (!MovementPacking.TryReadQuaternion(data, ref offset, out Quaternion turnedRotation))
                        return false;
                    rotation = turnedRotation;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The velocity (m/s) of a movement body that carries one: type 0 after position and rotation, type 2 after the
        /// position (layouts above). Used for "is the player in the air" checks (Consumables, TASKS 6.19).
        /// </summary>
        public bool TryReadVelocity(out Vector3 velocity)
        {
            byte[] data = Bytes;
            velocity = default;
            if (data.Length <= FieldsOffset || (data[0] != 0x00 && data[0] != 0x02))
                return false;
            int offset = FieldsOffset;
            if (!MovementPacking.TryReadVector3(data, ref offset, 2, out _))
                return false;
            if (data[0] == 0x00 && !MovementPacking.TryReadQuaternion(data, ref offset, out _))
                return false;
            return MovementPacking.TryReadVector3(data, ref offset, 5, out velocity);
        }

        /// <summary>
        /// The movement state word (2-bit-length uint: bits 0-1 the extra byte count, the value shifted left 2): type 0
        /// after its 20 packed values, type 1 alone (docs/protocol.md 4.3; types 2-5 carry none). Bits (client writer
        /// FUN_142ca4ce0, trace/0695/agent-leads2-b.md L121) [P]: 0x1 always, 0x2 diving, 0x4 sprint, 0x10 jumping, 0x20
        /// falling, 0x40 not moving, 0x400 landed / on the ground, 0x800 double jump, 0x1000 gliding, 0x2000 strafing,
        /// 0x4000 movement input held, 0x10000 vaulting, 0x40000 / 0x80000 / 0x100000 grapple deploy / fire / grappling,
        /// 0x200000 ledge grab, 0x800000 flung, 0x1000000 fell off, 0x2000000 sitting (<see cref="SittingState"/>),
        /// 0x10000000 standing on a supporting entity (the body then carries 3 × p2 offset from it and a signed 2-bit int,
        /// its id), 0x20000000 the trailing uint carries a value.
        /// <para>A type-0 body that ends right after its 20 values throws (an index past the end), as the server's reader
        /// always did.</para>
        /// </summary>
        public bool TryReadState(out uint state)
        {
            byte[] data = Bytes;
            state = 0;
            if (data.Length <= FieldsOffset || (data[0] != 0x00 && data[0] != 0x01))
                return false;
            int offset = FieldsOffset;
            if (data[0] == 0x00)
                for (int i = 0; i < 20; i++)
                    if (!MovementPacking.TryReadSigned(data, ref offset, out _))
                        return false;
            int extra = data[offset] & 3;
            if (offset + extra >= data.Length)
                return false;
            uint raw = 0;
            for (int i = 0; i <= extra; i++)
                raw |= (uint)data[offset + i] << (8 * i);
            state = raw >> 2;
            return true;
        }

        /// <summary>
        /// The body moved from the sender's local map frame to the frame other clients expect (the rewrite of the
        /// position's three values, the rest copied as it is).
        /// </summary>
        /// <remarks>
        /// A client subtracts the zone origin / 10 from positions it receives for other characters (0.589 client,
        /// confirmed live: relaying local positions put characters exactly origin/10 away), while its own updates
        /// are already local. Only the position (the first 3 values of types 0 and 2) changes; the rest is copied,
        /// including the platform block (an offset is a difference, and the supporting entity's id is the same for
        /// every viewer). The three values are written again in their smallest form. Any other body (another type, too
        /// short, an unreadable position) is returned as it is, the same array. One array is allocated, of the result's
        /// exact length.
        /// </remarks>
        public MovementFrame ToRemote(Vector3 offset) => new(RewriteOffset(Bytes, offset));

        /// <summary><see cref="ToRemote"/> over bytes: a new array with the position moved, or <paramref name="data"/> itself.</summary>
        public static byte[] RewriteOffset(byte[] data, Vector3 offset)
        {
            if (data.Length <= FieldsOffset || (data[0] != 0x00 && data[0] != 0x02))
                return data;

            int end = FieldsOffset;
            if (!MovementPacking.TryReadSigned(data, ref end, out int x)
                || !MovementPacking.TryReadSigned(data, ref end, out int y)
                || !MovementPacking.TryReadSigned(data, ref end, out int z))
                return data;

            x += (int)MathF.Round(offset.X * 100f);
            y += (int)MathF.Round(offset.Y * 100f);
            z += (int)MathF.Round(offset.Z * 100f);
            var result = new byte[FieldsOffset + MovementPacking.SignedLength(x) + MovementPacking.SignedLength(y)
                + MovementPacking.SignedLength(z) + (data.Length - end)];
            data.AsSpan(0, FieldsOffset).CopyTo(result);
            int at = FieldsOffset;
            at += MovementPacking.WriteSigned(result.AsSpan(at), x);
            at += MovementPacking.WriteSigned(result.AsSpan(at), y);
            at += MovementPacking.WriteSigned(result.AsSpan(at), z);
            data.AsSpan(end).CopyTo(result.AsSpan(at));
            return result;
        }

        /// <summary>
        /// A full type-0 body as the server builds it for an entity it moves (creatures, pets, platforms, a teleported
        /// player): <paramref name="time"/>, version 1; position (p2), rotation x, y, z, w (p5), velocity (p5), then
        /// zeros for the other 10 values, the state word (0x401 moving, 0x441 standing still: bit 0x40, as live clients
        /// send it; 2 bytes) and an empty trailing int. Positions in the frame the receiver expects for that entity.
        /// </summary>
        public static MovementFrame Full(uint time, Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            // Header 6, 20 values of at most 4 bytes, the 2-byte state word and the trailing byte.
            Span<byte> body = stackalloc byte[FieldsOffset + 20 * MovementPacking.MaxLength + 3];
            body[0] = 0x00;
            BinaryPrimitives.WriteUInt32LittleEndian(body.Slice(1), time);
            body[5] = 0x01;
            int at = FieldsOffset;
            void Put(Span<byte> output, float v, int precision)
                => at += MovementPacking.WriteSigned(output.Slice(at), (int)MathF.Round(v * MathF.Pow(10, precision)));
            Put(body, position.X, 2);
            Put(body, position.Y, 2);
            Put(body, position.Z, 2);
            Put(body, rotation.X, 5);
            Put(body, rotation.Y, 5);
            Put(body, rotation.Z, 5);
            Put(body, rotation.W, 5);
            // Velocity (m/s): the client picks walk/run/idle from it.
            Put(body, velocity.X, 5);
            Put(body, velocity.Y, 5);
            Put(body, velocity.Z, 5);
            for (int i = 0; i < 8; i++)
                Put(body, 0f, 2);
            Put(body, 0f, 1);
            Put(body, 0f, 5);
            // Movement state (2-bit-length uint), as live clients send it: 0x401 moving, 0x441 standing still (bit 0x40);
            // then the empty extra block.
            uint state = velocity == Vector3.Zero ? 0x441u : 0x401u;
            uint packed = (state << 2) | 1;                 // 2 bytes
            body[at++] = (byte)(packed & 0xFF);
            body[at++] = (byte)(packed >> 8);
            body[at++] = 0x00;
            return new MovementFrame(body.Slice(0, at).ToArray());
        }

        /// <summary>
        /// The length of the one body that starts <paramref name="data"/>, read the way the client reads it (layout
        /// above, platform block included); -1 when the data ends first. Bytes after it are not looked at.
        /// </summary>
        public static int Measure(ReadOnlySpan<byte> data)
        {
            if (data.Length < FieldsOffset)
                return -1;
            int offset = FieldsOffset;
            uint state = 0;
            int signed = data[0] switch { 0 => 20, 2 => 6, 3 => 8, 4 => 6, _ => 0 };
            if (!Skip(data, ref offset, signed))
                return -1;
            if (data[0] is 0 or 1 && !MovementPacking.TryReadUnsigned(data, ref offset, out state))
                return -1;
            if (data[0] is 0 or 5 && !Skip(data, ref offset, 1))
                return -1;
            if ((state & OnSupportState) != 0 && !Skip(data, ref offset, 4))
                return -1;
            return offset;
        }

        private static bool Skip(ReadOnlySpan<byte> data, ref int offset, int count)
        {
            for (int i = 0; i < count; i++)
                if (!MovementPacking.TryReadSigned(data, ref offset, out _))
                    return false;
            return true;
        }

        /// <summary>
        /// Reads one body from a packet (the movement block of Position 0x7F and LightweightToFullPc 0x5B: no length in
        /// front, so its end comes from its layout, <see cref="Measure"/>). Throws <see cref="EndOfStreamException"/>
        /// when the packet ends inside it.
        /// </summary>
        public static MovementFrame Read(GamePacketReader reader)
        {
            int length = Measure(reader.GetRemainingData());
            if (length < 0)
                throw new EndOfStreamException($"movement body: {reader.BytesRemaining} bytes left, too short for its layout");
            return new MovementFrame(reader.ReadBytes((uint)length));
        }

        /// <summary>Writes the body's bytes as they are.</summary>
        public void Write(GamePacketWriter writer) => writer.WriteBytes(Bytes);
    }
}
