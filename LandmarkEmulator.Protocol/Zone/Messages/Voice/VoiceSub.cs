// The sub-opcodes of the Voice family 0xB9 the server reads (rewrite Phase 4, lane L1b; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of VoiceBase 0xB9 (u8 sub; cPacketIdVoiceBase, 0.695 FUN_1434ba530, the base writer
    /// FUN_1430cac30). Written by hand, next to the family's messages: the client's packet-id tables do not name this
    /// family's subs (the research trace's coverage table does: sub 1 VoiceJoinChannelPacket S→C, sub 6
    /// VoiceRequestCustomChannel C→S), so tools/refactor/zone_subs.py generates no <c>Zone/Subs/VoiceSub.cs</c>.
    /// </summary>
    public static class VoiceSub
    {
        public const uint RequestCustomChannel = 0x6;
    }
}
