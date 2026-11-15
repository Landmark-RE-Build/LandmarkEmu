// Ability 0x27 sub 0xF (C→S): a cast given up or a channel let go (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Abilities sub 0x0F CancelCast: the player gave up a cast in progress (a charge) or let go of a channel's key.
    /// 0.695 builder FUN_142e0f5a0 (ClientAbilityManager CancelCast): the packet object is {vftable, 0x27, 0x0F, bool},
    /// written by FUN_142e048b0 as u16 0x27, u16 0x0F (FUN_142e00c50) and then the one bool byte [P]. It names no
    /// ability or cast: the server has to know which cast is pending. The bool is 1 when the input manager interrupts the
    /// cast for another action (FUN_1434793b0 "interrupting ability %d for entry %d"), 0 when a channel's key is let go
    /// (FUN_1434783f0 "GiveTime: Channel: end ability") or an action state cancels it (FUN_143454c10 / d30 …).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CancelCast, Direction.ToServer)]
    public sealed class AbilityCancelCast : ZoneMessage
    {
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Body = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBytes(Body);
        }

        /// <summary>The trailing bool: true when another action interrupted the cast.</summary>
        public bool Interrupted => Body is { Length: > 0 } && Body[^1] != 0;
    }
}
