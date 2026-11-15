// PlayerUpdate 0x26 sub 0x4C (C→S): SafeEject (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SafeEject, PlayerUpdate 0x26 sub 0x4C, C→S (writer FUN_142ebdda0, send template FUN_142e85070): one byte after the
    /// header, packet +0x18, always 1 [P]. Sent when a launcher (flinger, thrower, anti-grav or thrust pad) throws the
    /// local player; see Game/World/SafeEject.cs. Layout: <c>{u8 flag}</c>.
    /// <para>Lenient, as the server always took it: an empty body reads the flag as 0 with
    /// <see cref="ZoneMessage.Truncated"/> set. Bytes after the flag are not read, so a longer body still gets the
    /// dispatcher's trailing-bytes warning, as before (no Tail).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PlayerUpdateSafeEject, Direction.ToServer)]
    public sealed class PlayerUpdateSafeEjectRequest : ZoneMessage
    {
        /// <summary>Always 1 from the client.</summary>
        public byte Flag { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU8(out byte flag);
            Flag = flag;
        }

        public override void Write(GamePacketWriter writer)
        {
            // An empty body: nothing (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteU8(Flag);
        }
    }
}
