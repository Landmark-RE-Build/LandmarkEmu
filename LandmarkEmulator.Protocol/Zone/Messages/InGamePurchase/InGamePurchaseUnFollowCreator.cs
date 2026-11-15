// InGamePurchaseBase 0x45 sub 0x36 (C→S): UnFollowCreator (rewrite Phase 4 lane L8; Game/Economy/Commerce.AccountStore.cs
// and the commerce service's ProductService read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UnFollowCreator, 0x45 sub 0x36 (0.589 0x35), C→S [P] (agent-leads-sweep.md L123): sent by the Lua native
    /// InGamePurchaseStoreScreen.UnFollowCreator (FUN_1435e9e70, luabind_695), written by FUN_1432706c0 (FUN_143235af0)
    /// only when the creator is followed. Layout: <c>{u64 creator id}</c>; anything after it is kept as <see
    /// cref="Tail"/>. Lenient, as the server always read it: a body shorter than the u64 sets <see
    /// cref="ZoneMessage.Truncated"/> (its bytes are the <see cref="Tail"/>) and is ignored. Answered with <see
    /// cref="InGamePurchaseRemoveFollowing"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.UnFollowCreator, Direction.ToServer)]
    public sealed class InGamePurchaseUnFollowCreator : ZoneMessage
    {
        public ulong Creator { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU64(out ulong creator))
                Truncated = true;
            Creator = creator;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU64(Creator);
            writer.WriteBytes(Tail);
        }
    }
}
