// UpdatePropInteractionState 0xFD (S→C, no sub): one state of a placed prop's interaction behaviours (Phase 4 lane L3;
// the layout Game/Fixtures/PropAnimations.cs and PropEffects.cs, and the story tools' prop states, wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdatePropInteractionState 0xFD, S→C, no sub (0.695 reader FUN_142b94680, applied by FUN_1430065e0) [P]. Layout:
    /// <c>{u64 prop, u32 behaviour, i32 key, state {u32 value, u32 previous, u64 unknown, u32 n × i32, u32 n × str},
    /// bool unknown}</c>.
    /// <list type="bullet">
    ///   <item><see cref="Behaviour"/>: the client registers 0 simple animation (ClientPropSimpleAnimationStateBehavior),
    ///     1 composite effect (ClientPropInteractableCompEffectStateBehavior), 2 setting (ClientPropSettingBehavior),
    ///     3 Morpheme request, 4 restriction, 5 graphics.</item>
    ///   <item><see cref="Key"/>: the slot in the prop's state table: an animation set (SimpleAnimationSets.txt), an
    ///     effect set (InteractableCompositeEffectSets.txt) or a setting's key hash (Game/Fixtures/PropSettings.KeyHash).</item>
    ///   <item><see cref="Value"/>: the new state: an animation index (FUN_1433c8a90 → FUN_143bad550 animates to it; 0
    ///     open / on, 1 close / off), an effect set's row index (-1 clears), a setting's value (a Logic Filter light is on
    ///     when non-zero: FUN_1430ac970 → FUN_1434777a0 → FUN_1430aa110).</item>
    ///   <item><see cref="Previous"/>: the state before; -1 = new, so an effect starts at once (the animation sender
    ///     writes the index twice).</item>
    ///   <item><see cref="Unknown0"/>: a u64 the server always sends 0 [?].</item>
    ///   <item><see cref="Numbers"/>: i32s; for animations and effects four: [set id, 0, start offset ms, apply a change
    ///     (non-zero needed for a state already shown, FUN_1433c8980)]; none for a setting.</item>
    ///   <item><see cref="Strings"/>: none sent so far [?].</item>
    ///   <item><see cref="Unknown1"/>: a bool the server always sends false [?].</item>
    /// </list>
    /// The client sends the same layout back for a settings change (<see cref="UpdatePropInteractionStateRequest"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.UpdatePropInteractionState, Direction.ToClient)]
    public sealed class UpdatePropInteractionState : ZoneMessage
    {
        /// <summary>The behaviour types the client registers (see the class summary).</summary>
        public const uint SimpleAnimation = 0, CompositeEffect = 1, Setting = 2;

        public ulong Prop { get; set; }
        public uint Behaviour { get; set; }
        public int Key { get; set; }
        public uint Value { get; set; }
        public uint Previous { get; set; } = uint.MaxValue;
        public ulong Unknown0 { get; set; }
        public List<int> Numbers { get; set; } = new();
        public List<string> Strings { get; set; } = new();
        public bool Unknown1 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Behaviour = reader.ReadU32();
            Key = reader.ReadI32();
            Value = reader.ReadU32();
            Previous = reader.ReadU32();
            Unknown0 = reader.ReadU64();
            Numbers = reader.ReadList(r => r.ReadI32(), 4);
            Strings = reader.ReadList(r => r.ReadStr(), 4);
            Unknown1 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteU32(Behaviour);
            writer.WriteI32(Key);
            writer.WriteU32(Value);
            writer.WriteU32(Previous);
            writer.WriteU64(Unknown0);
            writer.WriteList(Numbers, (w, n) => w.WriteI32(n));
            writer.WriteList(Strings, (w, s) => w.WriteStr(s));
            writer.WriteBool(Unknown1);
        }
    }
}
