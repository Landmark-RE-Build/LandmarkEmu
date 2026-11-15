// Mount 0xA1 sub 3 (C→S): DismountRequest (rewrite Phase 4 lane L10, the per-family recipe in docs/packets/recipe.md;
// read by the legacy SubRequest8 model MountRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DismountRequest, MountBase 0xA1 sub 3, C→S (header writer FUN_142c146b0; packet ids 1 MountRequest, 3
    /// DismountRequest …). The 0.695 client sends it {u8 flag} (sender FUN_142c442b0; flag 0 from SendDismountRequest /
    /// logout, 1 from FUN_142cbe430) when an encounter starts (seen at a duel accept, 2026-10-17); Landmark has no mounts,
    /// so it is only acknowledged in the log (Network/Handlers/Characters/MountHandler). It was read as a u16 sub until
    /// 2026-10-26, so a flag-1 dismount logged as sub 259 (trace/0695/phaseE4-seen.md F2). Layout: <c>{u8 flag}</c>.
    /// <para>Lenient, as the server always took it (the old model kept the body raw): an empty body reads the flag as 0
    /// with <see cref="ZoneMessage.Truncated"/> set; bytes after the flag are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Mount, MountSub.DismountRequest, Direction.ToServer)]
    public sealed class MountDismountRequest : ZoneMessage
    {
        /// <summary>0 from SendDismountRequest and the logout, 1 from FUN_142cbe430 (an encounter's start).</summary>
        public byte Flag { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU8(out byte flag);
            Flag = flag;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteU8(Flag);
            writer.WriteBytes(Tail);
        }
    }
}
