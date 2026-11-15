// AreaDefinition 0xEA: the header every message of the family starts its body with (rewrite Phase 4 lane L6; it was
// AreaDefinitionHeader in AreaDefinitionMessages.cs, the family's first models).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A message of family 0xEA AreaDefinition: trigger volumes ("areas") made with the Area Tool (ToolTypes row 4
    /// "TriggerVolume"). Layouts from the 0.695 client; the full trace with proof marks is trace/0695/area-definitions-695.md.
    /// <para>Header (BaseAreaDefinitionPacket, reader FUN_1432f7fd0): u16 opcode 0xEA, u32 sub, then <c>{u64 data set,
    /// bool}</c>, the start of every body here. The client always sends data set 0 and false, and the server writes the
    /// same. Until the family moved to these models the server's opcode enum held the u16 and the low half of the sub
    /// (0xEA00xx00), and each body started with the sub's high half.</para>
    /// </summary>
    public abstract class AreaDefinitionMessage : ZoneMessage
    {
        /// <summary>The header's data set (0 from the client and the server).</summary>
        public ulong DataSet { get; set; }
        /// <summary>The header's bool (false from the client and the server; the server never reads it).</summary>
        public bool Flag { get; set; }

        protected void ReadHeader(GamePacketReader reader)
        {
            DataSet = reader.ReadU64();
            Flag = reader.ReadBool();
        }

        protected void WriteHeader(GamePacketWriter writer)
        {
            writer.WriteU64(DataSet);
            writer.WriteBool(Flag);
        }
    }
}
