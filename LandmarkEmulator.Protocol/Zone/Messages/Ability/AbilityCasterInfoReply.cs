// Ability 0x27 sub 3 (S→C): an ability's caster info (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs
// before, sent as captured bodies by Game/Combat/CasterInfo.cs too).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// An ability's definition for the client (Abilities 0x27, u16 sub 3; reader FUN_142d63690, stored by
    /// FUN_142d7a7d0). The client asks for it (sub 2) when an item with the ability is held. Fields are named after
    /// what the client does with them where that is known; the rest keep their client struct offset.
    /// Captured replies (lightstone 221, 1098) decode exactly with this layout (re/caster_info.py); the server sends its
    /// captured bodies through <see cref="Read"/>, so every byte of the layout is a property here: the slots the
    /// server always wrote as a constant keep that value as their default and their client offset as their name
    /// (<c>B</c> a bool, <c>U</c> a u32; <see cref="Text1"/> / <see cref="Text2"/> two strings, empty from the server).
    /// The keyword map is read with keys 1, 2, … (what the server writes); the executed targeters with no shapes.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CasterInfoReply, Direction.ToClient)]
    public sealed class AbilityCasterInfoReply : ZoneMessage
    {
        public uint AbilityId { get; set; }
        /// <summary>Ability kind hash. 0xDFB05E5F is one the client's cast path accepts (seen in captures).</summary>
        public uint KindHash { get; set; } = 0xDFB05E5F;
        /// <summary>Resource pool the ability costs, and how much (record [2], [3]).</summary>
        public uint CostResource { get; set; } = 2;
        public uint CostAmount { get; set; }
        /// <summary>When set, casting does not require the cost resource pool to be above 0.</summary>
        public bool IgnoreCostPool { get; set; }
        public uint U2c { get; set; }
        public float U70 { get; set; }
        public uint U74 { get; set; }
        public uint U88 { get; set; }
        public uint U30 { get; set; }
        public uint NameId { get; set; }
        /// <summary>Re-check which tool mode the held item puts the player in when this arrives.</summary>
        public bool UpdatesToolMode { get; set; }
        public float MaxRange { get; set; }
        public float MinRange { get; set; }
        public uint U68 { get; set; }
        /// <summary>
        /// Width of the ability's area arc, degrees (record +0x60; the sickle's plant-harvest wedge, FUN_1433abd90 →
        /// reaping SetParam 11 in radians). MinRange/MaxRange are the arc's inner and outer reach.
        /// </summary>
        public float ArcDegrees { get; set; }
        /// <summary>
        /// +0x90 → ability record +0x70: the RequirementExpressions id an entity must pass to be this ability's target (the
        /// logging state's cursor, outline and swing, FUN_143730e50 → FUN_1432f5a00 with the entity as the target). Below
        /// 1 = anything passes, so with 0 an axe locked onto the Spire, props and NPCs; an id not in the table passes
        /// nothing (trace/0695/axe-a-client.md). Axes send 20 "Target is Harvestable Tree" (profiles 200-214,
        /// <see cref="Game.Abilities.TreeTargetRequirement"/>).
        /// </summary>
        public uint U90 { get; set; }
        public bool B94 { get; set; }
        public uint U9c { get; set; }
        public uint U98 { get; set; }
        public uint Ua0 { get; set; }
        public bool Ba4 { get; set; } = true;
        public bool Ba5 { get; set; } = true;
        public float Ua8 { get; set; }
        /// <summary>Animation played when the cast starts (245 = the lightstone's use animation).</summary>
        public uint AnimationId { get; set; }
        public uint Ub0 { get; set; }
        public uint Ub4 { get; set; }
        /// <summary>Seconds the caster is busy after a confirmed cast, then extra recovery (FUN_142f346e0).</summary>
        public float CastTime { get; set; }
        public float RecoveryTime { get; set; }
        public uint DescriptionId { get; set; }
        public bool Bc4 { get; set; }
        public bool Bca { get; set; } = true;
        public uint Ue4 { get; set; } = 1;
        /// <summary>
        /// Charged abilities (kind 0xF7150354): the longest and shortest charge, seconds (reply +0xd0 / +0xd4 → record
        /// +0xb4 / +0xb8; FUN_142d767b0 waits for the shortest, then sends FinishChargedCast when the button is let go).
        /// </summary>
        public float MaxCharge { get; set; }

        /// <summary>
        /// KeywordDefinitions ids shown in the ability's tooltip (reply +0x138 "int map", reader FUN_142c34f90: u32 count,
        /// then u32 key / u32 value pairs; the value lands at node +0, which the tooltip FUN_14376c210 looks up as the
        /// keyword and draws in its UI colour, skipping HIDE_FROM_CLIENT rows) [P]. Keys are 1, 2, … (ours).
        /// OPEN-LEADS L158.
        /// </summary>
        public List<uint> Keywords { get; set; } = new();
        public float MinCharge { get; set; }

        /// <summary>
        /// ClientExecutedEffectData (reply +0xf8, reader FUN_142e04680: u32 count, 14 × u32 each, FUN_142e03a00) [P]: the
        /// client-run movement effects of sprint / jump / glide abilities (Game.Combat.MovementEffects, OPEN-LEADS L160).
        /// </summary>
        public List<ClientExecutedEffect> ExecutedEffects { get; } = new();

        /// <summary>
        /// ClientExecutedTargeterData (reply +0x118 → record +0x100, reader FUN_142e04720, element FUN_142e03c60) [P]: the
        /// targeters the client runs itself from the cast start (FUN_142e0f810 → FUN_142e257b0), e.g. a melee weapon's Sweep
        /// (Game.Combat.WeaponCombat.Targeters, OPEN-LEADS L170).
        /// </summary>
        public List<ClientExecutedTargeter> ExecutedTargeters { get; } = new();

        // ---- the slots the server always wrote as constants (client struct offsets; see the summary) ----
        public string Text1 { get; set; } = "";
        public string Text2 { get; set; } = "";
        public bool Bb8 { get; set; }
        public bool Bb9 { get; set; }
        public bool Bba { get; set; }
        public bool Bbd { get; set; }
        public bool Bc5 { get; set; }
        public bool Bc6 { get; set; }
        public bool Bc9 { get; set; }
        public bool Bcb { get; set; }
        public bool Bcc { get; set; }
        public bool Bce { get; set; }
        public uint Ud8 { get; set; }
        public uint Udc { get; set; }
        public uint Ue0 { get; set; }
        public bool Bbc { get; set; }
        public bool Bc7 { get; set; }
        public bool Bc8 { get; set; }
        public uint Ue8 { get; set; }
        public uint Uec { get; set; }
        public bool Bbb { get; set; }
        public bool Bcd { get; set; }
        public bool Bf0 { get; set; }
        public bool Bf1 { get; set; }
        public bool Bf2 { get; set; }
        public bool Bf3 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            AbilityId = reader.ReadU32();
            KindHash = reader.ReadU32();
            CostResource = reader.ReadU32();
            CostAmount = reader.ReadU32();
            IgnoreCostPool = reader.ReadBool();
            U2c = reader.ReadU32();
            U70 = reader.ReadF32();
            U74 = reader.ReadU32();
            U88 = reader.ReadU32();
            U30 = reader.ReadU32();
            NameId = reader.ReadU32();
            UpdatesToolMode = reader.ReadBool();
            MaxRange = reader.ReadF32();
            MinRange = reader.ReadF32();
            U68 = reader.ReadU32();
            Text1 = reader.ReadStr();
            Text2 = reader.ReadStr();
            ArcDegrees = reader.ReadF32();
            U90 = reader.ReadU32();
            B94 = reader.ReadBool();
            U9c = reader.ReadU32();
            U98 = reader.ReadU32();
            Ua0 = reader.ReadU32();
            Ba4 = reader.ReadBool();
            Ba5 = reader.ReadBool();
            Ua8 = reader.ReadF32();
            AnimationId = reader.ReadU32();
            Ub0 = reader.ReadU32();
            Ub4 = reader.ReadU32();
            Bb8 = reader.ReadBool();
            Bb9 = reader.ReadBool();
            Bba = reader.ReadBool();
            CastTime = reader.ReadF32();
            RecoveryTime = reader.ReadF32();
            Bbd = reader.ReadBool();
            DescriptionId = reader.ReadU32();
            Bc4 = reader.ReadBool();
            ExecutedEffects.Clear();
            for (uint i = 0, n = reader.ReadU32(); i < n; i++)
            {
                var effect = new ClientExecutedEffect();
                effect.Read(reader);
                ExecutedEffects.Add(effect);
            }
            Bc5 = reader.ReadBool();
            Bc6 = reader.ReadBool();
            Bc9 = reader.ReadBool();
            Bca = reader.ReadBool();
            Bcb = reader.ReadBool();
            Bcc = reader.ReadBool();
            Keywords = new List<uint>();
            for (uint i = 0, n = reader.ReadU32(); i < n; i++)
            {
                if (reader.ReadU32() != i + 1)
                    throw new InvalidDataException("caster info keyword keys other than 1, 2, ... are not modelled");
                Keywords.Add(reader.ReadU32());
            }
            Bce = reader.ReadBool();
            MaxCharge = reader.ReadF32();
            MinCharge = reader.ReadF32();
            Ud8 = reader.ReadU32();
            Udc = reader.ReadU32();
            Ue0 = reader.ReadU32();
            Bbc = reader.ReadBool();
            Bc7 = reader.ReadBool();
            Bc8 = reader.ReadBool();
            Ue4 = reader.ReadU32();
            Ue8 = reader.ReadU32();
            Uec = reader.ReadU32();
            Bbb = reader.ReadBool();
            Bcd = reader.ReadBool();
            Bf0 = reader.ReadBool();
            Bf1 = reader.ReadBool();
            Bf2 = reader.ReadBool();
            ExecutedTargeters.Clear();
            for (uint i = 0, n = reader.ReadU32(); i < n; i++)
            {
                var targeter = new ClientExecutedTargeter();
                targeter.Read(reader);
                ExecutedTargeters.Add(targeter);
            }
            Bf3 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(AbilityId);
            writer.WriteU32(KindHash);
            writer.WriteU32(CostResource);
            writer.WriteU32(CostAmount);
            writer.WriteBool(IgnoreCostPool);
            writer.WriteU32(U2c);
            writer.WriteF32(U70);
            writer.WriteU32(U74);
            writer.WriteU32(U88);
            writer.WriteU32(U30);
            writer.WriteU32(NameId);
            writer.WriteBool(UpdatesToolMode);
            writer.WriteF32(MaxRange);
            writer.WriteF32(MinRange);
            writer.WriteU32(U68);
            writer.WriteStr(Text1);
            writer.WriteStr(Text2);
            writer.WriteF32(ArcDegrees);
            writer.WriteU32(U90);
            writer.WriteBool(B94);
            writer.WriteU32(U9c);
            writer.WriteU32(U98);
            writer.WriteU32(Ua0);
            writer.WriteBool(Ba4);
            writer.WriteBool(Ba5);
            writer.WriteF32(Ua8);
            writer.WriteU32(AnimationId);
            writer.WriteU32(Ub0);
            writer.WriteU32(Ub4);
            writer.WriteBool(Bb8);
            writer.WriteBool(Bb9);
            writer.WriteBool(Bba);
            writer.WriteF32(CastTime);
            writer.WriteF32(RecoveryTime);
            writer.WriteBool(Bbd);
            writer.WriteU32(DescriptionId);
            writer.WriteBool(Bc4);
            writer.WriteU32((uint)ExecutedEffects.Count);    // executed effects (+0xf8)
            foreach (ClientExecutedEffect effect in ExecutedEffects)
                effect.Write(writer);
            writer.WriteBool(Bc5);
            writer.WriteBool(Bc6);
            writer.WriteBool(Bc9);
            writer.WriteBool(Bca);
            writer.WriteBool(Bcb);
            writer.WriteBool(Bcc);
            writer.WriteU32((uint)Keywords.Count);    // int map: keyword tags, keys 1, 2, ...
            for (int i = 0; i < Keywords.Count; i++)
            {
                writer.WriteU32((uint)(i + 1));
                writer.WriteU32(Keywords[i]);
            }
            writer.WriteBool(Bce);
            writer.WriteF32(MaxCharge);
            writer.WriteF32(MinCharge);
            writer.WriteU32(Ud8);
            writer.WriteU32(Udc);
            writer.WriteU32(Ue0);
            writer.WriteBool(Bbc);
            writer.WriteBool(Bc7);
            writer.WriteBool(Bc8);
            writer.WriteU32(Ue4);
            writer.WriteU32(Ue8);
            writer.WriteU32(Uec);
            writer.WriteBool(Bbb);
            writer.WriteBool(Bcd);
            writer.WriteBool(Bf0);
            writer.WriteBool(Bf1);
            writer.WriteBool(Bf2);
            writer.WriteU32((uint)ExecutedTargeters.Count);  // executed targeters (+0x118)
            foreach (ClientExecutedTargeter targeter in ExecutedTargeters)
                targeter.Write(writer);
            writer.WriteBool(Bf3);
        }
    }
}
