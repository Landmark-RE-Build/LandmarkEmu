// TemplateBase 0xF0: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not list
// the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of TemplateBase 0xF0 (u8; 0.695 client dispatcher FUN_1430624b0, the instance details in
    /// FUN_14310bbf0), named after the client's template packets and their Lua callers.
    /// </summary>
    public static class TemplateSub
    {
        /// <summary>C→S <see cref="TemplateListRequest"/> (ClientListRequest).</summary>
        public const byte ListRequest = 1;
        /// <summary>S→C <see cref="TemplateListResponse"/> (EnvironmentListResponse).</summary>
        public const byte ListResponse = 2;
        /// <summary>S→C <see cref="TemplateSaveResponse"/> (SaveTemplateResponse).</summary>
        public const byte SaveResponse = 3;
        /// <summary>C→S <see cref="TemplateVoxelDataRequest"/>.</summary>
        public const byte VoxelDataRequest = 4;
        /// <summary>S→C <see cref="TemplateVoxelDataResponse"/>.</summary>
        public const byte VoxelDataResponse = 5;
        /// <summary>C→S <see cref="TemplateDeleteRequest"/> (DeleteTemplate).</summary>
        public const byte DeleteRequest = 6;
        /// <summary>S→C <see cref="TemplateDeleteResponse"/>.</summary>
        public const byte DeleteResponse = 7;
        /// <summary>C→S <see cref="TemplateRenameRequest"/>.</summary>
        public const byte RenameRequest = 0xA;
        /// <summary>S→C <see cref="TemplateRenameError"/>.</summary>
        public const byte RenameError = 0xB;
        /// <summary>S→C <see cref="TemplateUpdateResponse"/> (UpdateTemplateResponse).</summary>
        public const byte UpdateResponse = 0xC;
        /// <summary>S→C <see cref="TemplateAddOwnershipResponse"/> (EnvironmentAddOwnershipResponse).</summary>
        public const byte AddOwnershipResponse = 0x11;
        /// <summary>C→S <see cref="TemplateInstanceDetailsRequest"/> (GetInstanceDetailsRequest).</summary>
        public const byte InstanceDetailsRequest = 0x12;
        /// <summary>S→C <see cref="TemplateInstanceDetailsResponse"/> (EnvironmentInstanceDetailsResponse).</summary>
        public const byte InstanceDetailsResponse = 0x13;
        /// <summary>C→S <see cref="TemplateExportToItemRequest"/> (ExportToItemRequest).</summary>
        public const byte ExportToItemRequest = 0x1B;
        /// <summary>C→S <see cref="TemplateMaterialsDataRequest"/> (Lua RequestPurchaseTemplateMaterialsData).</summary>
        public const byte MaterialsDataRequest = 0x1D;
        /// <summary>S→C <see cref="TemplateMaterialsDataResponse"/>.</summary>
        public const byte MaterialsDataResponse = 0x1E;
        /// <summary>C→S <see cref="TemplatePurchaseMissingMaterials"/> (Lua PurchaseMissingTemplateMaterials).</summary>
        public const byte PurchaseMissingMaterials = 0x1F;
    }
}
