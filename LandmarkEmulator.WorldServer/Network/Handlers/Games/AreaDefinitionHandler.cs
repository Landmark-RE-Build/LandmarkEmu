// AreaDefinitionHandler.cs: the AreaDefinition 0xEA handlers, one per client message (rewrite Phase 4 lane L6, the
// per-family recipe in docs/packets/recipe.md; until then Network/Handlers/AreaDefinitionHandler.cs on the legacy
// opcodes).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Area Tool requests (family 0xEA AreaDefinition, client → server): create, update, remove and transfer-shape.
    /// The rules live in <see cref="Game.Games.AreaDefinitions"/>; layouts in the models
    /// (Protocol/Zone/Messages/AreaDefinition) and trace/0695/area-definitions-695.md. The family has no [ZoneFamily]
    /// class: a sub without a model (the server-to-client ones, SaveUndoDetails 5) goes to the legacy path, which finds no
    /// model for it, as before.
    /// </summary>
    public static class AreaDefinitionHandler
    {
        /// <summary>Sub 7: the Area Tool's new box (FUN_143739100 → FUN_1431a93e0). Answered with sub 8.</summary>
        [ZoneMessageHandler]
        public static void CreateTriggerAreaRequest(WorldSession session, AreaDefinitionCreateTriggerAreaRequest request)
            => Game.Games.AreaDefinitions.Create(session.Player, request.Shape, request.RequestId);

        /// <summary>Sub 3: a changed area (Lua Area.SetName / AddProperty / Rotate ...). Answered with sub 6.</summary>
        [ZoneMessageHandler]
        public static void UpdateDefinition(WorldSession session, AreaDefinitionUpdateDefinitionRequest request)
            => Game.Games.AreaDefinitions.Update(session.Player, request.Area);

        /// <summary>Sub 4: an area whose last shape was removed (Lua Area.Remove). Answered with sub 6.</summary>
        [ZoneMessageHandler]
        public static void RemoveDefinition(WorldSession session, AreaDefinitionRemoveDefinitionRequest request)
            => Game.Games.AreaDefinitions.Remove(session.Player, request.Area.Guid);

        /// <summary>Sub 2: a shape moved between areas (Lua Area.Group / Area.Ungroup). Answered with sub 6.</summary>
        [ZoneMessageHandler]
        public static void TransferShape(WorldSession session, AreaDefinitionTransferShapeRequest request)
            => Game.Games.AreaDefinitions.TransferShape(session.Player, request.To.Guid, request.From.Guid, request.ShapeGuid);
    }
}
