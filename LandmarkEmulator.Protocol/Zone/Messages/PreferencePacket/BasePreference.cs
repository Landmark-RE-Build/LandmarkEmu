// PreferencePacket 0x03 (S→C): the server's preference document at login (rewrite Phase 5 wave D, lane L10; written by
// hand in Game/Characters/Preferences.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// BasePreferencePacket, zone opcode 0x03 (no sub: the kind is the first field), S→C (zone dispatcher FUN_142d1ccf0
    /// case 1, reader FUN_142c4e700) [P]. Layout: <c>{u32 kind, u32 length, char[length] xml}</c>, the same as the client's
    /// <see cref="PreferencePacketClientXml"/>. The packet creates the client's preference store if there is none; only
    /// kind 1 is loaded (root element "Root"), then Lua ChatManager:RestoreSavedChatWindows runs. Sent once per login by
    /// Game/Characters/Preferences.cs (the stored document, else the live default).
    /// </summary>
    [ZoneMessage(ZoneBase.PreferencePacket, Direction.ToClient)]
    public sealed class BasePreference : ZoneMessage
    {
        /// <summary>The document's kind (1 is the only one the client applies).</summary>
        public uint Kind { get; set; } = 1;

        /// <summary>The document's characters (no terminator); its length is written in front of it.</summary>
        public byte[] Xml { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Kind = reader.ReadU32();
            Xml = reader.ReadBytes(reader.ReadU32());
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Kind);
            writer.WriteU32((uint)Xml.Length);
            writer.WriteBytes(Xml);
        }
    }
}
