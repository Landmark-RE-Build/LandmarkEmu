// PlayerUpdate 0x26 sub 0x3D (C→S): ReadyToReviveResponse (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a raw-body model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ReadyToReviveResponse, PlayerUpdate 0x26 sub 0x3D, C→S (client FUN_143388250, Lua AcceptRevivalRequest /
    /// DeclineRevivalRequest, and sent by itself when ReadyToRevive reaches the local player). Layout:
    /// <c>{u8 accept, u64 the player's own guid}</c>. Game.Combat.Health reads the body itself (its entry point takes the
    /// model and reads its bytes), so the model keeps it whole (<see cref="Body"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.ReadyToReviveResponse, Direction.ToServer)]
    public sealed class PlayerUpdateReadyToReviveResponse : ZoneMessage
    {
        /// <summary>The whole body {u8 accept, u64 guid}.</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
