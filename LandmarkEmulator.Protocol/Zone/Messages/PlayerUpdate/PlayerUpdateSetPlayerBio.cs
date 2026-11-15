// PlayerUpdate 0x26 sub 0x80 (C→S): SetPlayerBio (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetPlayerBio, PlayerUpdate 0x26 sub 0x80, C→S (0.695 only, class PlayerUpdatePacketSetPlayerBio): the player's
    /// profile text, sent by FUN_142fd4290 after the client's own bad-word check, at most about every 1.5 s. Layout:
    /// <c>{str bio}</c> (trace/0695/packets-695.md §1). The client needs no answer (its reader of a 0x26/0x80 from the
    /// server discards it); the player's own bio comes back in SendSelfToClient, other players' in the Inspect reply.
    /// <para>Strict, as before: a short body throws; bytes after the string are not read and keep the dispatcher's
    /// trailing-bytes warning.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.SetPlayerBio, Direction.ToServer)]
    public sealed class PlayerUpdateSetPlayerBio : ZoneMessage
    {
        public string Bio { get; set; } = "";

        public override void Read(GamePacketReader reader) => Bio = reader.ReadStr();

        public override void Write(GamePacketWriter writer) => writer.WriteStr(Bio);
    }
}
