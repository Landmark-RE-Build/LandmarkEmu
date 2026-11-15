// InstancedGame 0x10D: one control point label (rewrite Phase 4 lane L6; written by hand in Game/Games/InstancedGames
// until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One entry of <see cref="InstancedGamePropState"/> (the 0.695 client's entry reader): <c>{u32, u32, str label, u64 prop, i32
    /// controller (-1 nobody → "Not Controlled", 0 a player → that player's name, n ≥ 1 team n → the team's name), u64
    /// the controlling player}</c>.
    /// </summary>
    public sealed class InstancedGamePropStateEntry : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 32;

        public uint Unknown0 { get; set; }
        public uint Unknown4 { get; set; }
        public string Label { get; set; } = "";
        public ulong Prop { get; set; }
        public int Controller { get; set; }
        public ulong Player { get; set; }

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            Label = reader.ReadStr();
            Prop = reader.ReadU64();
            Controller = reader.ReadI32();
            Player = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown4);
            writer.WriteStr(Label ?? "");
            writer.WriteU64(Prop);
            writer.WriteI32(Controller);
            writer.WriteU64(Player);
        }
    }
}
