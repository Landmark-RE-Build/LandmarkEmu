// PlayerUpdate 0x26 sub 0x39 (S→C): a player went down (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Health.cs before, Health.BuildKnockedOut).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// KnockedOut, PlayerUpdate 0x26 sub 0x39, S→C (reader FUN_142b8efc0) [P]. Layout: <c>{u64 victim, character info
    /// (victim), stat block, character info (killer), stat block, damage report, u32}</c>. What every client on the
    /// landscape is told when a player goes down: the client adds a kill-feed line and runs the victim's own knocked-out
    /// handling (entity vtable +0x3f0), which makes the body revivable on other screens (Game/Combat/Health). Most fields
    /// are not decoded; the server sends the names and guids and zeros for the rest.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.KnockedOut, Direction.ToClient)]
    public sealed class PlayerUpdateKnockedOut : ZoneMessage
    {
        public ulong Victim { get; set; }
        public KnockedOutCharacterInfo VictimInfo { get; set; } = new();
        public KnockedOutStatBlock VictimStats { get; set; } = new();
        public KnockedOutCharacterInfo KillerInfo { get; set; } = new();
        public KnockedOutStatBlock KillerStats { get; set; } = new();
        public KnockedOutDamageReport Report { get; set; } = new();

        /// <summary>Not decoded; the server sends 0.</summary>
        public uint UnknownEnd { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Victim = reader.ReadU64();
            VictimInfo = reader.ReadRecord<KnockedOutCharacterInfo>();
            VictimStats = reader.ReadRecord<KnockedOutStatBlock>();
            KillerInfo = reader.ReadRecord<KnockedOutCharacterInfo>();
            KillerStats = reader.ReadRecord<KnockedOutStatBlock>();
            Report = reader.ReadRecord<KnockedOutDamageReport>();
            UnknownEnd = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Victim);
            writer.WriteRecord(VictimInfo);
            writer.WriteRecord(VictimStats);
            writer.WriteRecord(KillerInfo);
            writer.WriteRecord(KillerStats);
            writer.WriteRecord(Report);
            writer.WriteU32(UnknownEnd);
        }

        /// <summary>Reads <paramref name="count"/> u32 into a new array.</summary>
        internal static uint[] ReadU32s(GamePacketReader reader, int count)
        {
            var values = new uint[count];
            for (int i = 0; i < count; i++)
                values[i] = reader.ReadU32();
            return values;
        }

        /// <summary>Writes exactly <paramref name="count"/> u32: the array's values, 0 past its end.</summary>
        internal static void WriteU32s(GamePacketWriter writer, uint[] values, int count)
        {
            for (int i = 0; i < count; i++)
                writer.WriteU32(values != null && i < values.Length ? values[i] : 0u);
        }
    }

    /// <summary>
    /// The character info of a KnockedOut (FUN_142b8bda0): <c>{string name, u64 guid, u32 x 4, u8, u32 x 9, {list of
    /// 3-u32 entries, u32, string, u32, u32}, u32 x 7, u64, u32 x 2, u32 x 3, u32}</c>. Only the name and guid are
    /// decoded.
    /// </summary>
    public sealed class KnockedOutCharacterInfo : IZoneRecord
    {
        public string Name { get; set; } = "";
        public ulong Guid { get; set; }
        public uint[] Unknown1 { get; set; } = new uint[4];
        public byte Unknown2 { get; set; }
        public uint[] Unknown3 { get; set; } = new uint[9];
        public List<KnockedOutEntry> Entries { get; set; } = new();
        public uint Unknown4 { get; set; }
        public string Text { get; set; } = "";
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint[] Unknown7 { get; set; } = new uint[7];
        public ulong Unknown8 { get; set; }
        public uint[] Unknown9 { get; set; } = new uint[2];
        public uint[] Unknown10 { get; set; } = new uint[3];
        public uint Unknown11 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            Guid = reader.ReadU64();
            Unknown1 = PlayerUpdateKnockedOut.ReadU32s(reader, 4);
            Unknown2 = reader.ReadU8();
            Unknown3 = PlayerUpdateKnockedOut.ReadU32s(reader, 9);
            Entries = reader.ReadRecords<KnockedOutEntry>(12);
            Unknown4 = reader.ReadU32();
            Text = reader.ReadStr();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
            Unknown7 = PlayerUpdateKnockedOut.ReadU32s(reader, 7);
            Unknown8 = reader.ReadU64();
            Unknown9 = PlayerUpdateKnockedOut.ReadU32s(reader, 2);
            Unknown10 = PlayerUpdateKnockedOut.ReadU32s(reader, 3);
            Unknown11 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name ?? "");
            writer.WriteU64(Guid);
            PlayerUpdateKnockedOut.WriteU32s(writer, Unknown1, 4);
            writer.WriteU8(Unknown2);
            PlayerUpdateKnockedOut.WriteU32s(writer, Unknown3, 9);
            writer.WriteRecords(Entries);
            writer.WriteU32(Unknown4);
            writer.WriteStr(Text ?? "");
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
            PlayerUpdateKnockedOut.WriteU32s(writer, Unknown7, 7);
            writer.WriteU64(Unknown8);
            PlayerUpdateKnockedOut.WriteU32s(writer, Unknown9, 2);
            PlayerUpdateKnockedOut.WriteU32s(writer, Unknown10, 3);
            writer.WriteU32(Unknown11);
        }
    }

    /// <summary>One 3-u32 entry of a KnockedOut character info's list (not decoded; the server sends none).</summary>
    public sealed class KnockedOutEntry : IZoneRecord
    {
        public uint A { get; set; }
        public uint B { get; set; }
        public uint C { get; set; }

        public void Read(GamePacketReader reader)
        {
            A = reader.ReadU32();
            B = reader.ReadU32();
            C = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(A);
            writer.WriteU32(B);
            writer.WriteU32(C);
        }
    }

    /// <summary>The stat block of a KnockedOut (FUN_142b96d60): <c>{u64 guid, u32 x 12}</c>; the u32 are not decoded.</summary>
    public sealed class KnockedOutStatBlock : IZoneRecord
    {
        public ulong Guid { get; set; }
        public uint[] Values { get; set; } = new uint[12];

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Values = PlayerUpdateKnockedOut.ReadU32s(reader, 12);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            PlayerUpdateKnockedOut.WriteU32s(writer, Values, 12);
        }
    }

    /// <summary>
    /// The damage report of a KnockedOut (FUN_142b84fd0): <c>{u8 x 2, u32, u64 x 3, u32 x 8, u32 x 4, u32 x 4}</c>. The
    /// server sends the killer and the victim as the first two u64; the rest is not decoded (zeros).
    /// </summary>
    public sealed class KnockedOutDamageReport : IZoneRecord
    {
        public byte Unknown0 { get; set; }
        public byte Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public ulong Killer { get; set; }
        public ulong Victim { get; set; }
        public ulong Unknown3 { get; set; }

        /// <summary>The 8 + 4 + 4 u32 after the guids.</summary>
        public uint[] Values { get; set; } = new uint[16];

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU8();
            Unknown1 = reader.ReadU8();
            Unknown2 = reader.ReadU32();
            Killer = reader.ReadU64();
            Victim = reader.ReadU64();
            Unknown3 = reader.ReadU64();
            Values = PlayerUpdateKnockedOut.ReadU32s(reader, 16);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU8(Unknown0);
            writer.WriteU8(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU64(Killer);
            writer.WriteU64(Victim);
            writer.WriteU64(Unknown3);
            PlayerUpdateKnockedOut.WriteU32s(writer, Values, 16);
        }
    }
}
