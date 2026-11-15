// PlayerUpdate 0x26 sub 0x5B (S→C): LightweightToFullPc, another player made a full character (rewrite step W3.3: the
// new form, read as well as written, its movement block through the movement frame codec, Protocol/Movement; a legacy
// write-only model before).
using LandmarkEmulator.Protocol.Movement;
using LandmarkEmulator.Shared.Network.Message.Model.Shared;

namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Turns a lightweight character placeholder into a full, visible character.
    /// </summary>
    /// <remarks>
    /// Layout per the 0.589 client (PlayerUpdate case 0x5B). After this packet's own fields the client
    /// reads three more from the same buffer: a movement body, a PlayerUpdateUpdateStat and a
    /// ClientUpdateUpdateCalculatedStats, each with its own opcode header.
    /// The character data blob is found by transient id, so it must match the lightweight spawn.
    /// Fields the server has nothing for are zero and every list empty, which keeps the reply small.
    /// <para>
    /// 0.695 (the PlayerUpdate dispatcher FUN_142cdfa60, case 0x5a) [P]: <c>{bool compressed, u32 length, blob}</c>
    /// (FUN_142c294b0), the movement body (the 0.695 client's reader of Position 0x7F's body: no length in front, its end
    /// comes from its layout, <see cref="MovementFrame.Read"/>), then the nested UpdateStat (FUN_142c2cd60: u16 0x26, u32
    /// sub 0x53, u64, list) and CalculatedStats (u16 0x29, u16 sub 0x2C, u64, list). The blob (reader
    /// FUN_142c21350) is named below by the offsets that reader fills.
    /// </para>
    /// <para>
    /// The model (step W3.3): every blob field the server writes as a constant is a property with that value
    /// (UnknownNN by its offset). The blob is never compressed here, and its lists and byte arrays (+0x20, +0x138, +0x158,
    /// +0x178, +0x168) are always empty: their element layouts are not modelled, so <see cref="Read"/> refuses a
    /// compressed blob, a non-empty list, a blob with bytes left after its fields, nested headers other than the two
    /// above, and a second guid unlike the first (InvalidDataException) instead of misreading them.
    /// </para>
    /// </remarks>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.LightweightToFullPc, Direction.ToClient)]
    public class PlayerUpdateLightweightToFullPc : ZoneMessage
    {
        /// <summary>
        /// Smallest valid movement body: type 1 carries only a 2-bit-length uint. The 6th byte is the movement
        /// version, which must be 1 like the clients' own updates.
        /// </summary>
        public static readonly byte[] EmptyMovement = { 0x01, 0, 0, 0, 0, 1, 0 };

        /// <summary>The nested PlayerUpdate UpdateStat's header: base 0x26, u32 sub 0x53.</summary>
        private static readonly byte[] UpdateStatHeader = { 0x26, 0x00, 0x53, 0x00, 0x00, 0x00 };

        /// <summary>The nested ClientUpdate UpdateCalculatedStats' header: base 0x29, u16 sub 0x2C.</summary>
        private static readonly byte[] CalculatedStatsHeader = { 0x29, 0x00, 0x2C, 0x00 };

        /// <summary>The character, in both nested packets.</summary>
        public ulong Guid { get; set; }
        /// <summary>Blob +0x0: the transient id (2-bit-length uint).</summary>
        public uint TransientId { get; set; }
        public uint ModelId { get; set; }
        /// <summary>Blob +0x40: the character's customization (CharacterCustomizationData).</summary>
        public CharacterModelInfo Model { get; set; } = new();
        public byte[] Movement { get; set; } = EmptyMovement;
        public List<(uint StatId, float Value)> Stats { get; } = new();
        /// <summary>
        /// Character stats for the nested PlayerUpdate UpdateStat: the SEND_TO_REMOTE_CLIENT movement times
        /// (Game.Combat.CharacterStats.ForOthers, L162); the client copies them into this character's animation (vtable +0x588).
        /// Written as <c>u32 count, count × CharacterStat</c> (FUN_142c3cef0 / FUN_142c18c40) [P].
        /// </summary>
        public List<StatData> CharacterStats { get; } = new();
        /// <summary>
        /// Chat bubble foreground, background and size: the 2nd-4th u32 after the transient id (0.695 blob reader
        /// FUN_142c21350 +0x8 / +0xc / +0x10, copied by the case-0x5B handler in FUN_142cdfa60 to the character entity
        /// +0x219c / +0x21a0 / +0x21a4, the fields CommandPacketSetChatBubbleColor sets). Client defaults 0xFFFFFF,
        /// 0xD4E2F0, 1 (FUN_142e88840).
        /// </summary>
        public (uint Foreground, uint Background, uint Size) ChatBubble { get; set; } = (0xFFFFFF, 0xD4E2F0, 1);

        /// <summary>
        /// The title shown with the name, blob +0x118 {u32 id, u32 type, u32 name text} (read by FUN_142c25e20, the same
        /// reader as PlayerUpdate PlayerTitle). The 0.695 case-0x5B handler (PlayerUpdate dispatcher FUN_142cdfa60 case
        /// 0x5a) hands it to FUN_142ec5330 — the PlayerTitle setter, which overwrites entity +0x1434 / +0x143c and rebuilds
        /// the nameplate — unconditionally, so a zero here wiped the title the introduction had just sent (the observer saw
        /// no title while the player's own screen showed it; audit 2026-10-21) [P].
        /// </summary>
        public (uint Id, uint Type, uint NameId) Title { get; set; }

        /// <summary>
        /// Blob +0x174, the first of the three bools: the AFK flag. The same handler passes it to FUN_142ec2c10, which
        /// writes entity +0x2290 (the byte PlayerUpdate AFK sets, case 0x56 → the same setter) unconditionally, so false
        /// here cleared the AFK the introduction had sent (audit 2026-10-21) [P].
        /// </summary>
        public bool Afk { get; set; }

        /// <summary>
        /// Blob u32 just before the title: the temporary appearance (a Models.txt id, 0 = none). The 0.695 case-0x5B
        /// handler (FUN_142cdfa60 case 0x5a) stores a non-zero value in entity +0x24a0 (<c>plVar24[0x494]</c>); once the
        /// character's actor exists FUN_142eb8600 turns it into a PlayerUpdate UpdateTemporaryAppearance and applies it
        /// (FUN_142eca100, ProxiedCharacter::SwitchToTemporaryAppearance) [P]. So a player who meets an admin already
        /// shown as another model (/setmodel, Game.Characters.TemporaryAppearance) sees that model too.
        /// </summary>
        public uint TemporaryAppearance { get; set; }

        /// <summary>
        /// The guild tag under the name, the blob's third string (+0xf8): the case-0x5B handler hands it to FUN_142ec2610
        /// (entity +0x21a8, the nameplate's PlayerNameWithGuildTag line) unconditionally, so it must be the player's
        /// current one ("" = none). Game.Social.GuildTags (OPEN-LEADS L196 OL-1) [P].
        /// </summary>
        public string GuildTag { get; set; } = "";

        /// <summary>Blob u32s the server always sends as 0: +0x4, +0x14, +0x18, +0x110, +0x124 to +0x130, +0x134, +0x150.</summary>
        public uint Unknown04 { get; set; }
        public uint Unknown14 { get; set; }
        public uint Unknown18 { get; set; }
        public uint Unknown110 { get; set; }
        /// <summary>Blob +0xc8 and +0xe0: the first two strings (the server sends "").</summary>
        public string UnknownC8 { get; set; } = "";
        public string UnknownE0 { get; set; } = "";
        public uint Unknown124 { get; set; }
        public uint Unknown128 { get; set; }
        public uint Unknown12C { get; set; }
        public uint Unknown130 { get; set; }
        public uint Unknown134 { get; set; }
        public uint Unknown150 { get; set; }
        /// <summary>Blob +0x175 (→ entity +0xcb7) and +0x176: the second and third bools, kept as the bytes sent (0).</summary>
        public byte Unknown175 { get; set; }
        public byte Unknown176 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            if (reader.ReadBool())
                throw new InvalidDataException("LightweightToFullPc: a compressed character blob is not modelled.");
            var blob = new GamePacketReader(reader.ReadBytes(reader.ReadU32()));
            ReadCharacterData(blob);
            if (blob.BytesRemaining != 0)
                throw new InvalidDataException($"LightweightToFullPc: {blob.BytesRemaining} bytes after the character blob's fields.");

            Movement = MovementFrame.Read(reader).Bytes;

            Expect(reader, UpdateStatHeader, "the nested UpdateStat header");
            Guid = reader.ReadU64();
            List<StatData> characterStats = reader.ReadList(r => { var stat = new StatData(); stat.Read(r); return stat; }, 13);
            CharacterStats.Clear();
            CharacterStats.AddRange(characterStats);

            Expect(reader, CalculatedStatsHeader, "the nested UpdateCalculatedStats header");
            ulong second = reader.ReadU64();
            if (second != Guid)
                throw new InvalidDataException($"LightweightToFullPc: the nested packets name two characters ({Guid:X}, {second:X}).");
            List<(uint, float)> stats = reader.ReadList(r => (r.ReadU32(), r.ReadF32()), 8);
            Stats.Clear();
            Stats.AddRange(stats);
        }

        public override void Write(GamePacketWriter writer)
        {
            var blob = new List<byte>();
            WriteCharacterData(new GamePacketWriter(blob));
            writer.Write(false);                // not compressed
            writer.Write((uint)blob.Count);
            writer.WriteBytes(blob.ToArray());

            writer.WriteBytes(Movement);

            // PlayerUpdateUpdateStat nested in the body: base 0x26, u32 sub 0x53 — the 0.695 reader FUN_142c2cd60 reads the
            // u32 sub; the old one-byte sub left the body 3 bytes short and the client dropped the whole packet, so other
            // players stayed placeholders (trace/0695/audit-wire-a.md M1) [P].
            writer.WriteBytes(UpdateStatHeader);
            writer.Write(Guid);
            writer.Write((uint)CharacterStats.Count);
            foreach (StatData stat in CharacterStats)
                stat.Write(writer);

            // ClientUpdateUpdateCalculatedStats: base 0x29, u16 sub-opcode 0x2C.
            writer.WriteBytes(CalculatedStatsHeader);
            writer.Write(Guid);
            writer.Write((uint)Stats.Count);
            foreach ((uint statId, float value) in Stats)
            {
                writer.Write(statId);
                writer.Write(value);
            }
        }

        private void ReadCharacterData(GamePacketReader reader)
        {
            TransientId = reader.ReadUInt2BitLength();
            Unknown04 = reader.ReadU32();
            ChatBubble = (reader.ReadU32(), reader.ReadU32(), reader.ReadU32());
            Unknown14 = reader.ReadU32();
            Unknown18 = reader.ReadU32();
            Empty(reader.ReadU32(), "+0x20 list");
            var model = new CharacterModelInfo();
            model.Read(reader);
            Model = model;
            Unknown110 = reader.ReadU32();
            UnknownC8 = reader.ReadStr();
            UnknownE0 = reader.ReadStr();
            GuildTag = reader.ReadStr();
            TemporaryAppearance = reader.ReadU32();
            Title = (reader.ReadU32(), reader.ReadU32(), reader.ReadU32());
            Unknown124 = reader.ReadU32();
            Unknown128 = reader.ReadU32();
            Unknown12C = reader.ReadU32();
            Unknown130 = reader.ReadU32();
            Empty(reader.ReadU32(), "+0x138 list");
            Unknown134 = reader.ReadU32();
            Unknown150 = reader.ReadU32();
            Afk = reader.ReadBool();
            Unknown175 = reader.ReadU8();
            Unknown176 = reader.ReadU8();
            Empty(reader.ReadU32(), "+0x158 byte array");
            Empty(reader.ReadU32(), "+0x178 list");
            Empty(reader.ReadU32(), "+0x168 byte array");
        }

        private void WriteCharacterData(GamePacketWriter writer)
        {
            writer.WriteUIntWith2BitLength((int)TransientId);
            writer.Write(Unknown04);
            writer.Write(ChatBubble.Foreground);
            writer.Write(ChatBubble.Background);
            writer.Write(ChatBubble.Size);
            writer.Write(Unknown14);
            writer.Write(Unknown18);
            writer.Write(0u);                   // empty list (+0x20)
            Model.Write(writer);
            writer.Write(Unknown110);
            writer.Write(UnknownC8);
            writer.Write(UnknownE0);
            writer.Write(GuildTag ?? "");       // +0xf8 guild tag (FUN_142ec2610)
            // Temporary appearance model (ProxiedCharacter::SwitchToTemporaryAppearance). Non-zero swaps the character
            // to that bare model and hides its own body: 0 unless an admin's /setmodel is on (TemporaryAppearance).
            writer.Write(TemporaryAppearance);
            writer.Write(Title.Id);             // +0x118 title (FUN_142c25e20), applied by FUN_142ec5330
            writer.Write(Title.Type);
            writer.Write(Title.NameId);
            writer.Write(Unknown124);
            writer.Write(Unknown128);
            writer.Write(Unknown12C);
            writer.Write(Unknown130);
            writer.Write(0u);                   // empty list (+0x138)
            writer.Write(Unknown134);
            writer.Write(Unknown150);
            writer.Write(Afk);                  // +0x174 AFK (FUN_142ec2c10 → entity +0x2290)
            writer.Write(Unknown175);           // +0x175 (→ entity +0xcb7), +0x176
            writer.Write(Unknown176);
            writer.Write(0u);                   // byte array (+0x158)
            writer.Write(0u);                   // empty list (+0x178)
            writer.Write(0u);                   // byte array (+0x168)
        }

        private static void Expect(GamePacketReader reader, byte[] header, string what)
        {
            byte[] read = reader.ReadBytes((uint)header.Length);
            if (!read.AsSpan().SequenceEqual(header))
                throw new InvalidDataException($"LightweightToFullPc: {what} is {BitConverter.ToString(read)}, not {BitConverter.ToString(header)}.");
        }

        private static void Empty(uint count, string what)
        {
            if (count != 0)
                throw new InvalidDataException($"LightweightToFullPc: {what} has {count} entries; its layout is not modelled.");
        }
    }
}
