// Commerce.Network.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// Packet parts shared by the parts: a product as the client gets it (with its TemplateData XML) and the ProductCreate
// response.

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>
        /// A product as the client gets it (<see cref="CommerceProduct"/>, reader FUN_143184930; the layout and the rules
        /// for its fields are there): the empty product (id 0) for none, else the product with one item (the design or
        /// the site) whose string is a design's TemplateData XML (FUN_1434d4590 → FUN_1434c1740), where the review window
        /// takes ItemOwner (CreatorName) and the screenshots.
        /// </summary>
        private static CommerceProduct Product(PlayerStudioProductModel p, string creator)
            => p == null ? CommerceProduct.Empty()
                : CommerceProduct.Of(p.Id, p.Price, p.Approvals, p.Name, p.Description, p.CreatedAt, p.Status, p.Tags, p.TemplateId,
                    p.ItemType, p.ItemType == ItemDesign ? TemplateDataXml(creator) : "");

        /// <summary>
        /// The design's TemplateData XML as the review window reads it. The reader takes each field as an element or an
        /// attribute depending on its mode (FUN_142b79310), so CreatorName is written both ways.
        /// </summary>
        private static string TemplateDataXml(string creator)
        {
            string name = System.Security.SecurityElement.Escape(creator ?? "");
            return $"<TemplateData CreatorName=\"{name}\"><CreatorName>{name}</CreatorName></TemplateData>";
        }

        /// <summary>
        /// CommerceProductCreateResponse 0x31 (0.589 0x30) {u32 status, string} (FUN_1431a7430 → FUN_14319fc60): 1 created, 9 / 0xB /
        /// 0xC / 0xF refusals; 0 (no case) shows the client's "CommerceCreateProductUnknownError" (the commerce service
        /// unreachable, world-channel-service.md §7).
        /// </summary>
        public static void SendCreateResponse(Player session, uint status, string text)
            => session.Send(new InGamePurchaseProductCreateResponse { Status = status, Text = text ?? "" });
    }
}
