// InstancedGame 0x10D sub 0x18 (C→S, 0.695 only): a rule check box of the game settings (rewrite Phase 4 lane L6; read
// by hand in Game/Games/InstancedGames.Rework.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameAddOrRemoveRuleRequestPacket, 0x10D sub 0x18 (0.695 only), C→S [P] (FUN_1434f4d60, writer
    /// FUN_1434da290 → FUN_1434d5e90). Layout: <c>{u64 game (manager +0x30), u32 rule type (the check box's
    /// ValueIdentifier = IgRuleTypes id), u8 add, u64 the trigger the client holds for that type (0 / invalid when
    /// none)}</c>: switches a player-addable rule on the table. Lenient, as the old code was: a body shorter than 13
    /// bytes is ignored (<see cref="ZoneMessage.Truncated"/>, the whole body in <see cref="Tail"/>); the trigger is read
    /// only when 8 bytes are left (else <see cref="TriggerTruncated"/>, trigger 0).
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.AddOrRemoveRuleRequest, Direction.ToServer)]
    public sealed class InstancedGameAddOrRemoveRuleRequest : ZoneMessage
    {
        public ulong Game { get; set; }
        public uint RuleType { get; set; }
        /// <summary>The u8 as sent: not 0 = add the rule.</summary>
        public byte AddFlag { get; set; }
        public bool Add => AddFlag != 0;
        public ulong Trigger { get; set; }
        /// <summary>True when the body ended before the trigger.</summary>
        public bool TriggerTruncated { get; set; }
        /// <summary>Bytes after the fields, or the whole body when it is shorter than 13 (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 13)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Game = reader.ReadU64();
            RuleType = reader.ReadU32();
            AddFlag = reader.ReadU8();
            TriggerTruncated = !reader.TryReadU64(out ulong trigger);
            Trigger = trigger;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Game);
                writer.WriteU32(RuleType);
                writer.WriteU8(AddFlag);
                if (!TriggerTruncated)
                    writer.WriteU64(Trigger);
            }
            writer.WriteBytes(Tail);
        }
    }
}
