// Ability 0x27 sub 0x13 (C→S): the default-info request (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Abilities default-info request (C→S, empty). Answered with an empty list.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.DefaultInfoRequest, Direction.ToServer)]
    public sealed class AbilityDefaultInfoRequest : ZoneMessage
    {
        /// <summary>Reads nothing: a body the client sends anyway stays unread (the trailing-bytes warning), as before.</summary>
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}
