// The sub-opcodes of the Inspect family 0x91 (rewrite Phase 4 lane L10, the per-family recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of InspectBase 0x91 (u8 sub). Written by hand, next to the family's messages: the client's
    /// packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no <c>Zone/Subs/InspectSub.cs</c>
    /// (Tests/Packets/ZoneRegistryTests keeps the generated classes equal to those tables). The numbers are the 0.695
    /// client's (trace/0695/packets-695.md §2; the coverage rows of Tests/Data/client-subs-695.tsv): StartInspectPacket 1
    /// (S→C), StopInspect 2 and RequestInspectPlayerPacket 3 (C→S).
    /// </summary>
    public static class InspectSub
    {
        public const uint StartInspect = 0x1;
        public const uint StopInspect = 0x2;
        public const uint RequestInspectPlayer = 0x3;
    }
}
