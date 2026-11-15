// ClientUpdate 0x29 sub 0x26 (S→C): the movement version (rewrite Phase 4 lane L12; written by hand in
// Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientUpdate MovementVersion (S→C, 0x29 sub 0x26): layout <c>{u8 version}</c> (the 0.695 client's reader) [P].
    /// The server sends 1, as live did (docs/unknowns.md). Sent by Game/Sessions/ZoneIn at the first ClientIsReady.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.MovementVersion, Direction.ToClient)]
    public sealed class ClientUpdateMovementVersion : ZoneMessage
    {
        /// <summary>The movement version (1).</summary>
        public byte Version { get; set; } = 1;

        public override void Read(GamePacketReader reader) => Version = reader.ReadU8();

        public override void Write(GamePacketWriter writer) => writer.WriteU8(Version);
    }
}
