// CombatBase 0x24 sub 3 (C→S): the client's auto-attack stops (rewrite Phase 4 lane L9; CombatHandler took it before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CombatAutoAttackOff (CombatPacketAutoAttackOff), 0x24 sub 3, C→S, body empty (writer 0.695 FUN_1433ca460) [P]. Sent
    /// in normal play: by FUN_142d090a0 whenever the player's current target dies (ProxiedCharacter vtable slot 143,
    /// FUN_142e9a8f0, from the death handling FUN_142eb6a10 / FUN_142e978c0) and on every interaction-list auto-select
    /// (FUN_1433d3f90, after CommandPacketInteractionSelect). The client clears its own auto-attack state (+0x32802 /
    /// +0x32808) before sending, so the server answers nothing (Network.Handlers.CombatHandler) [P].
    /// <para>Any bytes after the header, never read, are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Combat, CombatSub.AutoAttackOff, Direction.ToServer)]
    public sealed class CombatAutoAttackOff : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
