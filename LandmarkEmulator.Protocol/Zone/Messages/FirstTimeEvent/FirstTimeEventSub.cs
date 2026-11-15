// FirstTimeEventBase 0x6D: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not
// list the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>The sub-opcodes of FirstTimeEventBase 0x6D (u8), named after the client's packet classes.</summary>
    public static class FirstTimeEventSub
    {
        /// <summary>C→S <see cref="FirstTimeEventTriggerRequest"/>.</summary>
        public const uint TriggerRequest = 1;
        /// <summary>S→C <see cref="FirstTimeEventState"/>.</summary>
        public const uint State = 2;
        /// <summary>C→S <see cref="FirstTimeEventClearRequest"/>.</summary>
        public const uint ClearRequest = 3;
        /// <summary>C→S <see cref="FirstTimeEventEnable"/>.</summary>
        public const uint Enable = 4;
        /// <summary>S→C <see cref="FirstTimeEventScript"/>.</summary>
        public const uint Script = 5;
    }
}
