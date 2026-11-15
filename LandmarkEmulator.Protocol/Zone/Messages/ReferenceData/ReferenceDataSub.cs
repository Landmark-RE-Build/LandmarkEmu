// The sub-opcodes of the ReferenceData family 0x2F (rewrite step W3.2).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of ReferenceData 0x2F (u16 sub, S→C only). Written by hand, next to the family's messages: the
    /// client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/ReferenceDataSub.cs</c>. The numbers are the research trace's coverage table (1 and 2) and the
    /// server's (3, the client's ReferenceDataPacketClientProfileData), the numbers the server has always sent.
    /// </summary>
    public static class ReferenceDataSub
    {
        public const uint ItemClassDefinitions = 0x1;
        public const uint ItemCategoryDefinitions = 0x2;
        public const uint ProfileDefinitions = 0x3;
    }
}
