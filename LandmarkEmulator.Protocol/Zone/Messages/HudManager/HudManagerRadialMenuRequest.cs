// HudManager 0xDC sub 1 (C→S): the right-click menu request (rewrite Phase 4 lane L12, the per-family recipe in
// docs/packets/recipe.md; a case of the legacy HudRequest before, retired in Phase 5 wave D1).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// HudPackets::PacketRadialMenuRequest, HudManagerBase 0xDC sub 1 (u8), client → server [P]. Layout after the sub:
    /// <c>{u64 target guid, u32 request type}</c>: the client asks which right-click menu buttons to show for the target
    /// (request type 1 = any entity in the world, 6 = a chat tab, ...). Game.ClientUi.RightClickMenus answers with
    /// <see cref="HudManagerRadialMenuResponse"/> (sub 2).
    /// <para>Lenient, as the server always read it: a body shorter than the 12 bytes is kept whole as <see cref="Tail"/>
    /// with <see cref="ZoneMessage.Truncated"/> set (the server logs it and answers nothing); bytes after the request type
    /// are the Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.HudManager, HudManagerSub.RadialMenuRequest, Direction.ToServer)]
    public sealed class HudManagerRadialMenuRequest : ZoneMessage
    {
        /// <summary>The menu's target (0 when the body was too short).</summary>
        public ulong Target { get; set; }
        /// <summary>The request type (what kind of target; 0 when the body was too short).</summary>
        public uint RequestType { get; set; }

        /// <summary>The bytes after the request type, or the whole short body.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 12)
                Truncated = true;
            else
            {
                Target = reader.ReadU64();
                RequestType = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (docs/packets/recipe.md).
            if (!Truncated)
            {
                writer.WriteU64(Target);
                writer.WriteU32(RequestType);
            }
            writer.WriteBytes(Tail);
        }
    }
}
