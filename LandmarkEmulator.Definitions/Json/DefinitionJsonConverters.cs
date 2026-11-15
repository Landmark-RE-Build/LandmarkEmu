// DefinitionJsonConverters.cs: the value converters of DefinitionJson. Each one makes a value survive a JSON round
// trip exactly: 64-bit integers as decimal strings, floats bit for bit, opaque bytes and non-UTF-8 strings as $bytes.

using System.Buffers;
using System.Numerics;
using System.Text.Unicode;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// u64 as a decimal string (<c>"18446744073709551615"</c>): a JSON number above 2^53 loses digits in most editors
    /// and in JavaScript. A plain JSON number is accepted on read (exact here), a string is always written.
    /// </summary>
    internal sealed class UInt64AsStringConverter : JsonConverter<ulong>
    {
        public override ulong Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetUInt64(out ulong number))
                return number;
            if (reader.TokenType == JsonTokenType.String
                && ulong.TryParse(reader.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out ulong value))
                return value;
            throw new JsonException("A u64 is a decimal string of digits (\"12345\").");
        }

        public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>i64 as a decimal string, for the same reason as <see cref="UInt64AsStringConverter"/>.</summary>
    internal sealed class Int64AsStringConverter : JsonConverter<long>
    {
        public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out long number))
                return number;
            if (reader.TokenType == JsonTokenType.String
                && long.TryParse(reader.GetString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value))
                return value;
            throw new JsonException("An i64 is a decimal string (\"-12345\").");
        }

        public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The exact float rules shared by <see cref="SingleConverter"/>, <see cref="DoubleConverter"/> and the vector
    /// converters. A finite value is written as the shortest decimal that parses back to the same bits ("R"), so
    /// -0, subnormals and the extremes survive. A non-finite value (NaN, ±Infinity) is refused unless the kind allows
    /// it; then it is written as <c>{"$f32": "&lt;8 hex digits&gt;"}</c> / <c>{"$f64": "&lt;16 hex digits&gt;"}</c>, so a
    /// NaN keeps its payload. A number that overflows to infinity when parsed is refused either way (only the $f
    /// form may hold a non-finite value, and only a non-finite one).
    /// </summary>
    internal static class ExactFloat
    {
        internal const string Single = "$f32";
        internal const string Double = "$f64";

        internal static float ReadSingle(ref Utf8JsonReader reader, bool allowNonFinite)
        {
            if (reader.TokenType == JsonTokenType.Number)
            {
                float value = float.Parse(RawNumber(ref reader), NumberStyles.Float, CultureInfo.InvariantCulture);
                if (!float.IsFinite(value))
                    throw new JsonException("A f32 number is out of range (it parses to infinity).");
                return value;
            }
            uint bits = (uint)ReadBits(ref reader, Single, 8, allowNonFinite);
            float special = BitConverter.UInt32BitsToSingle(bits);
            if (float.IsFinite(special))
                throw new JsonException($"{Single} holds only NaN / infinity; write a finite f32 as a number.");
            return special;
        }

        internal static void WriteSingle(Utf8JsonWriter writer, float value, bool allowNonFinite)
        {
            if (float.IsFinite(value))
            {
                writer.WriteRawValue(value.ToString("R", CultureInfo.InvariantCulture), skipInputValidation: true);
                return;
            }
            if (!allowNonFinite)
                throw new JsonException($"A non-finite f32 ({value}) is not allowed in this kind (DefinitionKind AllowNonFinite).");
            WriteBits(writer, Single, BitConverter.SingleToUInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture));
        }

        internal static double ReadDouble(ref Utf8JsonReader reader, bool allowNonFinite)
        {
            if (reader.TokenType == JsonTokenType.Number)
            {
                double value = double.Parse(RawNumber(ref reader), NumberStyles.Float, CultureInfo.InvariantCulture);
                if (!double.IsFinite(value))
                    throw new JsonException("A f64 number is out of range (it parses to infinity).");
                return value;
            }
            ulong bits = ReadBits(ref reader, Double, 16, allowNonFinite);
            double special = BitConverter.UInt64BitsToDouble(bits);
            if (double.IsFinite(special))
                throw new JsonException($"{Double} holds only NaN / infinity; write a finite f64 as a number.");
            return special;
        }

        internal static void WriteDouble(Utf8JsonWriter writer, double value, bool allowNonFinite)
        {
            if (double.IsFinite(value))
            {
                writer.WriteRawValue(value.ToString("R", CultureInfo.InvariantCulture), skipInputValidation: true);
                return;
            }
            if (!allowNonFinite)
                throw new JsonException($"A non-finite f64 ({value}) is not allowed in this kind (DefinitionKind AllowNonFinite).");
            WriteBits(writer, Double, BitConverter.DoubleToUInt64Bits(value).ToString("x16", CultureInfo.InvariantCulture));
        }

        private static ReadOnlySpan<byte> RawNumber(ref Utf8JsonReader reader)
            => reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan;

        private static ulong ReadBits(ref Utf8JsonReader reader, string name, int digits, bool allowNonFinite)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"A float is a JSON number (or {{\"{name}\": \"<hex bits>\"}} for NaN / infinity).");
            if (!allowNonFinite)
                throw new JsonException($"A non-finite float ({name}) is not allowed in this kind (DefinitionKind AllowNonFinite).");
            reader.Read();
            if (reader.TokenType != JsonTokenType.PropertyName || reader.GetString() != name)
                throw new JsonException($"Expected {{\"{name}\": \"<{digits} hex digits>\"}}.");
            reader.Read();
            string hex = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
            if (hex == null || hex.Length != digits
                || !ulong.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong bits))
                throw new JsonException($"{name} takes exactly {digits} hex digits.");
            reader.Read();
            if (reader.TokenType != JsonTokenType.EndObject)
                throw new JsonException($"{{\"{name}\": ...}} has exactly one property.");
            return bits;
        }

        private static void WriteBits(Utf8JsonWriter writer, string name, string hex)
        {
            writer.WriteStartObject();
            writer.WriteString(name, hex);
            writer.WriteEndObject();
        }
    }

    /// <summary>f32, exact (see <see cref="ExactFloat"/>).</summary>
    internal sealed class SingleConverter(bool allowNonFinite) : JsonConverter<float>
    {
        public override float Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => ExactFloat.ReadSingle(ref reader, allowNonFinite);

        public override void Write(Utf8JsonWriter writer, float value, JsonSerializerOptions options)
            => ExactFloat.WriteSingle(writer, value, allowNonFinite);
    }

    /// <summary>f64, exact (see <see cref="ExactFloat"/>).</summary>
    internal sealed class DoubleConverter(bool allowNonFinite) : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => ExactFloat.ReadDouble(ref reader, allowNonFinite);

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
            => ExactFloat.WriteDouble(writer, value, allowNonFinite);
    }

    /// <summary>
    /// Vectors and quaternions as arrays of exact floats (<c>[x, y, z, w]</c>). Their components are fields, which
    /// the serializer would otherwise skip (it writes properties only), so without this a position would vanish.
    /// </summary>
    internal sealed class FloatArrayConverter<T>(bool allowNonFinite, int length, Func<float[], T> create, Func<T, float[]> parts) : JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException($"A {typeof(T).Name} is an array of {length} numbers.");
            var values = new float[length];
            for (int i = 0; i < length; i++)
            {
                if (!reader.Read() || reader.TokenType == JsonTokenType.EndArray)
                    throw new JsonException($"A {typeof(T).Name} has {length} numbers.");
                values[i] = ExactFloat.ReadSingle(ref reader, allowNonFinite);
            }
            if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
                throw new JsonException($"A {typeof(T).Name} has {length} numbers.");
            return create(values);
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (float component in parts(value))
                ExactFloat.WriteSingle(writer, component, allowNonFinite);
            writer.WriteEndArray();
        }
    }

    /// <summary>
    /// Opaque bytes (an undecoded record body, an unknown tail) as <c>{"$bytes": "&lt;base64&gt;"}</c>. The object form
    /// (rather than the serializer's plain base64 string) makes a blob unmistakable for a text in an editor and on
    /// the admin page.
    /// </summary>
    internal sealed class BytesConverter : JsonConverter<byte[]>
    {
        internal const string Name = "$bytes";

        public override bool HandleNull => false;

        public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => ReadObject(ref reader) ?? throw new JsonException($"Opaque bytes are {{\"{Name}\": \"<base64>\"}}.");

        public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteBase64String(Name, value);
            writer.WriteEndObject();
        }

        /// <summary>Reads <c>{"$bytes": "..."}</c>; null when the token is not an object.</summary>
        internal static byte[] ReadObject(ref Utf8JsonReader reader)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                return null;
            reader.Read();
            if (reader.TokenType != JsonTokenType.PropertyName || reader.GetString() != Name)
                throw new JsonException($"Expected {{\"{Name}\": \"<base64>\"}}.");
            reader.Read();
            if (reader.TokenType != JsonTokenType.String || !reader.TryGetBytesFromBase64(out byte[] bytes))
                throw new JsonException($"{Name} takes a base64 string.");
            reader.Read();
            if (reader.TokenType != JsonTokenType.EndObject)
                throw new JsonException($"{{\"{Name}\": ...}} has exactly one property.");
            return bytes;
        }
    }

    /// <summary>
    /// A <see cref="WireString"/>: a plain JSON string when its bytes are valid UTF-8 (then the text encodes back to
    /// exactly those bytes), else <c>{"$bytes": "&lt;base64&gt;"}</c>.
    /// </summary>
    internal sealed class WireStringConverter : JsonConverter<WireString>
    {
        public override WireString Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
                return WireString.FromText(reader.GetString());
            byte[] bytes = BytesConverter.ReadObject(ref reader)
                ?? throw new JsonException($"A wire string is a JSON string or {{\"{BytesConverter.Name}\": \"<base64>\"}}.");
            if (Utf8.IsValid(bytes))
                throw new JsonException($"{BytesConverter.Name} is only for bytes that are not valid UTF-8; write this one as a string.");
            return new WireString(bytes);
        }

        public override void Write(Utf8JsonWriter writer, WireString value, JsonSerializerOptions options)
        {
            if (value.IsValidUtf8)
            {
                writer.WriteStringValue(value.Bytes);
                return;
            }
            writer.WriteStartObject();
            writer.WriteBase64String(BytesConverter.Name, value.Bytes);
            writer.WriteEndObject();
        }
    }

    /// <summary>The vector / quaternion converters, built once per float rule.</summary>
    internal static class VectorConverters
    {
        internal static IEnumerable<JsonConverter> Create(bool allowNonFinite)
        {
            yield return new FloatArrayConverter<Vector2>(allowNonFinite, 2, v => new Vector2(v[0], v[1]), v => new[] { v.X, v.Y });
            yield return new FloatArrayConverter<Vector3>(allowNonFinite, 3, v => new Vector3(v[0], v[1], v[2]), v => new[] { v.X, v.Y, v.Z });
            yield return new FloatArrayConverter<Vector4>(allowNonFinite, 4, v => new Vector4(v[0], v[1], v[2], v[3]), v => new[] { v.X, v.Y, v.Z, v.W });
            yield return new FloatArrayConverter<Quaternion>(allowNonFinite, 4, v => new Quaternion(v[0], v[1], v[2], v[3]), v => new[] { v.X, v.Y, v.Z, v.W });
        }
    }
}
