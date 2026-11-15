// The sub-opcodes of the Ignore family 0x72 (rewrite step W0.7, the second pilot family; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of IgnoreBase 0x72 (u8 sub, S→C only). Written by hand, next to the family's messages: the
    /// client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/IgnoreSub.cs</c> (Tests/Packets/ZoneRegistryTests keeps the generated classes equal to those
    /// tables). The client's classes are IgnoreListPacket, IgnoreAddPacket and IgnoreRemovePacket (dispatcher 0.589
    /// FUN_143494180, and the 0.695 one); the research trace's coverage table has Add's number (2), and its notes on
    /// the dispatcher's cases give List 1 and Remove 3, the numbers the server has always sent.
    /// </summary>
    public static class IgnoreSub
    {
        public const uint List = 0x1;
        public const uint Add = 0x2;
        public const uint Remove = 0x3;
    }
}
