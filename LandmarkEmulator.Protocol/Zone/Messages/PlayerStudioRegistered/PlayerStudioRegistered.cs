// PlayerStudioRegistered 0xFE (S→C, no sub): the player is a registered Player Studio member (rewrite Phase 4 lane L8;
// written by hand in Game/WorldChannel/LocalCommerceService.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketPlayerStudioRegistered, 0xFE, S→C, no sub (reader FUN_142bb0fd0 → Lua GameEvents:OnPlayerStudioRegistered;
    /// the same in 0.589 and 0.695) [P]. Layout: <c>{bool registered}</c>. The world sends true at world entry for every
    /// player (Player Studio membership is free here; live required signing up on a web page).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerStudioRegistered, Direction.ToClient)]
    public sealed class PlayerStudioRegistered : ZoneMessage
    {
        /// <summary>Registered for Player Studio (always true from this server).</summary>
        public bool Registered { get; set; } = true;

        public override void Read(GamePacketReader reader) => Registered = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(Registered);
    }
}
