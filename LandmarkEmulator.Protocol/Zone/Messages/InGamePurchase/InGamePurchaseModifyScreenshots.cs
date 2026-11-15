// InGamePurchaseBase 0x45 sub 0x4A (C→S): a build site screenshot change from Site Management (rewrite Phase 5 wave D1,
// lane L2; Game/Sites/SiteScreenshots.cs read it by hand before, routed there by the family's fallback).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ModifyScreenshots, 0x45 sub 0x4A (0.589 0x49), C→S [P] (id table cIdModifyScreenshots 0x4A; 0.695 serializer
    /// FUN_1435e7280 → body FUN_1435e6a30, 0.589 FUN_143534a60 the same). Layout: <c>{u32 action (1 taken, 2 clear, 3 make
    /// primary), u32 index, u64 site, u64 image id, u32 n × ClaimsImage}</c> (the array FUN_1435e6c40: u32 count, then the
    /// elements, 0x30 bytes each in memory; its wire layout is not decoded, so it stays in <see cref="Tail"/>). The Lua
    /// natives Claims.TakeScreenshot FUN_1435e5500 / ClearScreenshots FUN_1435e3b70 / MakePrimaryScreenshot FUN_1435e3c60
    /// send actions 1 / 2 / 3 with an empty array; only TakeScreenshot fills the image id (the upload's (character &lt;&lt;
    /// 32) | time), the other two leave it uninitialised, so the server reads only action, index and site. Answered with
    /// <see cref="InGamePurchaseModifyScreenShotsResponse"/> 0x46 (Game/Sites/SiteScreenshots).
    /// <para>Lenient, so every body still gets the 0x46 reply as before (the old reader threw on a short body, and its
    /// catch logged a debug line and still sent the reply): a body that ends early reads the fields it holds, sets
    /// <see cref="ZoneMessage.Truncated"/> and records how far it got in <see cref="FieldsRead"/>
    /// (the system acts only when the site was read; the reply then names site 0). The bytes after the image id (or the
    /// ones a short field could not read from) are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdModifyScreenshots, Direction.ToServer)]
    public sealed class InGamePurchaseModifyScreenshots : ZoneMessage
    {
        /// <summary>1 taken, 2 clear, 3 make primary (anything else is refused).</summary>
        public uint Action { get; set; }

        /// <summary>The screenshot slot, 0 (the primary one) to 3.</summary>
        public uint Index { get; set; }

        public ulong Site { get; set; }

        /// <summary>The uploaded image's id for action 1; uninitialised client memory for 2 and 3. Never read by the server.</summary>
        public ulong ImageId { get; set; }

        /// <summary>The ClaimsImage array (u32 count, elements) and anything after it, undecoded.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the four fields Read found (4 for a full body), for Write.</summary>
        private int fieldsRead = 4;

        /// <summary>How many of the four fields the body held: 0 to 4 (action, index, site, image id in that order).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public int FieldsRead => fieldsRead;

        public override void Read(GamePacketReader reader)
        {
            fieldsRead = 0;
            if (reader.TryReadU32(out uint action))
            {
                Action = action;
                fieldsRead = 1;
                if (reader.TryReadU32(out uint index))
                {
                    Index = index;
                    fieldsRead = 2;
                    if (reader.TryReadU64(out ulong site))
                    {
                        Site = site;
                        fieldsRead = 3;
                        if (reader.TryReadU64(out ulong image))
                        {
                            ImageId = image;
                            fieldsRead = 4;
                        }
                    }
                }
            }
            Truncated = fieldsRead < 4;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (fieldsRead >= 1)
                writer.WriteU32(Action);
            if (fieldsRead >= 2)
                writer.WriteU32(Index);
            if (fieldsRead >= 3)
                writer.WriteU64(Site);
            if (fieldsRead >= 4)
                writer.WriteU64(ImageId);
            writer.WriteBytes(Tail);
        }
    }
}
