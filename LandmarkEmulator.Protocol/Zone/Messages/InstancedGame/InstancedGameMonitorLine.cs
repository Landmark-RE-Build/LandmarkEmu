// InstancedGame 0x10D: one line of the admin monitor tree (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One line of <see cref="InstancedGameAdminMonitor"/>: <c>{str key, str value, u32 indent}</c> (0 = a game, 1 = its
    /// facts, 2 = its players). The client draws it as <c>"%*s%s %s"</c> (a "-" right-aligned in 2 × indent columns, key,
    /// value), coloured by indent % 6.
    /// </summary>
    public sealed class InstancedGameMonitorLine : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 12;

        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
        public uint Indent { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadStr();
            Value = reader.ReadStr();
            Indent = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Key ?? "");
            writer.WriteStr(Value ?? "");
            writer.WriteU32(Indent);
        }
    }
}
