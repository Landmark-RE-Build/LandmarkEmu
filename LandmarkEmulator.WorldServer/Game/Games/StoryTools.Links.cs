// StoryTools.Links.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// The stored Links: loading them from the world database, lookups by source and prop, saving and deleting rows, a
// removed prop's Links, adding a Link (checks and caps) and replacing one as a single step (RemoveAddBinding).

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        /// <summary>
        /// Replaces a Link as one step (RemoveAddBinding): <paramref name="old"/> leaves <paramref name="links"/>, the
        /// new Link is tried (<paramref name="add"/> returns an AddBinding result); only when it is stored is the old
        /// one forgotten for good (<paramref name="forget"/>, the database row), otherwise it goes back. Returns the
        /// RemoveAddBinding result: AddBinding's single-binding code 4 is 5 in this reply's table.
        /// </summary>
        public static uint ReplaceLink<T>(List<T> links, object gate, T old, Func<uint> add, Action<T> forget)
        {
            lock (gate)
                links.Remove(old);
            uint result = add();
            if (result == ResultOk)
                forget(old);
            else
                lock (gate)
                    links.Add(old);
            return result == ResultSingleBinding ? RemoveAddSingleBinding : result;
        }

        /// <summary>Most Links from one prop / on one build site (the same Link twice counts once).</summary>
        private const int MaxLinksPerProp = 64, MaxLinksPerSite = 1000;
        private static long nextBindingId;
        private static bool loaded;

        private static void EnsureLoaded()
        {
            if (loaded)
                return;
            lock (sync)
            {
                if (loaded)
                    return;
                using var context = Db.World.NewContext();
                bindings.AddRange(context.WorldPropBinding.ToList());
                nextBindingId = bindings.Count == 0 ? 0 : (long)bindings.Max(b => b.Id);
                loaded = true;
                log.Info($"Loaded {bindings.Count} story-tool link(s).");
                // The site game raises Score Node / Control Point events through here (2.12).
                InstancedGames.StoryEvent ??= (guid, ev, player) =>
                {
                    Site s = SiteOf(guid);
                    if (s != null && s.Props.TryGetValue(guid, out Running running))
                        Fire(s, running, ev, new Context(player, 0), 0);
                };
            }
        }

        /// <summary>Links whose source raises this event.</summary>
        public static List<WorldPropBindingModel> LinksFrom(ulong source, uint eventId)
        {
            EnsureLoaded();
            lock (sync)
                return bindings.Where(b => b.SourceId == source && b.EventId == eventId).ToList();
        }

        private static List<WorldPropBindingModel> LinksOf(ulong prop)
        {
            lock (sync)
                return bindings.Where(b => b.SourceId == prop || b.TargetId == prop).ToList();
        }

        private static void Save(Action<WorldContext> change)
            => Db.World.Save(change)
                .ContinueWith(t => log.Error(t.Exception, "Saving story-tool links failed."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);

        private static void Delete(List<WorldPropBindingModel> gone)
        {
            if (gone.Count == 0)
                return;
            lock (sync)
                bindings.RemoveAll(gone.Contains);
            var ids = gone.Select(b => b.Id).ToList();
            Save(c => c.WorldPropBinding.RemoveRange(c.WorldPropBinding.Where(b => ids.Contains(b.Id))));
        }

        /// <summary>A prop was picked up or deleted: its Links go with it.</summary>
        public static void PropRemoved(ulong guid)
        {
            EnsureLoaded();
            Delete(LinksOf(guid));
        }

        /// <summary>Stores a Link when both props can be edited by the player and support the event and action.</summary>
        /// <summary>Adds a Link; returns the AddBinding result code (<see cref="ResultOk"/> ...).</summary>
        public static uint Add(Player session, ulong source, uint eventId, ulong target, uint actionId)
        {
            // Loaded first: a Link added before the first load (the dev storylink path) was read back from the database
            // as a second copy, and the id counter started from 0.
            EnsureLoaded();
            Kind from = SourceKindOf(source), to = KindOfProp(target);
            if (from == null || to == null || !EventsOf(source).Contains(eventId) || !(ActionsOf(target)?.Contains(actionId) ?? false)
                || !Props.CanEdit(session, source) || !Props.CanEdit(session, target))
            {
                log.Info($"{session.CharacterName}: link 0x{source:X} {eventId} → 0x{target:X} {actionId} refused.");
                return ResultFailed;
            }
            // Caps (a client could add Links without end): per prop and per site.
            Props.PlacedProp placed = Props.Find(source);
            ulong? site = placed == null ? null : Claims.ClaimAt(placed.Zone, new System.Numerics.Vector3(placed.Spawn.Position.X, placed.Spawn.Position.Y, placed.Spawn.Position.Z));
            int fromProp, onSite = 0;
            lock (sync)
            {
                fromProp = bindings.Count(b => b.SourceId == source);
                if (site != null)
                    foreach (WorldPropBindingModel b in bindings)
                        if (Props.Find(b.SourceId) is Props.PlacedProp p
                            && Claims.ClaimAt(p.Zone, new System.Numerics.Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z)) == site)
                            onSite++;
                if (bindings.Any(b => b.SourceId == source && b.EventId == eventId && b.TargetId == target && b.ActionId == actionId))
                    return ResultDuplicate;
                if (singleBindingEvents.Contains(eventId) && bindings.Any(b => b.SourceId == source && b.EventId == eventId))
                    return ResultSingleBinding;
            }
            if (fromProp >= MaxLinksPerProp || onSite >= MaxLinksPerSite)
            {
                Chat.System(session, fromProp >= MaxLinksPerProp ? $"A prop can have at most {MaxLinksPerProp} links."
                    : $"A build site can have at most {MaxLinksPerSite} links.");
                return ResultFailed;
            }
            var link = new WorldPropBindingModel
            {
                Id = (ulong)Interlocked.Increment(ref nextBindingId),
                SourceId = source,
                EventId = eventId,
                TargetId = target,
                ActionId = actionId
            };
            lock (sync)
                bindings.Add(link);
            Save(c => c.WorldPropBinding.Add(new WorldPropBindingModel
            {
                Id = link.Id, SourceId = source, EventId = eventId, TargetId = target, ActionId = actionId
            }));
            log.Info($"{session.CharacterName} linked {from.Name} 0x{source:X} ({eventId}) → {to.Name} 0x{target:X} ({actionId}).");
            Achievements.Linked(session, Props.Find(source)?.PropId ?? 0, Props.Find(target)?.PropId ?? 0);   // linking goals 960-963
            return ResultOk;
        }
    }
}
