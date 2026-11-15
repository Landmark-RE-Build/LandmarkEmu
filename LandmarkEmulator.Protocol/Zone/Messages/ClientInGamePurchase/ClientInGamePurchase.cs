// ClientInGamePurchase 0xD0 (C→S, no sub): a store bundle bought with in-game currency (rewrite Phase 4 lane L8, the
// per-family recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientInGamePurchase 0xD0 (no sub; wire D0 00), the Lua native InGamePurchaseStoreScreen.
    /// PurchaseBundleWithInGameCurrency (0.695 FUN_1435e9400, 0.589 FUN_143538f10) [P]: it needs three numbers, and the
    /// packet carries u32 Lua argument 1 (+0x10), u32 Lua argument 3 (+0x14) and u32 0 (+0x18) — argument 2 is checked
    /// but not sent; writer FUN_1435ebe10 (u16 opcode, u32, u32, u32), sent by FUN_1435ec120 as a tunnelled packet on
    /// channel 0 (Zone). Layout: <c>{u32 first, u32 second, u32 third}</c>. Their meaning is not traced (no shipped
    /// script, compiled script or UI movie calls the native) [I]: see Game.Economy.StoreBundles.HandlePurchase. Answered
    /// with PlayerUpdate 0x4B <see cref="PlayerUpdatePlayerInGamePurchaseResult"/>.
    /// <para>Lenient, as the server always read it: each field the body is too short for reads as 0 (and
    /// <see cref="ZoneMessage.Truncated"/> is set; the purchase is still tried with the zeros, as before); bytes after the
    /// three are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientInGamePurchase, Direction.ToServer)]
    public sealed class ClientInGamePurchase : ZoneMessage
    {
        /// <summary>+0x10: Lua argument 1.</summary>
        public uint First { get; set; }
        /// <summary>+0x14: Lua argument 3.</summary>
        public uint Second { get; set; }
        /// <summary>+0x18: always 0 from the client.</summary>
        public uint Third { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the three fields Read found (3 for a full body): Write gives back exactly those.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            // The old reader: each field read while four bytes are left, else 0; so once one is missing, so are the rest.
            uint first = 0, second = 0, third = 0;
            fieldsRead = 0;
            if (reader.TryReadU32(out first))
            {
                fieldsRead = 1;
                if (reader.TryReadU32(out second))
                {
                    fieldsRead = 2;
                    if (reader.TryReadU32(out third))
                        fieldsRead = 3;
                }
            }
            (First, Second, Third) = (first, second, third);
            Truncated = fieldsRead < 3;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: only the fields Read found, then the Tail (docs/packets/recipe.md "Strict or lenient").
            if (fieldsRead > 0)
                writer.WriteU32(First);
            if (fieldsRead > 1)
                writer.WriteU32(Second);
            if (fieldsRead > 2)
                writer.WriteU32(Third);
            writer.WriteBytes(Tail);
        }
    }
}
