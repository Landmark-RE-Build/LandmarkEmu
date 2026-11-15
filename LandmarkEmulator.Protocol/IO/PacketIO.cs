// The read / write helpers of the packet models (rewrite step W0.5, docs/refactor-plan.md "Packet models").
namespace LandmarkEmulator.Protocol.IO
{
    /// <summary>
    /// Extension helpers for packet models, on top of <see cref="GamePacketReader"/> / <see cref="GamePacketWriter"/>
    /// (little endian, strings as u32 length + UTF-8):
    /// <list type="bullet">
    ///   <item><b>Explicit widths</b> (<c>WriteU16</c>, <c>ReadF32</c> ...): the same bytes as the writer's and reader's
    ///   overloads, but the width is in the name, so <c>Write((ushort)x)</c> versus <c>Write(x)</c> cannot pick the wrong
    ///   one (docs/protocol.md 1.5).</item>
    ///   <item><b>Lists</b> with a u32 / u16 / u8 count, or a fixed count. A read list checks the count against the bytes
    ///   left (<c>minElementSize</c> each) before it allocates, so a forged count cannot make the server allocate
    ///   gigabytes.</item>
    ///   <item><b>Records</b> (<see cref="IZoneRecord"/>), one or a u32-counted list.</item>
    ///   <item><b>Lenient reads</b> (<c>TryReadU32(out v, fallback)</c> ...): false and the fallback when the body has run
    ///   short, never a throw. A model uses them only where the old code tolerated a short body, and then sets its
    ///   <see cref="ZoneMessage.Truncated"/> so the handler sees what the old code saw.
    ///   <c>ReadToEnd</c> keeps an undecoded tail.</item>
    /// </list>
    /// </summary>
    public static class PacketIO
    {
        // ---- explicit widths ------------------------------------------------------------------------------------------

        public static void WriteU8(this GamePacketWriter writer, byte value) => writer.Write(value);
        public static void WriteU16(this GamePacketWriter writer, ushort value) => writer.WriteUShort(value);
        public static void WriteU32(this GamePacketWriter writer, uint value) => writer.Write(value);
        public static void WriteU64(this GamePacketWriter writer, ulong value) => writer.Write(value);
        public static void WriteI32(this GamePacketWriter writer, int value) => writer.Write(value);
        public static void WriteI64(this GamePacketWriter writer, long value) => writer.Write(value);
        public static void WriteF32(this GamePacketWriter writer, float value) => writer.Write(value);
        public static void WriteF64(this GamePacketWriter writer, double value) => writer.Write(value);
        public static void WriteBool(this GamePacketWriter writer, bool value) => writer.Write(value);
        /// <summary>u32 byte length, then UTF-8.</summary>
        public static void WriteStr(this GamePacketWriter writer, string value) => writer.Write(value);

        public static byte ReadU8(this GamePacketReader reader) => reader.ReadByte();
        public static ushort ReadU16(this GamePacketReader reader) => reader.ReadUShort();
        public static uint ReadU32(this GamePacketReader reader) => reader.ReadUInt();
        public static ulong ReadU64(this GamePacketReader reader) => reader.ReadULong();
        public static int ReadI32(this GamePacketReader reader) => reader.ReadInt();
        public static long ReadI64(this GamePacketReader reader) => reader.ReadLong();
        public static float ReadF32(this GamePacketReader reader) => reader.ReadSingle();
        // (a bool: the reader's own ReadBool, one byte)
        public static double ReadF64(this GamePacketReader reader) => reader.ReadDouble();
        /// <summary>u32 byte length, then UTF-8.</summary>
        public static string ReadStr(this GamePacketReader reader) => reader.ReadString();

        // ---- lists ----------------------------------------------------------------------------------------------------

        /// <summary>u32 count, then each item.</summary>
        public static void WriteList<T>(this GamePacketWriter writer, IReadOnlyCollection<T> items, Action<GamePacketWriter, T> write)
        {
            writer.Write((uint)items.Count);
            foreach (T item in items)
                write(writer, item);
        }

        /// <summary>u16 count, then each item.</summary>
        public static void WriteList16<T>(this GamePacketWriter writer, IReadOnlyCollection<T> items, Action<GamePacketWriter, T> write)
        {
            writer.WriteUShort(checked((ushort)items.Count));
            foreach (T item in items)
                write(writer, item);
        }

        /// <summary>u8 count, then each item.</summary>
        public static void WriteList8<T>(this GamePacketWriter writer, IReadOnlyCollection<T> items, Action<GamePacketWriter, T> write)
        {
            writer.Write(checked((byte)items.Count));
            foreach (T item in items)
                write(writer, item);
        }

