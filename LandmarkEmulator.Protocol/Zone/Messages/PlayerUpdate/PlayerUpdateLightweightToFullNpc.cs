// PlayerUpdate 0x26 sub 0x5C (S→C): LightweightToFullNpc, a creature's full data (moved to the new form in rewrite Phase 4
// lane L10, the per-family recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdatePacketLightweightToFullNpc (0x26 sub 0x5C; 0.589 reader FUN_142b8f230, 0.695 FUN_142c4c3d0 "equal after
    /// the header", coverage-695.md): the answer to FullCharacterDataRequest 0x26/0x5E for a creature the client was shown
    /// as a lightweight NPC. The handler (FUN_142c45940) finds the entity by transient id, takes its attachments when the
    /// list isn't empty, and applies the rest (FUN_142cb9f50 — most fields only when non-zero; +0x250 / +0x258 only when
    /// they differ from "unset"), then clears the entity's lightweight flag (+0xcb4).
    /// <para>
    /// Layout (offsets in the client's packet object): 2-bit-length uint transient id (+0x18); u32 +0x1c, +0x20, +0x24;
    /// list CharacterAttachmentData (+0x28); string +0x48, +0x60, +0x78; u32 +0x90, +0x94, +0x98; 3 × u32 (+0x9c);
    /// 3 × u32 (+0xa8); u32 +0xb4, +0xb8, +0xbc (a text id: name), +0xc0; {u32, string, string, u32, string} (+0xe8,
    /// FUN_142b84f30); 4 × u32 (+0xd0); u32 +0xe0, +0xe4; u64 +0x140; u32 +0x148; Target (+0x150: u8 kind, 0 = none,
    /// FUN_142b69f30); list (+0x168, FUN_142ba3490); u32 +0x208, +0x20c; 4 × u32 (+0x210); 9 × u32 (+0x220..+0x240);
    /// u8 +0x244, u8 +0x248; u32 +0x24c, +0x250, +0x254; list (+0x2c8, FUN_142ba3250); u64 +0x258; u32 +0x260; list
    /// (+0x298, FUN_142ba5eb0); byte array (+0x2e0, FUN_142cb1fb0); u32 +0x264, +0x268, +0x26c, +0x270; list (+0x278,
    /// FUN_142b9b0b0). Nothing follows (the dispatcher checks the packet was read exactly).
    /// </para>
    /// <para>
    /// Every field carries the client's own default (its constructor FUN_142bcdf40): 0, except +0xb8 = 100, +0x248 = 2,
    /// +0x250 / +0x254 = 0xFFFFFFFF (DAT_14511a190 (0.589; 0.695 DAT_1451f31c8), "unset"), +0x26c / +0x270 = -1.0. So
    /// the creature keeps the model,
    /// name and position its lightweight spawn gave it. What live put in the other fields for creatures is not known
    /// (no capture; L85).
    /// </para>
    /// <para>
    /// +0x90 is the creature's disposition (<see cref="NpcDisposition"/>; trace/0695/full-npc-695.md): the 0.695 apply
    /// FUN_142d532f0 copies it unconditionally into entity +0x147c, which the client's hostility test FUN_142ea9630 and the
    /// nameplate HighlightMode (FUN_143201830) read. The entity constructor (FUN_142e88840) starts every character at 2
    /// (friendly), so sending 0 here is what turns a creature red; leaving it 0 for every creature is what made allies and
    /// neutrals show enemy nameplates (OPEN-LEADS L98). The handler drops a second copy once the entity is full (+0xcb4 is
    /// cleared), so a later change of side goes through <see cref="PlayerUpdateSetDisposition"/> instead.
    /// </para>
    /// <para>
    /// The model: every field is a property named by its packet-object offset (UnknownNN where its meaning is not traced),
    /// defaulting to what the server sends. The lists (+0x28, +0x168, +0x2c8, +0x298, +0x278), the byte array (+0x2e0) and
    /// the Target (+0x150) are always empty here: their element layouts are not modelled, so <see cref="Read"/> refuses a
    /// non-empty one (InvalidDataException) instead of misreading the rest.
    /// </para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.LightweightToFullNpc, Direction.ToClient)]
    public class PlayerUpdateLightweightToFullNpc : ZoneMessage
    {
        /// <summary>+0x18: the creature's transient id (2-bit-length uint).</summary>
        public uint TransientId { get; set; }
        /// <summary>
        /// +0x1c / +0x20 / +0x24: chat-bubble colours. The 0.695 apply FUN_142d532f0 copies them unconditionally over
        /// the ProxiedCharacter defaults (FUN_142e88840: 0xFFFFFF, 0xD4E2F0, 1), so those defaults are sent, not 0
        /// (trace/0695/agent-leads2-a.md L85) [P].
        /// </summary>
        public uint Unknown1C { get; set; } = 0xFFFFFFu;
        public uint Unknown20 { get; set; } = 0xD4E2F0u;
        public uint Unknown24 { get; set; } = 1u;
        public string Unknown48 { get; set; } = "";
        public string Unknown60 { get; set; } = "";
        public string Unknown78 { get; set; } = "";
        /// <summary>
        /// +0x90 → entity +0x147c: 0 hostile (red, the default for wild creatures and Enemy story creatures), 1
        /// neutral, 2 friendly (ally). See <see cref="NpcDisposition"/>.
        /// </summary>
        public NpcDisposition Disposition { get; set; } = NpcDisposition.Hostile;
        public uint Unknown94 { get; set; }
        public uint Unknown98 { get; set; }
        /// <summary>+0x9c: three u32.</summary>
        public uint Unknown9C { get; set; }
        public uint UnknownA0 { get; set; }
        public uint UnknownA4 { get; set; }
        /// <summary>+0xa8: three u32.</summary>
        public uint UnknownA8 { get; set; }
        public uint UnknownAC { get; set; }
        public uint UnknownB0 { get; set; }
        /// <summary>+0xb4 → +0x740 "Expected speed": the default 8.0 (L85).</summary>
        public float ExpectedSpeed { get; set; } = 8f;
        /// <summary>+0xb8 (default 100).</summary>
        public uint UnknownB8 { get; set; } = 100u;
        /// <summary>+0xbc: the name text id (0 = keep).</summary>
        public uint NameId { get; set; }
        public uint UnknownC0 { get; set; }
        /// <summary>+0xe8 (FUN_142b84f30): u32, string, string, u32, string.</summary>
        public uint UnknownE8 { get; set; }
        public string UnknownE8String1 { get; set; } = "";
        public string UnknownE8String2 { get; set; } = "";
        public uint UnknownE8Value2 { get; set; }
        public string UnknownE8String3 { get; set; } = "";
        /// <summary>+0xd0: four u32.</summary>
        public uint UnknownD0 { get; set; }
        public uint UnknownD4 { get; set; }
        public uint UnknownD8 { get; set; }
        public uint UnknownDC { get; set; }
        public uint UnknownE0 { get; set; }
        public uint UnknownE4 { get; set; }
        public ulong Unknown140 { get; set; }
        public uint Unknown148 { get; set; }
        public uint Unknown208 { get; set; }
        public uint Unknown20C { get; set; }
        /// <summary>+0x210: four u32.</summary>
        public uint Unknown210 { get; set; }
        public uint Unknown214 { get; set; }
        public uint Unknown218 { get; set; }
        public uint Unknown21C { get; set; }
        /// <summary>+0x220 .. +0x240: nine u32.</summary>
        public uint Unknown220 { get; set; }
        public uint Unknown224 { get; set; }
        public uint Unknown228 { get; set; }
        public uint Unknown22C { get; set; }
        public uint Unknown230 { get; set; }
        public uint Unknown234 { get; set; }
        public uint Unknown238 { get; set; }
        public uint Unknown23C { get; set; }
        public uint Unknown240 { get; set; }
        public byte Unknown244 { get; set; }
        /// <summary>+0x248 (default 2).</summary>
        public byte Unknown248 { get; set; } = 2;
        public uint Unknown24C { get; set; }
        /// <summary>
        /// +0x250 / +0x254: "unset" (0xFFFFFFFF, DAT_1451f31c8): applied only when they differ from it.
        /// </summary>
        public uint Unknown250 { get; set; } = uint.MaxValue;
        public uint Unknown254 { get; set; } = uint.MaxValue;
        /// <summary>+0x258: a guid (0 = none).</summary>
        public ulong Unknown258 { get; set; }
        public uint Unknown260 { get; set; }
        public uint Unknown264 { get; set; }
        public uint Unknown268 { get; set; }
        /// <summary>+0x26c / +0x270 (default -1.0).</summary>
        public float Unknown26C { get; set; } = -1f;
        public float Unknown270 { get; set; } = -1f;

        public override void Read(GamePacketReader reader)
        {
            TransientId = reader.ReadUInt2BitLength();
            Unknown1C = reader.ReadU32();
            Unknown20 = reader.ReadU32();
            Unknown24 = reader.ReadU32();
            Empty(reader.ReadU32(), "+0x28 attachment list");
            Unknown48 = reader.ReadStr();
            Unknown60 = reader.ReadStr();
            Unknown78 = reader.ReadStr();
            Disposition = (NpcDisposition)reader.ReadU32();
            Unknown94 = reader.ReadU32();
            Unknown98 = reader.ReadU32();
            Unknown9C = reader.ReadU32();
            UnknownA0 = reader.ReadU32();
            UnknownA4 = reader.ReadU32();
            UnknownA8 = reader.ReadU32();
            UnknownAC = reader.ReadU32();
            UnknownB0 = reader.ReadU32();
            ExpectedSpeed = reader.ReadF32();
            UnknownB8 = reader.ReadU32();
            NameId = reader.ReadU32();
            UnknownC0 = reader.ReadU32();
            UnknownE8 = reader.ReadU32();
            UnknownE8String1 = reader.ReadStr();
            UnknownE8String2 = reader.ReadStr();
            UnknownE8Value2 = reader.ReadU32();
            UnknownE8String3 = reader.ReadStr();
            UnknownD0 = reader.ReadU32();
            UnknownD4 = reader.ReadU32();
            UnknownD8 = reader.ReadU32();
            UnknownDC = reader.ReadU32();
            UnknownE0 = reader.ReadU32();
            UnknownE4 = reader.ReadU32();
            Unknown140 = reader.ReadU64();
            Unknown148 = reader.ReadU32();
            Empty(reader.ReadU8(), "+0x150 Target (kind 0 = none)");
            Empty(reader.ReadU32(), "+0x168 list");
            Unknown208 = reader.ReadU32();
            Unknown20C = reader.ReadU32();
            Unknown210 = reader.ReadU32();
            Unknown214 = reader.ReadU32();
            Unknown218 = reader.ReadU32();
            Unknown21C = reader.ReadU32();
            Unknown220 = reader.ReadU32();
            Unknown224 = reader.ReadU32();
            Unknown228 = reader.ReadU32();
            Unknown22C = reader.ReadU32();
            Unknown230 = reader.ReadU32();
            Unknown234 = reader.ReadU32();
            Unknown238 = reader.ReadU32();
            Unknown23C = reader.ReadU32();
            Unknown240 = reader.ReadU32();
            Unknown244 = reader.ReadU8();
            Unknown248 = reader.ReadU8();
            Unknown24C = reader.ReadU32();
            Unknown250 = reader.ReadU32();
            Unknown254 = reader.ReadU32();
            Empty(reader.ReadU32(), "+0x2c8 list");
            Unknown258 = reader.ReadU64();
            Unknown260 = reader.ReadU32();
            Empty(reader.ReadU32(), "+0x298 list");
            Empty(reader.ReadU32(), "+0x2e0 byte array");
            Unknown264 = reader.ReadU32();
            Unknown268 = reader.ReadU32();
            Unknown26C = reader.ReadF32();
            Unknown270 = reader.ReadF32();
            Empty(reader.ReadU32(), "+0x278 list");
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteUIntWith2BitLength((int)TransientId);
            writer.WriteU32(Unknown1C);
            writer.WriteU32(Unknown20);
            writer.WriteU32(Unknown24);
            writer.WriteU32(0);                 // attachments (none: the client keeps the spawn's look)
            writer.WriteStr(Unknown48);
            writer.WriteStr(Unknown60);
            writer.WriteStr(Unknown78);
            writer.WriteU32((uint)Disposition);
            writer.WriteU32(Unknown94);
            writer.WriteU32(Unknown98);
            writer.WriteU32(Unknown9C);
            writer.WriteU32(UnknownA0);
            writer.WriteU32(UnknownA4);
            writer.WriteU32(UnknownA8);
            writer.WriteU32(UnknownAC);
            writer.WriteU32(UnknownB0);
            writer.WriteF32(ExpectedSpeed);
            writer.WriteU32(UnknownB8);
            writer.WriteU32(NameId);
            writer.WriteU32(UnknownC0);
            writer.WriteU32(UnknownE8);
            writer.WriteStr(UnknownE8String1);
            writer.WriteStr(UnknownE8String2);
            writer.WriteU32(UnknownE8Value2);
            writer.WriteStr(UnknownE8String3);
            writer.WriteU32(UnknownD0);
            writer.WriteU32(UnknownD4);
            writer.WriteU32(UnknownD8);
            writer.WriteU32(UnknownDC);
            writer.WriteU32(UnknownE0);
            writer.WriteU32(UnknownE4);
            writer.WriteU64(Unknown140);
            writer.WriteU32(Unknown148);
            writer.WriteU8(0);                  // Target: none
            writer.WriteU32(0);                 // list +0x168
            writer.WriteU32(Unknown208);
            writer.WriteU32(Unknown20C);
            writer.WriteU32(Unknown210);
            writer.WriteU32(Unknown214);
            writer.WriteU32(Unknown218);
            writer.WriteU32(Unknown21C);
            writer.WriteU32(Unknown220);
            writer.WriteU32(Unknown224);
            writer.WriteU32(Unknown228);
            writer.WriteU32(Unknown22C);
            writer.WriteU32(Unknown230);
            writer.WriteU32(Unknown234);
            writer.WriteU32(Unknown238);
            writer.WriteU32(Unknown23C);
            writer.WriteU32(Unknown240);
            writer.WriteU8(Unknown244);
            writer.WriteU8(Unknown248);
            writer.WriteU32(Unknown24C);
            writer.WriteU32(Unknown250);
            writer.WriteU32(Unknown254);
            writer.WriteU32(0);                 // list +0x2c8
            writer.WriteU64(Unknown258);
            writer.WriteU32(Unknown260);
            writer.WriteU32(0);                 // list +0x298
            writer.WriteU32(0);                 // byte array +0x2e0
            writer.WriteU32(Unknown264);
            writer.WriteU32(Unknown268);
            writer.WriteF32(Unknown26C);
            writer.WriteF32(Unknown270);
            writer.WriteU32(0);                 // list +0x278
        }

        /// <summary>
        /// A list, array or Target this model keeps empty: a non-empty one is refused (its layout is not modelled).
        /// </summary>
        private static void Empty(uint count, string what)
        {
            if (count != 0)
                throw new InvalidDataException($"LightweightToFullNpc: {what} has {count} entries; its layout is not modelled.");
        }
    }
}
