// NameBlock: the character name record several social packets share (rewrite step W0.7, first used by the Ignore pilot's
// CommandIgnoreRequest; docs/refactor-plan.md "Packet models": records shared by several families live in Records/).
namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// A character's name as the client's social packets carry it (0.695 reader FUN_142c25b90) [P]:
    /// <c>{u32, u32, u32, str first, str last}</c>. The three u32 in front are kept as <see cref="Unknown0"/> ..
    /// <see cref="Unknown2"/> (the server writes and reads them as 0; their meaning is open, OPEN-LEADS). Used by
    /// IgnoreRequest (Command 0x1E sub 0x20), and in the hand-written friend, group, guild and Command 0x13 layouts that
    /// move onto it with their families.
    /// </summary>
    public sealed class NameBlock : IZoneRecord
    {
        /// <summary>The smallest block on the wire: three u32 and two empty strings.</summary>
        public const uint MinimumSize = 20;

        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public string First { get; set; } = "";
        public string Last { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            First = reader.ReadStr();
            Last = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteStr(First);
            writer.WriteStr(Last);
        }
    }
}
