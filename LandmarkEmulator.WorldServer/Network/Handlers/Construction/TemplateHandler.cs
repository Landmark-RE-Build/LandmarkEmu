// TemplateHandler.cs: the TemplateBase 0xF0 handlers, one per client message (rewrite Phase 4 lane L7, the per-family
// recipe in docs/packets/recipe.md; split out of InteractionHandler unchanged in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// TemplateBase 0xF0 (u8 sub): designs (<see cref="Templates"/>, <see cref="TemplateInstances"/>,
    /// <see cref="DesignItems"/>, <see cref="DesignMaterials"/>). The family class: the subs without a model go to
    /// <see cref="Other"/>, which counts and logs them as the old switch's default did; a request too short for the
    /// fields the server reads (<see cref="ZoneMessage.Truncated"/>) is counted and logged the same way, as before.
    /// </summary>
    [ZoneFamily(ZoneBase.Template)]
    public static class TemplateHandler
    {
        /// <summary>ClientListRequest (sub 1): the list again (it is pushed at world entry, so this is the fallback).</summary>
        [ZoneMessageHandler]
        public static void ListRequest(WorldSession session, TemplateListRequest request)
            => Templates.SendList(session.Player);

        /// <summary>VoxelDataRequest (sub 4): a design's voxels.</summary>
        [ZoneMessageHandler]
        public static void VoxelData(WorldSession session, TemplateVoxelDataRequest request)
        {
            if (request.Truncated)
                Templates.Unanswered(session.Player, TemplateSub.VoxelDataRequest, request.Source);
            else
                Templates.SendVoxelData(session.Player, request.First, request.Guid, request.Images);
        }

        /// <summary>DeleteTemplate (sub 6).</summary>
        [ZoneMessageHandler]
        public static void Delete(WorldSession session, TemplateDeleteRequest request)
            => Templates.Delete(session.Player, request);

        /// <summary>The rename request (sub 0xA).</summary>
        [ZoneMessageHandler]
        public static void Rename(WorldSession session, TemplateRenameRequest request)
            => Templates.Rename(session.Player, request);

        /// <summary>GetInstanceDetailsRequest (sub 0x12): Voxel Vision asks about a placed Player Studio design.</summary>
        [ZoneMessageHandler]
        public static void InstanceDetails(WorldSession session, TemplateInstanceDetailsRequest request)
        {
            if (request.Truncated)
                Templates.Unanswered(session.Player, TemplateSub.InstanceDetailsRequest, request.Source);
            else
                TemplateInstances.SendDetails(session.Player, request.Guid);
        }

        /// <summary>ExportToItemRequest (sub 0x1B): a design to a Player Design item.</summary>
        [ZoneMessageHandler]
        public static void ExportToItem(WorldSession session, TemplateExportToItemRequest request)
        {
            if (request.Truncated)
                Templates.Unanswered(session.Player, TemplateSub.ExportToItemRequest, request.Source);
            else
                DesignItems.Export(session.Player, request.Guid);
        }

        /// <summary>The materials DataRequest (sub 0x1D): "Get Resources Now".</summary>
        [ZoneMessageHandler]
        public static void MaterialsData(WorldSession session, TemplateMaterialsDataRequest request)
        {
            if (request.Truncated)
                Templates.Unanswered(session.Player, TemplateSub.MaterialsDataRequest, request.Source);
            else
                DesignMaterials.SendOffer(session.Player, request.Guid);
        }

        /// <summary>PurchaseMissing (sub 0x1F): the offered bundles bought.</summary>
        [ZoneMessageHandler]
        public static void PurchaseMissing(WorldSession session, TemplatePurchaseMissingMaterials request)
        {
            if (request.Truncated)
                Templates.Unanswered(session.Player, TemplateSub.PurchaseMissingMaterials, request.Source);
            else
                DesignMaterials.Purchase(session.Player, request.Design, request.Count, request.Rows);
        }

        /// <summary>Every other sub: counted as unanswered and logged.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Templates.Unanswered(session.Player, message.Sub, message.Body);
    }
}
