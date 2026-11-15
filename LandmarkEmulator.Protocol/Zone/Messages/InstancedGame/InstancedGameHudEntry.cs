// InstancedGame 0x10D: one entry of the game HUD (rewrite Phase 4 lane L6; written by hand in Game/Games/InstancedGames
// until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A HUD entry: 0x50 bytes in 0.695 (FUN_1434d8180; 0x40 in 0.589, reader FUN_1434284b0). Wire order (struct
    /// offset): <c>{u32 text id (+0x00), str label (+0x08), u32 +0x24, u32 +0x28, u32 +0x2c, i32 value (+0x34: a control
    /// point's progress %, a progress bar's value), i32 colour (+0x30: palette index, -1 white; for team bars also the
    /// team the 0.695 client compares with its own), u32 +0x3c (a round timer's end time on the client's synced ms
    /// clock; a control point's "owned" flag), i32 +0x38 (a control point's holder colour), bool team (+0x40), u64
    /// player (+0x48)}</c>. The last two are 0.695 only and used by the progress bars only: a team entry is the local
    /// player's own when its colour equals the client's team (manager +0xa0, from the scoreboard), a player entry when
    /// its player is the local player. The label shown (FUN_143c1c7b0) is the string when not empty, else the text id's
    /// text, else "Missing Text". Layout: trace/0695/hud-progress-695.md.
    /// </summary>
    public sealed class InstancedGameHudEntry : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 45;

        public uint TextId { get; set; }
        public string Label { get; set; } = "";
        public uint Unknown24 { get; set; }
        public uint Unknown28 { get; set; }
        public uint Unknown2C { get; set; }
        public int Value { get; set; }
        public int Colour { get; set; }
        public uint EndTime { get; set; }
        public int Unknown38 { get; set; }
        public bool Team { get; set; }
        public ulong Player { get; set; }

        public void Read(GamePacketReader reader)
        {
            TextId = reader.ReadU32();
            Label = reader.ReadStr();
            Unknown24 = reader.ReadU32();
            Unknown28 = reader.ReadU32();
            Unknown2C = reader.ReadU32();
            Value = reader.ReadI32();
            Colour = reader.ReadI32();
            EndTime = reader.ReadU32();
            Unknown38 = reader.ReadI32();
            Team = reader.ReadBool();
            Player = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TextId);
            writer.WriteStr(Label ?? "");
            writer.WriteU32(Unknown24);
            writer.WriteU32(Unknown28);
            writer.WriteU32(Unknown2C);
            writer.WriteI32(Value);
            writer.WriteI32(Colour);
            writer.WriteU32(EndTime);
            writer.WriteI32(Unknown38);
            writer.WriteBool(Team);
            writer.WriteU64(Player);
        }
    }
}
