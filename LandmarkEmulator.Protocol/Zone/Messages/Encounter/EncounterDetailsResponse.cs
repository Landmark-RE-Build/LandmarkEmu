// EncounterBase 0x2C sub 0x72 (S→C): an encounter's details (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterDetailsResponse, 0x2C sub 0x72, S→C (reader 0.695 FUN_1432e5dd0) [P]: sent first when an encounter starts.
    /// With the receiver taking part and <see cref="Unknown6498"/> false the client records the encounter as joinable (game
    /// +0x327c8 = 1, FUN_143273c70) and keeps the header's pending id for its RequestEntrance 0x6C. Layout:
    /// <c>{header, EncounterDetailsCommon, bool, u32, int list}</c>. EncounterDetailsCommon (FUN_1432d6ea0): u32, u32, two
    /// lists (FUN_1432db690 / FUN_1432db8f0), u32 +0x50 (→ game +0x3286c), u32 +0x54 (→ game +0x327cc), bool +0x58, bool
    /// +0x59, u32 +0x5c (seconds to enter → game +0x327c0), u32 +0x60, the objective block (FUN_1432508f0: u32 × 5, u32,
    /// bool, 3 reward bundles, objective list, bool × 5, string, u32, bool, u32, bool × 3), bool +0x6490, bool +0x6491 (the
    /// receiver takes part). Every 0.695 reader drops a packet it does not consume exactly [P].
    /// <para>The server sends every list empty: their element layouts are not decoded (OPEN-LEADS), so a count that is
    /// not 0 does not read (InvalidDataException). The names below are the client's offsets where known.</para>
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub (the server
    /// sends the encounter id in both).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.DetailsResponse, Direction.ToClient)]
    public sealed class EncounterDetailsResponse : ZoneMessage
    {
        public uint Pending { get; set; }
        public uint EncounterId { get; set; }

        /// <summary>The details' first u32: the encounter id again.</summary>
        public uint DetailsId { get; set; }
        public uint Unknown04 { get; set; }
        /// <summary>u32 +0x50 (→ game +0x3286c).</summary>
        public uint Unknown50 { get; set; }
        /// <summary>u32 +0x54 (→ game +0x327cc).</summary>
        public uint Unknown54 { get; set; }
        public bool Unknown58 { get; set; }
        public bool Unknown59 { get; set; }
        /// <summary>u32 +0x5c: seconds to enter (→ game +0x327c0); 0 = no entry deadline.</summary>
        public uint EntrySeconds { get; set; }
        public uint Unknown60 { get; set; }

        /// <summary>The objective block's five u32, then its u32 and bool.</summary>
        public uint Objective0 { get; set; }
        public uint Objective1 { get; set; }
        public uint Objective2 { get; set; }
        public uint Objective3 { get; set; }
        public uint Objective4 { get; set; }
        public uint Objective5 { get; set; }
        public bool ObjectiveFlag { get; set; }

        /// <summary>The objective block's three reward bundles (empty ones: see the callers for the values they carry).</summary>
        public RewardBundle Reward0 { get; set; } = new();
        public RewardBundle Reward1 { get; set; } = new();
        public RewardBundle Reward2 { get; set; } = new();

        /// <summary>The five bools after the objective list.</summary>
        public bool ObjectiveBool0 { get; set; }
        public bool ObjectiveBool1 { get; set; }
        public bool ObjectiveBool2 { get; set; }
        public bool ObjectiveBool3 { get; set; }
        public bool ObjectiveBool4 { get; set; }

        /// <summary>The objective block's string: the server sends the encounter's kind ("duel").</summary>
        public string Kind { get; set; } = "";

        /// <summary>The objective block's u32, bool, u32 and three bools after the string.</summary>
        public uint AfterKind0 { get; set; }
        public bool AfterKind1 { get; set; }
        public uint AfterKind2 { get; set; }
        public bool AfterKind3 { get; set; }
        public bool AfterKind4 { get; set; }
        public bool AfterKind5 { get; set; }

        /// <summary>bool +0x6490.</summary>
        public bool Unknown6490 { get; set; }
        /// <summary>bool +0x6491: the receiver takes part.</summary>
        public bool Participant { get; set; }

        /// <summary>The bool after the details (false: the encounter is joinable).</summary>
        public bool Unknown6498 { get; set; }
        /// <summary>The u32 after it.</summary>
        public uint Unknown649C { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
            DetailsId = reader.ReadU32();
            Unknown04 = reader.ReadU32();
            ReadEmptyList(reader);
            ReadEmptyList(reader);
            Unknown50 = reader.ReadU32();
            Unknown54 = reader.ReadU32();
            Unknown58 = reader.ReadBool();
            Unknown59 = reader.ReadBool();
            EntrySeconds = reader.ReadU32();
            Unknown60 = reader.ReadU32();
            Objective0 = reader.ReadU32();
            Objective1 = reader.ReadU32();
            Objective2 = reader.ReadU32();
            Objective3 = reader.ReadU32();
            Objective4 = reader.ReadU32();
            Objective5 = reader.ReadU32();
            ObjectiveFlag = reader.ReadBool();
            Reward0 = ReadBundle(reader);
            Reward1 = ReadBundle(reader);
            Reward2 = ReadBundle(reader);
            ReadEmptyList(reader);
            ObjectiveBool0 = reader.ReadBool();
            ObjectiveBool1 = reader.ReadBool();
            ObjectiveBool2 = reader.ReadBool();
            ObjectiveBool3 = reader.ReadBool();
            ObjectiveBool4 = reader.ReadBool();
            Kind = reader.ReadStr();
            AfterKind0 = reader.ReadU32();
            AfterKind1 = reader.ReadBool();
            AfterKind2 = reader.ReadU32();
            AfterKind3 = reader.ReadBool();
            AfterKind4 = reader.ReadBool();
            AfterKind5 = reader.ReadBool();
            Unknown6490 = reader.ReadBool();
            Participant = reader.ReadBool();
            Unknown6498 = reader.ReadBool();
            Unknown649C = reader.ReadU32();
            ReadEmptyList(reader);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
            writer.WriteU32(DetailsId);
            writer.WriteU32(Unknown04);
            writer.WriteU32(0);                          // list (FUN_1432db690)
            writer.WriteU32(0);                          // list (FUN_1432db8f0)
            writer.WriteU32(Unknown50);
            writer.WriteU32(Unknown54);
            writer.WriteBool(Unknown58);
            writer.WriteBool(Unknown59);
            writer.WriteU32(EntrySeconds);
            writer.WriteU32(Unknown60);
            writer.WriteU32(Objective0);
            writer.WriteU32(Objective1);
            writer.WriteU32(Objective2);
            writer.WriteU32(Objective3);
            writer.WriteU32(Objective4);
            writer.WriteU32(Objective5);
            writer.WriteBool(ObjectiveFlag);
            (Reward0 ?? new RewardBundle()).Write(writer);
            (Reward1 ?? new RewardBundle()).Write(writer);
            (Reward2 ?? new RewardBundle()).Write(writer);
            writer.WriteU32(0);                          // objectives
            writer.WriteBool(ObjectiveBool0);
            writer.WriteBool(ObjectiveBool1);
            writer.WriteBool(ObjectiveBool2);
            writer.WriteBool(ObjectiveBool3);
            writer.WriteBool(ObjectiveBool4);
            writer.WriteStr(Kind ?? "");
            writer.WriteU32(AfterKind0);
            writer.WriteBool(AfterKind1);
            writer.WriteU32(AfterKind2);
            writer.WriteBool(AfterKind3);
            writer.WriteBool(AfterKind4);
            writer.WriteBool(AfterKind5);
            writer.WriteBool(Unknown6490);
            writer.WriteBool(Participant);
            writer.WriteBool(Unknown6498);
            writer.WriteU32(Unknown649C);
            writer.WriteU32(0);                          // int list (FUN_143188410)
        }

        private static RewardBundle ReadBundle(GamePacketReader reader)
        {
            var bundle = new RewardBundle();
            bundle.Read(reader);
            return bundle;
        }

        /// <summary>A list the server always sends empty: its element layout is not decoded, so only 0 reads.</summary>
        private static void ReadEmptyList(GamePacketReader reader)
        {
            uint count = reader.ReadU32();
            if (count != 0)
                throw new InvalidDataException($"EncounterDetailsResponse: a list of {count} entries (only empty lists are decoded)");
        }
    }
}
