// InstancedGame 0x10D sub 0xA (C→S): the game editor's Add (rewrite Phase 4 lane L6; read by hand in
// Game/Games/InstancedGames.Editor.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGamePropRequestPacket, 0x10D sub 0xA, C→S [P] (the 0.589 and 0.695 clients' functions, writer
    /// FUN_1434d62d0). Layout: <c>{u64 game, u32 rule index, u32 role, u32 team}</c>, then in 0.695 <c>{u32 slot, u32
    /// ScriptPropId}</c> (the recipe row's item +0x44, matched by FUN_1434f0f00 by rule / team / slot and it; 0 for role
    /// rows): place a prop for a recipe row. Strict for the first 20 bytes (the old reader threw on less); the two 0.695
    /// fields are read only when 8 bytes are left, else <see cref="ScriptPropTruncated"/> is set; anything else is
    /// <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PropRequest, Direction.ToServer)]
    public sealed class InstancedGamePropRequest : ZoneMessage
    {
        public ulong Game { get; set; }
        public uint RuleIndex { get; set; }
        public uint Role { get; set; }
        public uint Team { get; set; }
        public uint Slot { get; set; }
        /// <summary>The 0.695 ScriptPropId of a script prop row (Score Node, Victory Node); 0 for role rows.</summary>
        public uint ScriptProp { get; set; }
        /// <summary>True when the body ended before the 0.695 slot and ScriptPropId (a 0.589-shaped body).</summary>
        public bool ScriptPropTruncated { get; set; }
        /// <summary>Bytes after the fields the server reads (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Game = reader.ReadU64();
            RuleIndex = reader.ReadU32();
            Role = reader.ReadU32();
            Team = reader.ReadU32();
            ScriptPropTruncated = reader.BytesRemaining < 8;
            if (!ScriptPropTruncated)
            {
                Slot = reader.ReadU32();
                ScriptProp = reader.ReadU32();
            }
            else
                Slot = ScriptProp = 0;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Game);
            writer.WriteU32(RuleIndex);
            writer.WriteU32(Role);
            writer.WriteU32(Team);
            if (!ScriptPropTruncated)
            {
                writer.WriteU32(Slot);
                writer.WriteU32(ScriptProp);
            }
            writer.WriteBytes(Tail);
        }
    }
}
