// InGamePurchaseBase 0x45 sub 0x35 (C→S): FollowCreator (rewrite Phase 4 lane L8; Game/Economy/Commerce.AccountStore.cs
// and the commerce service's ProductService read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FollowCreator, 0x45 sub 0x35 (0.589 0x34), C→S [P] (agent-leads-sweep.md L123): sent by the Lua native
    /// InGamePurchaseStoreScreen.FollowCreator (FUN_1435e9df0, luabind_695), written by FUN_14324d270 (FUN_1432347f0)
    /// only when the creator is not followed yet. Layout: <c>{u64 creator id}</c>; anything after it is kept as <see
    /// cref="Tail"/>. Lenient, as the server always read it: a body shorter than the u64 sets <see
    /// cref="ZoneMessage.Truncated"/> (its bytes are the <see cref="Tail"/>) and is ignored. Answered with <see
    /// cref="InGamePurchaseAddFollowing"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.FollowCreator, Direction.ToServer)]
    public sealed class InGamePurchaseFollowCreator : ZoneMessage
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
