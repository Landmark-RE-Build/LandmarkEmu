// Activity 0xA0 sub 1 (C→S): the client's activity requests (rewrite Phase 4 lane L12, the per-family recipe in
// docs/packets/recipe.md; the legacy ActivityRequest of the whole family before, retired in Phase 5 wave D1).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActivityBase 0xA0 sub 1 (u8), client → server [P, 0.695]: u16 0xA0, u8 1, u8 kind (header writer FUN_142c12c10
    /// writes the u16 opcode and the low byte of +0x10, the sender FUN_142c41640 then the low byte of +0x18), then the
    /// kind's body. Layout after the sub: <c>{u8 kind, kind's body}</c>. Kind 4 = ActivityPacketActivityListRefreshRequest,
    /// no body (sent twice, zone and world channel, after PacketMembershipActivation 0x66 in the zone dispatcher case
    /// 0x2c, and on leaving a mini game, FUN_14331a850); kind 2 = ActivityPacketJoinActivityRequest (Lua
    /// RequestToJoinActivity, FUN_142da26b0: u32 activity id, u32 …). Network/Handlers/ActivityHandler answers.
    /// <para>Lenient, as the server always read it: a body with no kind byte reads kind 0 with
    /// <see cref="ZoneMessage.Truncated"/> set; everything after the kind is <see cref="Body"/>. Other subs go to the
    /// family class's fallback (Network/Handlers/Sessions/ActivityHandler); a packet too short for the sub is dropped.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Activity, ActivitySub.Activity, Direction.ToServer)]
    public sealed class ActivityClientRequest : ZoneMessage
    {
        /// <summary>The kind byte (0 when the body was too short).</summary>
        public byte Kind { get; set; }

        /// <summary>The kind's body (the bytes after the kind).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU8(out byte kind))
                Truncated = true;
            Kind = kind;
            Body = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the (empty) Body, so Write gives back only that (docs/packets/recipe.md).
            if (!Truncated)
                writer.WriteU8(Kind);
            writer.WriteBytes(Body);
        }
    }
}
