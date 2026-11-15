// StoryTools.Network.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// ObjectScripting replies (GameScriptingBase): the props the player may link and a prop's Link list (the other replies
// are sent by the request methods in StoryTools.cs; the layouts are in Protocol/Zone/Messages/GameScripting).

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        /// <summary>The props the player may link: linkable props on build sites they can edit, on their landscape.</summary>
        private static void SendSupportedObjects(Player session)
        {
            // Every prop can be a Link's source since P6432 (its click event).
            var guids = Props.PlacedAll(null).Where(p => p.Zone == session.ZoneId && Props.CanEdit(session, p.Guid))
                .Select(p => p.Guid).ToList();
            session.Send(new ObjectScriptingSupportedObjectsResponse { Result = ResultOk, Props = guids });
        }

        private static void SendLinks(Player session, ulong prop)
        {
            List<WorldPropBindingModel> links;
            lock (sync)
                links = bindings.Where(b => b.SourceId == prop || b.TargetId == prop).ToList();
            // The binding's two fixed arrays of 4 × u32 and the two u32 before them are zeros (ObjectScriptingBinding).
            session.Send(new ObjectScriptingListBindingsResponse
            {
                Prop = prop,
                Result = ResultOk,
                Bindings = links.ConvertAll(link => new ObjectScriptingBinding
                {
                    Id = link.Id, Source = link.SourceId, EventId = link.EventId, Target = link.TargetId, ActionId = link.ActionId
                })
            });
        }
    }
}
