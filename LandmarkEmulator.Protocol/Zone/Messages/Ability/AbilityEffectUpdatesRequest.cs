// Ability 0x27 sub 0x16 (C→S): the effect list request of every zone load (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Abilities 0x27 sub 0x16 EffectUpdatesRequest (empty, FUN_142f33950): on every zone load the client clears its
    /// effect list and asks for the player's current effects. The server keeps no lasting effects, so nothing to send.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.EffectUpdatesRequest, Direction.ToServer)]
    public sealed class AbilityEffectUpdatesRequest : ZoneMessage
    {
        /// <summary>Whatever the client sends after the sub (nothing in normal play), never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
