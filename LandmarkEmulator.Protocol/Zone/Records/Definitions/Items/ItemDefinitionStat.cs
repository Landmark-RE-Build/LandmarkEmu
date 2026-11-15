// ItemDefinitionStat.cs: one entry of the list at the very end of an item definition (rewrite step S2, the item
// definition codec). Plan: docs/refactor-plan.md, "Static data".

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of <see cref="ItemDefinitionRecord.Stats"/>: the list the client's LZ4 wrapper (FUN_142c19850, 0.695)
    /// reads after the record body into definition +0x248 (through a list reader; value reader FUN_142c18c40).
    /// The name "stat" is the research decoder's guess [I]; the shape (an id, a value type, two values) fits a stat
    /// entry. <b>The list is empty in every captured record</b>, so no value of this type has been seen on the wire;
    /// the layout below is the client reader's.
    ///
    /// <para>Wire layout: u32 <see cref="Key"/>, u32 <see cref="StatId"/>, u8 <see cref="Type"/>, then
    /// <b>only when <see cref="Type"/> is 0 or 1</b> u32 <see cref="Base"/> and u32 <see cref="Modifier"/>, then u32
    /// <see cref="Unknown10"/>. The client reads the type as a signed byte; any other type has no values.</para>
    /// </summary>
    public sealed class ItemDefinitionStat : IZoneRecord
    {
        /// <summary>The entry's key in the client's list (the u32 read before the entry itself).</summary>
        public uint Key { get; set; }

        /// <summary>The first u32 of the entry (+0x00 of the value); a stat id [I].</summary>
        public uint StatId { get; set; }

        /// <summary>
        /// The value type (+0x04, read as a signed byte). 0 and 1 are followed by <see cref="Base"/> and
        /// <see cref="Modifier"/>; the research decoder reads type 0 as integers and any other as f32 [I].
        /// </summary>
        public byte Type { get; set; }

        /// <summary>The first value (+0x08) as its raw 4 bytes (an integer, or the bits of an f32 [I]); only on the wire when <see cref="HasValues"/>.</summary>
        public uint Base { get; set; }

        /// <summary>The second value (+0x0c), raw like <see cref="Base"/>; only on the wire when <see cref="HasValues"/>.</summary>
        public uint Modifier { get; set; }

        /// <summary>The last u32 of the entry (+0x10 of the value). Not known yet.</summary>
        public uint Unknown10 { get; set; }

        /// <summary>Whether <see cref="Base"/> and <see cref="Modifier"/> are on the wire (type 0 or 1, as the client reads it).</summary>
        public bool HasValues() => Type is 0 or 1;

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            StatId = reader.ReadUInt();
            Type = reader.ReadByte();
            Base = Modifier = 0;
            if (HasValues())
            {
                Base = reader.ReadUInt();
                Modifier = reader.ReadUInt();
            }
            Unknown10 = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(StatId);
            writer.Write(Type);
            if (HasValues())
            {
                writer.Write(Base);
                writer.Write(Modifier);
            }
            writer.Write(Unknown10);
        }
    }
}
