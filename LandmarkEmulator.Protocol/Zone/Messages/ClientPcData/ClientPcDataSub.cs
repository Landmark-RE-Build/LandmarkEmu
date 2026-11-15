// The sub-opcodes of the ClientPcData family 0xDD (rewrite Phase 5 wave D2, lane L12; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of the client's BaseClientPcDataPacket, zone family 0xDD (u8 sub). Written by hand, next to the
    /// family's messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates
    /// no <c>Zone/Subs/</c> class for it. The 0.695 client builds three subs (every <c>= 0xdd;</c> packet constructor in
    /// its decompile) [P]; its S→C dispatcher (FUN_142fcf8b0) reads only subs 1 (a u32 into player +0x280) and 3
    /// (SpeechPackListPacket), so a sub 4 from the server would be ignored and filter updates get no reply [P].
    /// </summary>
    public static class ClientPcDataSub
    {
        /// <summary>SetSpeechPackPacket (C→S; the model <c>SetSpeechPack</c>).</summary>
        public const uint SetSpeechPack = 0x1;
        /// <summary>GetSpeechPackListPacket (C→S; the model <c>GetSpeechPackList</c>).</summary>
        public const uint GetSpeechPackList = 0x2;
        /// <summary>PlayerFilterUpdatePacket (C→S; the model <c>PlayerFilterUpdate</c>).</summary>
        public const uint PlayerFilterUpdate = 0x4;
    }
}
