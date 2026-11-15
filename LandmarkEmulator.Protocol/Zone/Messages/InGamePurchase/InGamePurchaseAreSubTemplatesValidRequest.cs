// InGamePurchaseBase 0x45 sub 0x4D (C→S): may a design holding other designs be listed (rewrite Phase 4 lane L8; read
// by hand in Game/Economy/Commerce.Requests.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceAreSubTemplatesValidRequest (IsTemplateValid), 0x45 sub 0x4D (0.589 0x4C, built in FUN_1431b7c20), C→S
    /// [P]. Layout: <c>{u64 design, u32 n, n × u64 inner design}</c>: before listing a design that contains other designs
    /// the client asks, and holds its ProductCreate until <see cref="InGamePurchaseAreSubTemplatesValidResponse"/>. The
    /// zone answers it (Game/Economy/Commerce: the design must be the player's own; its inner designs are part of it as
    /// saved, so the server reads only the design).
    /// <para>Lenient, as the server always read it: a body shorter than the design reads as design 0 with
    /// <see cref="ZoneMessage.Truncated"/> set; everything after the design (the inner designs) is <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdCommerceAreSubTemplatesValidRequest, Direction.ToServer)]
    public sealed class InGamePurchaseAreSubTemplatesValidRequest : ZoneMessage
    {
        /// <summary>The design to list (0 when the body was too short).</summary>
        public ulong Design { get; set; }

        /// <summary>The inner designs' count and ids, which the server does not read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU64(out ulong design))
                Truncated = true;
            Design = design;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (docs/packets/recipe.md).
            if (!Truncated)
                writer.WriteU64(Design);
            writer.WriteBytes(Tail);
        }
    }
}
