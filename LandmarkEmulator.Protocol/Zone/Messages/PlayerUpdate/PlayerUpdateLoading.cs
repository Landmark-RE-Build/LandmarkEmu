// PlayerUpdate 0x26 sub 0x6C (C→S): ClientLoading (rewrite Phase 5 wave D, lane L10, the per-family recipe in
// docs/packets/recipe.md; a legacy raw-body model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdate ClientLoading 0x6C (C→S) {u8 loading}: 1 when the client's loading game state starts, 0 when it ends and
    /// the loading screen is gone (GameStateLoading enter / exit, FUN_1436abc90 / FUN_1436abd00) [P].
    /// <para>Lenient, as the server always took it: an empty body (at login the client sends only the 0, its enter ran
    /// before the connection existed, and an empty one counts as gone too) reads with <see cref="ZoneMessage.Truncated"/>
    /// set. Bytes after the flag are kept as <see cref="Tail"/> (the old reader took the whole body and looked only at
    /// its first byte).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.Loading, Direction.ToServer)]
    public sealed class PlayerUpdateLoading : ZoneMessage
    {
        /// <summary>1: the loading screen is up; 0: it is gone.</summary>
        public byte Loading { get; set; }

        /// <summary>Bytes after the flag (none from the client).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The loading screen is gone: a 0, or an empty body.</summary>
        public bool LoadingScreenGone => Truncated || Loading == 0;

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU8(out byte loading);
            Loading = loading;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // An empty body: nothing (docs/packets/recipe.md "Strict or lenient").
            if (Truncated)
                return;
            writer.WriteU8(Loading);
            writer.WriteBytes(Tail);
        }
    }
}
