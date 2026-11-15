// PlayerTitleBase 0x94: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not
// list the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>The sub-opcodes of PlayerTitleBase 0x94 (u8) the server uses.</summary>
    public static class PlayerTitleSub
    {
        /// <summary>S→C <see cref="PlayerTitleAdd"/>.</summary>
        public const uint Add = 1;
        /// <summary>C→S <see cref="PlayerTitleRequestSelect"/>.</summary>
        public const uint RequestSelect = 4;
    }
}
