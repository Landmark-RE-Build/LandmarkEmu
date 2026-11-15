// PlayerUpdate 0x26 sub 0x59 (S→C): AddLightweightNpc, spawns an NPC entity (moved to the new form in rewrite Phase 4 lane
// L10, the per-family recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Spawns an NPC (creature) entity: PlayerUpdate 0x59, the lightweight base alone (client case 0x58 reads only
    /// FUN_142b8cfc0, then FUN_142c43fe0 spawns it) — the same base <see cref="PlayerUpdateAddLightweightProp"/> uses.
    /// <para>
    /// The model: every field is a property, defaulting to what the server sends; UnknownNN where its meaning is not
    /// traced (NN = the field's place in the body, 1 = <see cref="Guid"/>). The character model info's customisation
    /// list, the attachment block, the u32 lists and the effect tags are always empty here: their element layouts are
    /// not modelled, so <see cref="Read"/> refuses a non-empty one (InvalidDataException) instead of misreading the rest.
    /// </para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.AddLightweightNpc, Direction.ToClient)]
    public class PlayerUpdateAddLightweightNpc : ZoneMessage
    {
        public static readonly (double X, double Y, double Z) ZoneOrigin = (25584000d, 20000d, 25564500d);

        public ulong Guid { get; set; }
        public uint TransientId { get; set; }
        /// <summary>The name looked up through a string key ("" = none).</summary>
        public string NameKey { get; set; } = "";
        /// <summary>The literal name.</summary>
        public string Name { get; set; } = "";
        /// <summary>The name text id (used when both strings are empty).</summary>
        public uint NameId { get; set; }
        public uint Unknown06 { get; set; }
        public byte Unknown07 { get; set; }
        /// <summary>Models.txt id (2 = Freeport stone-circle campfire).</summary>
        public uint ModelId { get; set; }
        public Vector4 Scale { get; set; } = new(1f, 1f, 1f, 1f);
        public string TextureAlias { get; set; } = "";
        public string TintAlias { get; set; } = "";
        public string Unknown12 { get; set; } = "";
        public uint Unknown13 { get; set; }
        public uint Unknown14 { get; set; }
        public Vector4 Position { get; set; }
        public Vector4 Rotation { get; set; } = new(0f, 0f, 0f, 1f);
        public Vector4 Unknown17 { get; set; }
        public uint Unknown18 { get; set; }
        public uint Unknown19 { get; set; }
        /// <summary>The character model info's skin.</summary>
        public uint ModelInfoSkin { get; set; }
        /// <summary>The character model info's string.</summary>
        public string ModelInfoString { get; set; } = "";
        /// <summary>The character model info's race.</summary>
        public uint ModelInfoRace { get; set; }
        /// <summary>The character model info's gender.</summary>
        public uint ModelInfoGender { get; set; }
        /// <summary>Spawn flags passed to SpawnProxiedProp.</summary>
        public uint SpawnFlags { get; set; }
        public uint Unknown26 { get; set; }
        public uint Unknown27 { get; set; }
        /// <summary>
        /// Control mode (signed byte, reader +0x19c → entity +0x41a0 via SetupLightweightNpc 142cbaca0). The per-frame
        /// update of a proxied character (vtable +0x4c8, FUN_142e130e0) only follows the server's position updates when
        /// it is non-zero (FUN_142df5160) — remote players are forced to 2. 0 leaves the NPC where it spawned.
        /// </summary>
        public sbyte ControlMode { get; set; }
        public uint Unknown29 { get; set; }
        public bool Unknown30 { get; set; }
        /// <summary>Flag bytes (three).</summary>
        public byte Flag1 { get; set; }
        public byte Flag2 { get; set; }
        public byte Flag3 { get; set; }
        public byte Unknown34 { get; set; }
        public uint Unknown35 { get; set; }
        public ulong Unknown36 { get; set; }
        /// <summary>The zone origin (<see cref="ZoneOrigin"/>).</summary>
        public double OriginX { get; set; } = ZoneOrigin.X;
        public double OriginY { get; set; } = ZoneOrigin.Y;
        public double OriginZ { get; set; } = ZoneOrigin.Z;
        /// <summary>The draw distance (0 = default).</summary>
        public uint DrawDistance { get; set; }
        public uint Unknown43 { get; set; }
        public ulong Unknown44 { get; set; }
        public ulong Unknown45 { get; set; }
        public uint Unknown46 { get; set; }
        public uint Unknown47 { get; set; }
        public uint Unknown49 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            TransientId = reader.ReadUInt2BitLength();
            NameKey = reader.ReadStr();
            Name = reader.ReadStr();
            NameId = reader.ReadU32();
            Unknown06 = reader.ReadU32();
            Unknown07 = reader.ReadU8();
            ModelId = reader.ReadU32();
            Scale = ReadVector4(reader);
            TextureAlias = reader.ReadStr();
            TintAlias = reader.ReadStr();
            Unknown12 = reader.ReadStr();
            Unknown13 = reader.ReadU32();
            Unknown14 = reader.ReadU32();
            Position = ReadVector4(reader);
            Rotation = ReadVector4(reader);
            Unknown17 = ReadVector4(reader);
            Unknown18 = reader.ReadU32();
            Unknown19 = reader.ReadU32();
            Empty(reader.ReadU32(), "the character model info's customisation list");
            ModelInfoSkin = reader.ReadU32();
            ModelInfoString = reader.ReadStr();
            ModelInfoRace = reader.ReadU32();
            ModelInfoGender = reader.ReadU32();
            SpawnFlags = reader.ReadU32();
            Unknown26 = reader.ReadU32();
            Unknown27 = reader.ReadU32();
            ControlMode = (sbyte)reader.ReadU8();
            Unknown29 = reader.ReadU32();
            Unknown30 = reader.ReadBool();
            Flag1 = reader.ReadU8();
            Flag2 = reader.ReadU8();
            Flag3 = reader.ReadU8();
            Unknown34 = reader.ReadU8();
            Unknown35 = reader.ReadU32();
            Unknown36 = reader.ReadU64();
            Empty(reader.ReadU64(), "the attachment block");
            OriginX = reader.ReadF64();
            OriginY = reader.ReadF64();
            OriginZ = reader.ReadF64();
            DrawDistance = reader.ReadU32();
            Empty(reader.ReadU32(), "the u32 list");
            Unknown43 = reader.ReadU32();
            Unknown44 = reader.ReadU64();
            Unknown45 = reader.ReadU64();
            Unknown46 = reader.ReadU32();
            Unknown47 = reader.ReadU32();
            Empty(reader.ReadU8(), "the effect tags");
            Unknown49 = reader.ReadU32();
            Empty(reader.ReadU32(), "the last list");
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteUIntWith2BitLength((int)TransientId);
            writer.WriteStr(NameKey);
            writer.WriteStr(Name);
            writer.WriteU32(NameId);
            writer.WriteU32(Unknown06);
            writer.WriteU8(Unknown07);
            writer.WriteU32(ModelId);
            writer.Write(Scale);
            writer.WriteStr(TextureAlias);
            writer.WriteStr(TintAlias);
            writer.WriteStr(Unknown12);
            writer.WriteU32(Unknown13);
            writer.WriteU32(Unknown14);
            writer.Write(Position);
            writer.Write(Rotation);
            writer.Write(Unknown17);
            writer.WriteU32(Unknown18);
            writer.WriteU32(Unknown19);
            writer.WriteU32(0);                 // character model info: customisations, skin, string, race, gender
            writer.WriteU32(ModelInfoSkin);
            writer.WriteStr(ModelInfoString);
            writer.WriteU32(ModelInfoRace);
            writer.WriteU32(ModelInfoGender);
            writer.WriteU32(SpawnFlags);
            writer.WriteU32(Unknown26);
            writer.WriteU32(Unknown27);
            writer.WriteU8((byte)ControlMode);
            writer.WriteU32(Unknown29);
            writer.WriteBool(Unknown30);
            writer.WriteU8(Flag1);
            writer.WriteU8(Flag2);
            writer.WriteU8(Flag3);
            writer.WriteU8(Unknown34);
            writer.WriteU32(Unknown35);
            writer.WriteU64(Unknown36);
            writer.WriteU64(0);                 // attachment block: 0 = none
            writer.WriteF64(OriginX);
            writer.WriteF64(OriginY);
            writer.WriteF64(OriginZ);
            writer.WriteU32(DrawDistance);
            writer.WriteU32(0);                 // u32 list
            writer.WriteU32(Unknown43);
            writer.WriteU64(Unknown44);
            writer.WriteU64(Unknown45);
            writer.WriteU32(Unknown46);
            writer.WriteU32(Unknown47);
            writer.WriteU8(0);                  // effect tags
            writer.WriteU32(Unknown49);
            writer.WriteU32(0);                 // list
        }

        private static Vector4 ReadVector4(GamePacketReader reader)
            => new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());

        /// <summary>
        /// A list or block this model keeps empty: a non-empty one is refused (its layout is not modelled).
        /// </summary>
        private static void Empty(ulong count, string what)
        {
            if (count != 0)
                throw new InvalidDataException($"AddLightweightNpc: {what} has {count} entries; its layout is not modelled.");
        }
    }
}
