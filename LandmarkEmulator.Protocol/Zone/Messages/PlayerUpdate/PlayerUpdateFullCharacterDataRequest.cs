// PlayerUpdate 0x26 sub 0x5E (C→S): FullCharacterDataRequest (rewrite Phase 5 wave D, lane L10, the per-family recipe in
// docs/packets/recipe.md; a legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FullCharacterDataRequest, PlayerUpdate 0x26 sub 0x5E, C→S. Layout: <c>{u64 guid}</c>. Sent by the client after
    /// <see cref="PlayerUpdateAddLightweightPc"/> (and for a lightweight prop or NPC), asking for the entity's full data;
    /// a character stays an invisible placeholder until <see cref="PlayerUpdateLightweightToFullPc"/> arrives.
    /// <para>Strict, as the server always took it: a short body is dropped. Bytes after the guid are not read, so a longer
    /// body still gets the dispatcher's trailing-bytes warning, as before (no Tail).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.FullCharacterDataRequest, Direction.ToServer)]
    public sealed class PlayerUpdateFullCharacterDataRequest : ZoneMessage
    {
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader) => Guid = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Guid);
    }
}
