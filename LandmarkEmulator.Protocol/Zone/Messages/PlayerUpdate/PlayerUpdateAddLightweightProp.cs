// PlayerUpdate 0x26 sub 0x62 (S->C): a prop entity spawns (rewrite Phase 4 lane L11; a legacy-form model on the
// PlayerUpdateAddLightweightPropWire opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Spawns a prop entity (PlayerUpdate 0x62; reader FUN_142b8dc00 = lightweight base FUN_142b8cfc0 + prop part,
    /// handled by BaseClient::HandlePlayerUpdateAddLightweightProp FUN_142c44700 → SpawnProxiedProp).
    /// The client places it at (Position × 10 + Origin) − its zone origin, scaled back by 0.1, so with Origin set to
    /// the zone origin, Position is in the same local frame as the player's own position.
    /// <para>Every field of the packet is a property in wire order (the ones the server always sends as a constant
    /// carry that default), so a read model writes back what it read; the two bools of each spawn animation are the one
    /// exception (sent as 0, not kept).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.AddLightweightProp, Direction.ToClient)]
    public sealed class PlayerUpdateAddLightweightProp : ZoneMessage
    {
        public static readonly (double X, double Y, double Z) ZoneOrigin = (25584000d, 20000d, 25564500d);

        public ulong Guid { get; set; }
        public uint TransientId { get; set; }
        public string Name { get; set; } = "";
        public uint NameId { get; set; }
        /// <summary>
        /// Whether the client draws the name over the entity. The live game showed no labels on props (interactable
        /// ones get a hover outline instead), so it is off by default; <see cref="NameId"/> is still kept for the
        /// placement window and saving.
        /// </summary>
        public bool ShowName { get; set; }

        /// <summary>
        /// Collidable: flag byte 2 (packet +0x299) bit 0x08, applied by SetupLightweightNpc FUN_142d54040 through
        /// SetCollidable FUN_142ec2c20 (entity +0x1459 bit 4), which adds or removes the model's collision body
        /// (FUN_143d0c060) [P]. Sent 0 before 2026-10-17, so a prop whose model loaded after its setup lost its collision:
        /// players fell through the Spire's deck after travel (trace/0695/agent-physics-hooks.md,
        /// agent-prop-collision.md). The model's own .cdt still decides the shape; models without one stay walk-through.
        /// </summary>
        public bool Collidable { get; set; } = true;

        /// <summary>
        /// Control mode (signed byte at packet +0x19c → entity +0x41A0, FUN_142d54040, shared with NPC spawns). The
        /// per-frame update FUN_142eb1950 plays buffered PlayerUpdate position (0x7F) records only when FUN_142e93340
        /// passes, which needs +0x41A0 ≠ 0 [P]; creatures spawn with 2. 0 (default) = a static prop: its position updates
        /// are queued and never played. The moving part of a platform uses 2 (Props.Platforms;
        /// trace/0695/agent-e3-platform.md §2).
        /// </summary>
        public sbyte ControlMode { get; set; }
        /// <summary>
        /// +0x1a0 the entity's profile (ProfileDefinitions; entity +0x1474, FUN_142ec55e0): what TargetIsProfile tests. Trees
        /// carry 200-214 for the axes' target rule (Gathering.SetLife); 0 for every other prop.
        /// </summary>
        public uint Profile { get; set; }

        /// <summary>
        /// The prop's enabled flag: the last byte (packet +0x490) → prop +0x4E9C via FUN_1430abea0 in the spawn handler
        /// FUN_142cde1c0; the client defaults it to 1 (FUN_142c66de0 / FUN_1430a7760) [P]. Only the movers read it: the
        /// Translocation Pad's enter (FUN_1436db8b0) and the flinger (FUN_1436d9c90) return at once when it is 0 — sent as
        /// 0 until 2026-10-18, so no pad or flinger ever fired (round 91; trace/0695/agent-movers-trigger.md). Placed props
        /// send their on / off state (PlacedProp.Disabled).
        /// </summary>
        public bool Enabled { get; set; } = true;
        /// <summary>Models.txt id (2 = Freeport stone-circle campfire).</summary>
        public uint ModelId { get; set; }
        public Vector4 Position { get; set; }
        public Vector4 Rotation { get; set; } = new(0f, 0f, 0f, 1f);
        public Vector4 Scale { get; set; } = new(1f, 1f, 1f, 1f);
        public ulong OwnerGuid { get; set; }
        /// <summary>Tint alias from the prop tint palette (<see cref="Game.Fixtures.Props.SendTintList"/>); empty for none.</summary>
        public string TintAlias { get; set; } = "";
        /// <summary>
        /// The trigger volume (AreaDefinition guid, family 0xEA) this prop stands for; 0 = none. Read at base packet
        /// +0x268 and copied to the prop entity +0x240 (0.695 FUN_142d54040); the Area Tool only opens a prop for box
        /// editing when it is set and the client knows that area (FUN_143739860). Set for Linking Areas made with the
        /// Area Tool (<see cref="Game.Games.AreaDefinitions"/>).
        /// </summary>
        public ulong AreaGuid { get; set; }

        /// <summary>
        /// Base packet +0x260: a static area (GlobalAreas.txt id) the client builds for this prop from its own tables
        /// (AreaProperties / GlobalAreaShapes; 0.695 FUN_142d54040) — the movers' teleporter, flinger, launcher and
        /// platform areas (Props.Movers, trace/0695/movers-695.md §3). 0 = none.
        /// </summary>
        public uint StaticAreaId { get; set; }

        /// <summary>
        /// Base packet +0x270: the group key handed to the static area's properties (the parts of one mover pack share
        /// it; a flinger finds its target by it, FUN_142f85170). 0 = none.
        /// </summary>
        public ulong GroupGuid { get; set; }

        /// <summary>
        /// Base packet +0x280: AnimationSelection ids the client plays on the entity as it is created (0.695 reader
        /// FUN_142c39ea0, records {u32 selection, bool +4, bool +5} by FUN_142c22da0; applied by FUN_142d54040, which
        /// calls AnimationSelectionManager FUN_142dfc010 for each; 0.589 FUN_142cbaca0 has the same loop). The two bools
        /// are sent as 0 (+5 clears entity +0x1461 bit 4, +4 is copied to entity +0xa39; neither is needed here). Used
        /// for the Respawn Point's enabled / disabled look (selections 848 / 849, <see cref="Game.Fixtures.Props"/> RespawnLook).
        /// Null or empty = none (the u32 count 0 the packet always had).
        /// </summary>
        public uint[] SpawnAnimations { get; set; }

        /// <summary>Collidable's bit in the middle flag byte (packet +0x299).</summary>
        private const byte CollidableBit = 0x08;

        // ---- the fields the server sends as constants, in wire order ---------------------------------------------------

        /// <summary>Name looked up through a string key [?]; sent empty</summary>
        public string NameKey { get; set; } = "";
        /// <summary>[?]; sent 0</summary>
        public uint Unknown1 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public byte Unknown2 { get; set; }
        /// <summary>Texture alias [?]; sent empty</summary>
        public string TextureAlias { get; set; } = "";
        /// <summary>[?]; sent empty</summary>
        public string Unknown3 { get; set; } = "";
        /// <summary>[?]; sent 0</summary>
        public uint Unknown4 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown5 { get; set; }
        /// <summary>A vector after the rotation [?]; sent (0, 0, 0, 0)</summary>
        public Vector4 Unknown6 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown7 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown8 { get; set; }
        /// <summary>Character model info: customisations [?: a count]; sent 0</summary>
        public uint Customisations { get; set; }
        /// <summary>Character model info: skin; sent 0</summary>
        public uint Skin { get; set; }
        /// <summary>Character model info: a string [?]; sent empty</summary>
        public string ModelString { get; set; } = "";
        /// <summary>Character model info: race; sent 0</summary>
        public uint Race { get; set; }
        /// <summary>Character model info: gender; sent 0</summary>
        public uint Gender { get; set; }
        /// <summary>Spawn flags passed to SpawnProxiedProp; sent 0</summary>
        public uint SpawnFlags { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown9 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown10 { get; set; }
        /// <summary>[?]; sent false</summary>
        public bool Unknown11 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public byte Unknown12 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown13 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public ulong Unknown14 { get; set; }
        /// <summary>Attachment block: 0 = none [?]</summary>
        public ulong Attachment { get; set; }
        /// <summary>The frame origin (global decimetres) the client adds to Position x 10: the zone origin</summary>
        public double OriginX { get; set; } = ZoneOrigin.X;
        /// <summary>[?]; sent the zone origin's Y</summary>
        public double OriginY { get; set; } = ZoneOrigin.Y;
        /// <summary>[?]; sent the zone origin's Z</summary>
        public double OriginZ { get; set; } = ZoneOrigin.Z;
        /// <summary>Draw distance (0 = default)</summary>
        public uint DrawDistance { get; set; }
        /// <summary>A u32 list's count [?: entries not modelled]; sent 0</summary>
        public uint Unknown15 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown16 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown17 { get; set; }
        /// <summary>Effect tags [?: a count]; sent 0</summary>
        public byte EffectTags { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown18 { get; set; }
        /// <summary>Collision type 1: flags only</summary>
        public byte CollisionType { get; set; } = 1;
        /// <summary>[?]; sent 0</summary>
        public uint Unknown19 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public byte Unknown20 { get; set; }
        /// <summary>The prop part's flags; sent 0</summary>
        public uint PropFlags { get; set; }
        /// <summary>A list's count [?: entries not modelled]; sent 0</summary>
        public uint Unknown21 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public uint Unknown22 { get; set; }
        /// <summary>[?]; sent 0</summary>
        public ulong Unknown23 { get; set; }
        /// <summary>Flag byte +0x298 [?]; sent 0.</summary>
        public byte FlagByte0 { get; set; }
        /// <summary>Flag byte +0x299 without the collidable bit (<see cref="Collidable"/>) [?]; sent 0.</summary>
        public byte FlagByte1 { get; set; }
        /// <summary>Flag byte +0x29a [?]; sent 0.</summary>
        public byte FlagByte2 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            TransientId = reader.ReadUInt2BitLength();
            NameKey = reader.ReadStr();
            Name = reader.ReadStr();
            uint nameText = reader.ReadU32();
            ShowName = nameText != 0;
            NameId = nameText;
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU8();
            ModelId = reader.ReadU32();
            Scale = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            TextureAlias = reader.ReadStr();
            TintAlias = reader.ReadStr();
            Unknown3 = reader.ReadStr();
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadU32();
            Position = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Rotation = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Unknown6 = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadU32();
            Customisations = reader.ReadU32();
            Skin = reader.ReadU32();
            ModelString = reader.ReadStr();
            Race = reader.ReadU32();
            Gender = reader.ReadU32();
            SpawnFlags = reader.ReadU32();
            Unknown9 = reader.ReadU32();
            Unknown10 = reader.ReadU32();
            ControlMode = (sbyte)reader.ReadU8();
            Profile = reader.ReadU32();
            Unknown11 = reader.ReadBool();
            FlagByte0 = reader.ReadU8();
            byte flags = reader.ReadU8();
            Collidable = (flags & CollidableBit) != 0;
            FlagByte1 = (byte)(flags & ~CollidableBit);
            FlagByte2 = reader.ReadU8();
            Unknown12 = reader.ReadU8();
            Unknown13 = reader.ReadU32();
            Unknown14 = reader.ReadU64();
            Attachment = reader.ReadU64();
            OriginX = reader.ReadF64();
            OriginY = reader.ReadF64();
            OriginZ = reader.ReadF64();
            DrawDistance = reader.ReadU32();
            Unknown15 = reader.ReadU32();
            StaticAreaId = reader.ReadU32();
            AreaGuid = reader.ReadU64();
            GroupGuid = reader.ReadU64();
            Unknown16 = reader.ReadU32();
            Unknown17 = reader.ReadU32();
            EffectTags = reader.ReadU8();
            Unknown18 = reader.ReadU32();
            // +0x280 spawn animations: {u32 selection, bool +4, bool +5} each; the two bools are not kept (sent as 0).
            SpawnAnimations = reader.ReadList(r =>
            {
                uint selection = r.ReadU32();
                r.ReadU8();
                r.ReadU8();
                return selection;
            }, 6).ToArray();
            OwnerGuid = reader.ReadU64();
            CollisionType = reader.ReadU8();
            Unknown19 = reader.ReadU32();
            Unknown20 = reader.ReadU8();
            PropFlags = reader.ReadU32();
            Unknown21 = reader.ReadU32();
            Unknown22 = reader.ReadU32();
            Unknown23 = reader.ReadU64();
            Enabled = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteUIntWith2BitLength((int)TransientId);
            writer.WriteStr(NameKey);
            writer.WriteStr(Name);
            writer.WriteU32(ShowName ? NameId : 0u);   // name text id: NameId when ShowName, else 0 (used when both strings are empty; 0 = no label)
            writer.WriteU32(Unknown1);
            writer.WriteU8(Unknown2);
            writer.WriteU32(ModelId);
            writer.Write(Scale);
            writer.WriteStr(TextureAlias);
            writer.WriteStr(TintAlias);
            writer.WriteStr(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.Write(Position);
            writer.Write(Rotation);
            writer.Write(Unknown6);
            writer.WriteU32(Unknown7);
            writer.WriteU32(Unknown8);
            writer.WriteU32(Customisations);
            writer.WriteU32(Skin);
            writer.WriteStr(ModelString);
            writer.WriteU32(Race);
            writer.WriteU32(Gender);
            writer.WriteU32(SpawnFlags);
            writer.WriteU32(Unknown9);
            writer.WriteU32(Unknown10);
            writer.WriteU8((byte)ControlMode);
            writer.WriteU32(Profile);
            writer.WriteBool(Unknown11);
            // flag bytes +0x298..+0x29a (Collidable is bit 0x08 of the middle one)
            writer.WriteU8(FlagByte0);
            writer.WriteU8((byte)(FlagByte1 | (Collidable ? CollidableBit : 0)));
            writer.WriteU8(FlagByte2);
            writer.WriteU8(Unknown12);
            writer.WriteU32(Unknown13);
            writer.WriteU64(Unknown14);
            writer.WriteU64(Attachment);
            writer.WriteF64(OriginX);
            writer.WriteF64(OriginY);
            writer.WriteF64(OriginZ);
            writer.WriteU32(DrawDistance);
            writer.WriteU32(Unknown15);
            writer.WriteU32(StaticAreaId);
            writer.WriteU64(AreaGuid);
            writer.WriteU64(GroupGuid);
            writer.WriteU32(Unknown16);
            writer.WriteU32(Unknown17);
            writer.WriteU8(EffectTags);
            writer.WriteU32(Unknown18);
            // +0x280 spawn animations (see SpawnAnimations).
            uint[] animations = SpawnAnimations ?? Array.Empty<uint>();
            writer.WriteU32((uint)animations.Length);
            foreach (uint selection in animations)
            {
                writer.WriteU32(selection);
                writer.WriteU8(0);
                writer.WriteU8(0);
            }
            writer.WriteU64(OwnerGuid);
            writer.WriteU8(CollisionType);
            writer.WriteU32(Unknown19);
            writer.WriteU8(Unknown20);
            writer.WriteU32(PropFlags);
            writer.WriteU32(Unknown21);
            writer.WriteU32(Unknown22);
            writer.WriteU64(Unknown23);
            writer.WriteBool(Enabled);
        }
    }
}
