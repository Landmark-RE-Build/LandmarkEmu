// ToolBase 0x117 sub 1 (C→S): the client switched build tool (rewrite Phase 4 lane L7; the layout
// Game/Construction/Building.Tools.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ToolPacketActivate, 0x117 sub 1, C→S [P] (0.695 writer FUN_143452ac0: base header FUN_143452480, then the body
    /// FUN_143452550 in field order). Layout: <c>{u8 by item, u32 item definition, u32 ToolTypes id}</c>. The "by item"
    /// form (flag 1, the item id, tool 0) is sent when an inventory tool is activated (ClientInventory.ActivateItem
    /// FUN_143457220); every other activation sends flag 0, item 0 and the ToolTypes.txt row whose NAME hash matches the
    /// tool (FUN_143468840). Sent on every switch to a tool; leaving build mode sends nothing, and the family has no
    /// reply. The server remembers the tool for the effect other players see (Game/Construction/Building.Tools.cs).
    /// <para>Lenient, as the server always read it: a body shorter than the 9 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set (the server only logs it); bytes after the tool id are <see cref="Tail"/>,
    /// which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Tool, ToolSub.Activate, Direction.ToServer)]
    public sealed class ToolActivate : ZoneMessage
    {
        /// <summary>True when an inventory item activated the tool (<see cref="Item"/> names it, <see cref="Tool"/> is 0).</summary>
        public bool ByItem { get; set; }
        /// <summary>The item definition id of the by-item form (0 otherwise).</summary>
        public uint Item { get; set; }
        /// <summary>The ToolTypes.txt row id (0 for the by-item form).</summary>
        public uint Tool { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the three fields Read got (all three unless <see cref="ZoneMessage.Truncated"/>), for <see cref="Write"/>.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            fieldsRead = 0;
            if (reader.TryReadU8(out byte byItem))
            {
                fieldsRead = 1;
                if (reader.TryReadU32(out uint item))
                {
                    fieldsRead = 2;
                    Item = item;
                    if (reader.TryReadU32(out uint tool))
                    {
                        fieldsRead = 3;
                        Tool = tool;
                    }
                }
            }
            ByItem = byItem != 0;
            Truncated = fieldsRead < 3;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got, then the Tail (the mirror of Read on a short body,
            // docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 3;
            if (fields > 0)
                writer.WriteU8(ByItem ? (byte)1 : (byte)0);
            if (fields > 1)
                writer.WriteU32(Item);
            if (fields > 2)
                writer.WriteU32(Tool);
            writer.WriteBytes(Tail);
        }
    }
}
