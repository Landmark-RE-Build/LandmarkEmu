// Ability 0x27 sub 0x1D (C→S): the landing after an ability (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AbilityLanding (Abilities 0x27, sub 0x1D; C→S on the Zone channel): sent by FUN_143322830 when the character lands
    /// after an ability that set its landing flag (+0x4c38) and timer (+0x4c3c): {u64, u64} (header + u64 +0x18, u64
    /// +0x20; ctor part_0098 ~32791; trace/0695/agent-leads2-d1.md L7). No live reply is known; read and logged.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.AbilityLanding, Direction.ToServer)]
    public sealed class AbilityLanding : ZoneMessage
    {
        public ulong First { get; set; }
        public ulong Second { get; set; }

        /// <summary>How many of the two u64 the body held (Write gives back exactly those).</summary>
        private int fieldsRead = 2;

        /// <summary>Lenient, as the server always read it: a missing u64 reads as 0 and sets <see cref="ZoneMessage.Truncated"/>.</summary>
        public override void Read(GamePacketReader reader)
        {
            fieldsRead = 0;
            if (reader.TryReadU64(out ulong first))
                fieldsRead++;
            First = first;
            if (fieldsRead == 1 && reader.TryReadU64(out ulong second))
            {
                fieldsRead++;
                Second = second;
            }
            Truncated = fieldsRead < 2;
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated || fieldsRead >= 1)
                writer.WriteU64(First);
            if (!Truncated || fieldsRead >= 2)
                writer.WriteU64(Second);
        }
    }
}
