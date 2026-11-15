// Command 0x1E sub 0x34 (C→S): the hex permissions report (rewrite Phase 5, lane L13; the Command handler's switch passed the body on as bytes).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketHexPermissions, Command 0x1E sub 0x34, C→S [P]. Layout: <c>{4-byte bitset}</c> (0.695 FUN_142d10ad0, at zone-in and teleport): sent only by a non-admin client whose config string (global 0x1451f5a20, from a client-config field) is non-empty, which the retail config leaves empty; PlanetSide 2 hex territory, nothing in Landmark. The server logs the bytes and does not answer (agent-l140.md B4). The whole body is the <see cref="Tail"/>, as the old reader kept it.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.HexPermissions_0x34, Direction.ToServer)]
    public sealed class CommandHexPermissions : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