        /// <summary>u32 count, then that many items; the count is checked against the bytes left first.</summary>
        public static List<T> ReadList<T>(this GamePacketReader reader, Func<GamePacketReader, T> read, uint minElementSize = 1)
            => ReadCounted(reader, reader.ReadUInt(), read, minElementSize);

        /// <summary>u16 count, then that many items; the count is checked against the bytes left first.</summary>
        public static List<T> ReadList16<T>(this GamePacketReader reader, Func<GamePacketReader, T> read, uint minElementSize = 1)
            => ReadCounted(reader, reader.ReadUShort(), read, minElementSize);

        /// <summary>u8 count, then that many items.</summary>
        public static List<T> ReadList8<T>(this GamePacketReader reader, Func<GamePacketReader, T> read, uint minElementSize = 1)
            => ReadCounted(reader, reader.ReadByte(), read, minElementSize);

        /// <summary>Exactly <paramref name="count"/> items, no count on the wire (fixed-size containers).</summary>
        public static List<T> ReadFixed<T>(this GamePacketReader reader, int count, Func<GamePacketReader, T> read)
        {
            var items = new List<T>(count);
            for (int i = 0; i < count; i++)
                items.Add(read(reader));
            return items;
        }

        private static List<T> ReadCounted<T>(GamePacketReader reader, uint count, Func<GamePacketReader, T> read, uint minElementSize)
        {
            if (minElementSize > 0 && count > reader.BytesRemaining / minElementSize)
                throw new InvalidDataException($"a list of {count} items of at least {minElementSize} bytes, {reader.BytesRemaining} bytes left");
            var items = new List<T>((int)Math.Min(count, 1024u));
            for (uint i = 0; i < count; i++)
                items.Add(read(reader));
            return items;
        }

        // ---- records --------------------------------------------------------------------------------------------------

        /// <summary>A nested record, in place.</summary>
        public static void WriteRecord<T>(this GamePacketWriter writer, T record) where T : IZoneRecord => record.Write(writer);

        /// <summary>A nested record, in place.</summary>
        public static T ReadRecord<T>(this GamePacketReader reader) where T : IZoneRecord, new()
        {
            var record = new T();
            record.Read(reader);
            return record;
        }

        /// <summary>u32 count, then the records.</summary>
        public static void WriteRecords<T>(this GamePacketWriter writer, IReadOnlyCollection<T> records) where T : IZoneRecord
            => writer.WriteList(records, (w, r) => r.Write(w));

        /// <summary>u32 count, then the records (each at least <paramref name="minElementSize"/> bytes).</summary>
        public static List<T> ReadRecords<T>(this GamePacketReader reader, uint minElementSize = 1) where T : IZoneRecord, new()
            => reader.ReadList(r => r.ReadRecord<T>(), minElementSize);

        /// <summary>
        /// How many bytes <paramref name="value"/> (a message or a record) writes: a size for a log line, measured by the
        /// model itself (rewrite step W3.2: Player.SelfPacket's recipe block used a writer of its own for it).
        /// </summary>
        public static int WrittenLength(this IWritable value)
        {
            var writer = new GamePacketWriter();
            value.Write(writer);
            return writer.Count;
        }

        // ---- lenient reads and tails ----------------------------------------------------------------------------------

        public static bool TryReadU8(this GamePacketReader reader, out byte value, byte fallback = 0)
            => Try(reader, 1, r => r.ReadByte(), fallback, out value);

        public static bool TryReadU16(this GamePacketReader reader, out ushort value, ushort fallback = 0)
            => Try(reader, 2, r => r.ReadUShort(), fallback, out value);

        public static bool TryReadU32(this GamePacketReader reader, out uint value, uint fallback = 0)
            => Try(reader, 4, r => r.ReadUInt(), fallback, out value);

        public static bool TryReadU64(this GamePacketReader reader, out ulong value, ulong fallback = 0)
            => Try(reader, 8, r => r.ReadULong(), fallback, out value);

        public static bool TryReadF32(this GamePacketReader reader, out float value, float fallback = 0)
            => Try(reader, 4, r => r.ReadSingle(), fallback, out value);

        public static bool TryReadBool(this GamePacketReader reader, out bool value, bool fallback = false)
            => Try(reader, 1, r => r.ReadBool(), fallback, out value);

        private static bool Try<T>(GamePacketReader reader, uint size, Func<GamePacketReader, T> read, T fallback, out T value)
        {
            if (reader.BytesRemaining < size)
            {
                value = fallback;
                return false;
            }
            value = read(reader);
            return true;
        }

        /// <summary>Every byte left (an undecoded tail, kept as it came; empty at the end).</summary>
        public static byte[] ReadToEnd(this GamePacketReader reader) => reader.ReadBytes(reader.BytesRemaining);
    }
}
