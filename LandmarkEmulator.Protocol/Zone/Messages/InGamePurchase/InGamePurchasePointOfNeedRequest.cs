// InGamePurchaseBase 0x45 sub 0x47 (C→S): a point-of-need purchase, build site upkeep among them (rewrite Phase 5 wave
// D1, lane L2; the family's fallback in Network/Handlers/Economy/InGamePurchaseHandler.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PointOfNeedRequest, 0x45 sub 0x47 (0.589 0x46), C→S [P] (reader FUN_143235ff0; id table cIdPointOfNeedRequest 0x47).
    /// Layout: <c>{u32 type, u8 flag, u32 days, u64, u64}</c>. Type 1 is build site upkeep (Lua Claims.PayUpkeepPoN(days,
    /// flag) from ClaimPoN.lua): the zone answers it (Game/Sites/Claims.Upkeep.cs, PayUpkeep). Every other request goes
    /// to the commerce back end as the client sent it (<see cref="ZoneMessage.Source"/>), which answers none of them.
    /// <para>Lenient, as the server always read it: a body that ends early reads the fields it holds, sets <see
    /// cref="ZoneMessage.Truncated"/> and records how far it got in <see cref="FieldsRead"/> (upkeep needs the type, the
    /// flag and the days: at least 9 bytes); the bytes after the last u64 (or the ones a short field could not read from)
    /// are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdPointOfNeedRequest, Direction.ToServer)]
    public sealed class InGamePurchasePointOfNeedRequest : ZoneMessage
    {
        /// <summary>The request type: 1 = build site upkeep.</summary>
        public uint Type { get; set; }

        /// <summary>Claims.PayUpkeepPoN's flag (not used by the server).</summary>
        public byte Flag { get; set; }

        /// <summary>The days of upkeep paid for (type 1).</summary>
        public uint Days { get; set; }

        /// <summary>The first u64 [?] (not used by the server).</summary>
        public ulong Unknown0 { get; set; }

        /// <summary>The second u64 [?] (not used by the server).</summary>
        public ulong Unknown1 { get; set; }

        /// <summary>Bytes after the last u64, kept so a longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the five fields Read found (5 for a full body), for Write.</summary>
        private int fieldsRead = 5;

        /// <summary>How many of the five fields the body held: 0 to 5 (type, flag, days, the two u64s in that order).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public int FieldsRead => fieldsRead;

        /// <summary>Build site upkeep: type 1 with the type, the flag and the days read (a body of at least 9 bytes).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public bool IsUpkeep => fieldsRead >= 3 && Type == 1;

        public override void Read(GamePacketReader reader)
        {
            fieldsRead = 0;
            if (reader.TryReadU32(out uint type))
            {
                Type = type;
                fieldsRead = 1;
                if (reader.TryReadU8(out byte flag))
                {
                    Flag = flag;
                    fieldsRead = 2;
                    if (reader.TryReadU32(out uint days))
                    {
                        Days = days;
                        fieldsRead = 3;
                        if (reader.TryReadU64(out ulong first))
                        {
                            Unknown0 = first;
                            fieldsRead = 4;
                            if (reader.TryReadU64(out ulong second))
                            {
                                Unknown1 = second;
                                fieldsRead = 5;
                            }
                        }
                    }
                }
            }
            Truncated = fieldsRead < 5;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (fieldsRead >= 1)
                writer.WriteU32(Type);
            if (fieldsRead >= 2)
                writer.WriteU8(Flag);
            if (fieldsRead >= 3)
                writer.WriteU32(Days);
            if (fieldsRead >= 4)
                writer.WriteU64(Unknown0);
            if (fieldsRead >= 5)
                writer.WriteU64(Unknown1);
            writer.WriteBytes(Tail);
        }
    }
}
