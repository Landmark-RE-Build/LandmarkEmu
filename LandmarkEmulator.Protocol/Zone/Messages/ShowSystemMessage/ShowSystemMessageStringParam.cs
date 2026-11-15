// One [*name*] parameter of ShowSystemMessage 0x69 (rewrite step W0.7; a record of this family only, so it lives next
// to its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketShowSystemMessage's string parameter (the 0.589 client's element reader) [P]: <c>{str name, str value, u32
    /// value text id}</c>.
    /// The client puts <see cref="Value"/> where the line says <c>[*Name*]</c>, or the client text
    /// <see cref="ValueTextId"/> when that is set. The server always sends a value string and text id 0.
    /// </summary>
    public sealed class ShowSystemMessageStringParam : IZoneRecord
    {
        /// <summary>The smallest record on the wire: two empty strings and the u32.</summary>
        public const uint MinimumSize = 12;

        public string Name { get; set; } = "";
        public string Value { get; set; } = "";
        public uint ValueTextId { get; set; }

        public void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            Value = reader.ReadStr();
            ValueTextId = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteStr(Value);
            writer.WriteU32(ValueTextId);
        }
    }
}
