using System.Text.Json.Serialization;

namespace LandmarkEmulator.Tests.Definitions.Library
{
    // TestKinds.cs: definition kinds and a wire record used only by the tests of the definitions library (rewrite step
    // S1). None of them is in LandmarkEmulator.Definitions, so DefinitionKinds.Default never sees them; each test
    // builds its registry with DefinitionKinds.Of(...).

    public enum TestBehaviour
    {
        Stationary = 0,
        Wander = 1,
    }

    /// <summary>A kind with one property of every value type the JSON rules treat specially.</summary>
    [DefinitionKind("test-items", Key = nameof(Id))]
    public sealed class TestItem
    {
        public uint Id { get; set; }
        public string Model { get; set; }
        public ulong Guid { get; set; }
        public long Signed { get; set; }
        public float Scale { get; set; }
        public double Weight { get; set; }
        public byte[] Blob { get; set; }
        public WireString Raw { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public TestBehaviour Behaviour { get; set; }
        public uint? Optional { get; set; }
        public List<TestAbility> Abilities { get; set; } = new();
        public string Notes { get; set; }

        /// <summary>Computed: not data, so not written.</summary>
        public int AbilityCount => Abilities?.Count ?? 0;
    }

    public sealed class TestAbility
    {
        public uint Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>A kind keyed through <see cref="IDefinition"/> (a text key).</summary>
    [DefinitionKind("test-named", Order = OrderMode.Free, Schema = 2)]
    public sealed class TestNamed : IDefinition
    {
        public string Name { get; set; }
        public int Value { get; set; }

        [JsonIgnore]
        public string Key => Name;
    }

    /// <summary>A kind that may hold NaN / infinity.</summary>
    [DefinitionKind("test-floats", Key = nameof(Id), AllowNonFinite = true)]
    public sealed class TestFloats
    {
        public uint Id { get; set; }
        public float Value { get; set; }
        public double Wide { get; set; }
    }

    /// <summary>The envelope of a replayed capture: a captured u64 and a flag byte (the shape of PropBase's).</summary>
    public sealed class TestEnvelope
    {
        public ulong CapturedGuid { get; set; }
        public byte Flag { get; set; }
    }

    /// <summary>
    /// A wire record in the shape the definition codecs of <c>Protocol/Zone/Records/Definitions/</c> have: an
    /// <see cref="IZoneRecord"/> (Read / Write mirror images, plain data, public settable properties, public
    /// parameterless constructor). The kind is declared on <see cref="TestWireKind"/>, as a Protocol record's is.
    /// Layout: u32 id, string model, f32 scale, u64 owner, u32 count + u32 tags, then the rest as an opaque tail.
    /// </summary>
    public sealed class TestWireRecord : IZoneRecord
    {
        public uint Id { get; set; }
        public string Model { get; set; } = "";
        public float Scale { get; set; }
        public ulong Owner { get; set; }
        public List<uint> Tags { get; set; } = new();
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadUInt();
            Model = reader.ReadString();
            Scale = reader.ReadSingle();
            Owner = reader.ReadULong();
            uint count = reader.ReadUInt();
            Tags = new List<uint>();
            for (uint i = 0; i < count; i++)
                Tags.Add(reader.ReadUInt());
            Tail = reader.ReadBytes(reader.BytesRemaining);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Id);
            writer.Write(Model);
            writer.Write(Scale);
            writer.Write(Owner);
            writer.Write((uint)Tags.Count);
            foreach (uint tag in Tags)
                writer.Write(tag);
            writer.WriteBytes(Tail);
        }
    }

    [DefinitionKind("test-wire", Entry = typeof(TestWireRecord), Key = nameof(TestWireRecord.Id))]
    internal static class TestWireKind
    {
    }

    // Declarations that break the rules (DefinitionKindsTests checks each is refused).

    [DefinitionKind("Bad_Kind", Key = nameof(Id))]
    public sealed class TestBadKindId
    {
        public uint Id { get; set; }
    }

    [DefinitionKind("test-no-key")]
    public sealed class TestNoKey
    {
        public uint Id { get; set; }
    }

    [DefinitionKind("test-items", Key = nameof(Id))]
    public sealed class TestDuplicateKind
    {
        public uint Id { get; set; }
    }

    [DefinitionKind("test-wrong-key", Key = "Missing")]
    public sealed class TestWrongKey
    {
        public uint Id { get; set; }
    }
}
