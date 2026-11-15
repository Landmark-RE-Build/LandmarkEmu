// InstancedGame 0x10D sub 0xB (C→S): the game editor's Remove (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGamePropRemovePacket, 0x10D sub 0xB, C→S [P] (the 0.589 and 0.695 clients' functions). Layout:
    /// <c>{u64 prop, u64 game, u32 rule index, u32 role}</c>: pick up a placed prop of a recipe row. Strict: a shorter body
    /// is dropped (the old reader threw on it); bytes after it are <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PropRemove, Direction.ToServer)]
    public sealed class InstancedGamePropRemove : ZoneMessage
    {
        public ulong Prop { get; set; }
        public ulong Game { get; set; }
        public uint RuleIndex { get; set; }
        public uint Role { get; set; }
        /// <summary>Bytes after the fields the server reads (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Game = reader.ReadU64();
            RuleIndex = reader.ReadU32();
            Role = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteU64(Game);
            writer.WriteU32(RuleIndex);
            writer.WriteU32(Role);
            writer.WriteBytes(Tail);
        }
    }
}
