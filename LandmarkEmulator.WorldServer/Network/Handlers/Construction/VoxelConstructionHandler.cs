// VoxelConstructionHandler.cs: the VoxelConstruction 0xF4 handlers; split out of InteractionHandler unchanged (rewrite
// step H3a, docs/refactor-plan.md "Handlers"), the family class with its fallback since wave D1.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// VoxelConstructionBase 0xF4 (u8 sub): building edits. The family class: the client's requests that have a model are
    /// bound by it (rewrite Phase 4 lane L7); every other sub goes to <see cref="Other"/>, which counts and logs it as the
    /// legacy ConstructionRequest path did (retired in wave D1).
    /// </summary>
    [ZoneFamily(ZoneBase.VoxelConstruction)]
    public static class VoxelConstructionHandler
    {
        /// <summary>Every sub without a model: counted as unanswered and logged (see <see cref="Game.Construction.Building.Handle"/>).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Construction.Building.Handle(session.Player, message);

        /// <summary>ApplyDiffRequest (sub 1): a brush edit.</summary>
        [ZoneMessageHandler]
        public static void ApplyDiff(WorldSession session, VoxelConstructionApplyDiffRequest request)
            => Game.Construction.Building.ApplyDiff(session.Player, request);

        /// <summary>ClientSelectionAreaRequest (sub 2): copy, cut, delete, save design or paste.</summary>
        [ZoneMessageHandler]
        public static void ClientSelectionArea(WorldSession session, VoxelConstructionClientSelectionAreaRequest request)
            => Game.Construction.Building.HandleSelection(session.Player, request);

        /// <summary>ClientUndoRedoRequest (sub 3): undo or redo; a body too short for the action is counted unanswered.</summary>
        [ZoneMessageHandler]
        public static void ClientUndoRedo(WorldSession session, VoxelConstructionClientUndoRedoRequest request)
        {
            if (request.Truncated)
                Game.Construction.Building.ShortUndoRedo(session.Player, request);
            else
                Game.Construction.Building.UndoRedo(session.Player, request.Action == VoxelConstructionClientUndoRedoRequest.Redo);
        }

        /// <summary>OffGridPasteClientRequest (sub 5): a paste at a free position and turn.</summary>
        [ZoneMessageHandler]
        public static void OffGridPasteClient(WorldSession session, VoxelConstructionOffGridPasteClientRequest request)
            => Game.Construction.Building.HandleOffGridPaste(session.Player, request);

        /// <summary>
        /// ClientOwnershipRequest (sub 4): Voxel Vision's builders of a site's cells. A count that does not fit is logged
        /// and dropped; a body without one is dropped.
        /// </summary>
        [ZoneMessageHandler]
        public static void Ownership(WorldSession session, VoxelConstructionOwnershipRequest request)
        {
            if (!request.Truncated)
                Game.Terrain.ZoneTerrain.AnswerOwnership(session.Player, request.Cells);
            else if (request.HasCount)
                Game.Terrain.ZoneTerrain.RefuseOwnership(session.Player, request);
        }
    }
}
