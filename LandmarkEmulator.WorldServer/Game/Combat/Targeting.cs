// Targeting.cs: the client's target slots (rewrite step H3b; docs/refactor-plan.md "Handlers"): Target 0xB5 set /
// remove requests, the harvest slot of a gathering node, and the answers. Moved verbatim from
// Network/Handlers/Combat/TargetHandler, which calls it; the replies are the Target models since rewrite Phase 4 lane L9.
// The legacy switch (Handle) went in Phase 5 wave D3: every sub is the dispatcher's (TargetHandler is the family class).

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// The client's target slots (a tool's harvest target, a hostile...): TargetBase 0xB5 (u16 sub). The client only
    /// adopts a target the server confirms (<see cref="TargetSetTarget"/>; its handler FUN_14313c120 needs the success
    /// flag): 2 RequestSetTarget {u64 target, u32 slot} → 6 SetTarget {u64, u32, bool ok} (<see cref="RequestSetTarget"/>,
    /// lane L10's model and handler); 3 RequestRemoveTarget is <see cref="RemoveTarget"/>; 4 RequestRemoveAllTargets and
    /// the other subs are logged by the family class's fallback (Network/Handlers/Combat/TargetHandler.cs). Readers
    /// FUN_143138df0 / FUN_143138d30. The client adopts the slot the answer carries (FUN_1431e6b40), so a gathering node
    /// is put in the harvest slot 9 whatever slot was asked, with its health sent first
    /// (Game/Production/Gathering.Health.cs: the tree's health bar).
    /// </summary>
    public static class Targeting
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // The client's slots are small numbers (3 hostile, 8 ally, 9 harvest); others are answered but not kept.
        private const uint MaxTargetSlots = 16;

        /// <summary>
        /// RequestSetTarget (TargetBase sub 2 {u64 target, u32 slot}) → SetTarget 6 {u64, u32, bool ok}: the client asks to
        /// put <paramref name="target"/> in <paramref name="slot"/>. A gathering node always goes in the harvest slot 9
        /// (its health is sent first, Game/Production/Gathering.Health.cs); a slot past the kept ones is answered but not
        /// kept. The typed entry for lane L10's sub 2 model (rewrite Phase 5 wave D1).
        /// </summary>
        public static void RequestSetTarget(Player session, ulong target, uint slot)
        {
            if (Game.Production.Gathering.Targeted(session, target))
                slot = Game.Production.Gathering.HarvestTargetSlot;
            else if (slot == Game.Production.Gathering.HarvestTargetSlot)
                Game.Production.Gathering.Untargeted(session);   // slot 9 now holds a neutral creature, not the tree
            session.CurrentTarget = target;
            if (slot < MaxTargetSlots)
                session.TargetSlots[slot] = target;
            session.Send(new TargetSetTarget { Target = target, Slot = slot });
        }

        /// <summary>
        /// A RequestSetTarget (sub 2) body shorter than its 12 bytes: not acted on, only logged (debug), with the line
        /// the legacy switch's default case wrote for it. <paramref name="source"/> is the body the client sent after
        /// the sub (the model's Source), logged unread. The typed path of lane L10's sub 2 model for a short body (rewrite
        /// Phase 5 wave D1).
        /// </summary>
        public static void RequestSetTargetShort(Player session, ReadOnlyMemory<byte> source)
            => log.Debug($"Target request 2 from {session.CharacterName}: {BitConverter.ToString(source.ToArray())}");

        /// <summary>
        /// RequestRemoveTarget (<see cref="TargetRequestRemoveTarget"/>, sub 3 {u32 slot}) → RemoveTarget 7 {u32 slot,
        /// bool ok}.
        /// </summary>
        public static void RemoveTarget(Player player, uint slot)
        {
            if (slot == Game.Production.Gathering.HarvestTargetSlot)
                Game.Production.Gathering.Untargeted(player);
            // Only the slot's own entity stops being the current target: a felled tree leaving slot 9 hands it to
            // the creature still in slot 3 (or the ally in 8). The client repeats the request every frame until
            // the answer arrives (CheckTargets FUN_1431e57e0) [P], so a slot already gone changes nothing unless
            // the current target sits in no slot at all.
            if (player.TargetSlots.Remove(slot, out ulong removed))
            {
                if (removed == player.CurrentTarget)
                    player.CurrentTarget = new uint[] { 3, 8, 9 }.Select(s => player.TargetSlots.GetValueOrDefault(s))
                        .FirstOrDefault(g => g != 0);
            }
            else if (!player.TargetSlots.ContainsValue(player.CurrentTarget))
                player.CurrentTarget = 0;
            player.Send(new TargetRemoveTarget { Slot = slot });
        }
    }
}
