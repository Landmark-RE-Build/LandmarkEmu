// PlayerUpdate 0x26 sub 0x0A (S→C): RemoveTemporaryAppearance, a player's own body again (rewrite Phase 4 lane L10, the
// per-family recipe in docs/packets/recipe.md; written by hand in Game/Characters/TemporaryAppearance.cs before). The
// client's request at the same sub is PlayerUpdateRemoveTemporaryAppearanceRequest.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemoveTemporaryAppearance, PlayerUpdate 0x26 sub 0x0A, S→C (0.695 dispatcher FUN_142cdfa60 case 9, FUN_142eca480)
    /// [P]: <c>{u64 character}</c>. The client restores the character's own body. Sent to the landscape when the look is
    /// dropped (Game.Characters.TemporaryAppearance).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.RemoveTemporaryAppearance, Direction.ToClient)]
    public sealed class PlayerUpdateRemoveTemporaryAppearance : ZoneMessage
    {
        public ulong Character { get; set; }

        public override void Read(GamePacketReader reader) => Character = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Character);
    }
}
