// Props.Removal.cs: part of the partial class Props (main file: Props.cs).
//
// Props leaving the world: pick up, recycle and delete from the prop menu and what each gives back, despawns, a lapsed
// or deleted site's props (stowed, returned, refunded as materials), the selection tool's delete / cut, and the dev
// clear.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>Dev "propremove &lt;guid&gt;": deletes a placed prop without its owner online (no refund).</summary>
        public static void DevRemove(ulong guid) => Despawn(guid);

        /// <summary>Removes a placed prop for everyone, without refund (temporary props: a summoned repair bot, a campfire).</summary>
        public static void Despawn(ulong guid)
        {
            PlacedProp prop = Find(guid);
            if (prop != null)
                Remove(prop, null);
        }

        /// <summary>
        /// The three ways a placed prop leaves the world from the prop menu (RadialMenuButtons menu 1, both builds; the Lua
        /// natives in luabind_695.tsv 1333 / 1341 / 1342):
        /// <list type="bullet">
        /// <item>"Delete" (row 3, text 557190, Prop.DeleteObject → confirmation "Prop.DeleteConfirmation" → FUN_142fb6740
        /// mode 2): PropBase 0x07 Delete {u64 prop}. Nothing comes back.</item>
        /// <item>"Send to Inventory" (row 17, text 559201, Prop.PickUpObject FUN_1435fade0 → FUN_142fb66a0 → FUN_142fb6740
        /// mode 1): PropBase 0x05 PickUp {u64 prop, u8 0}. <see cref="Refund.AsPlaced"/>.</item>
        /// <item>"Recycle" (row 64, text 569162, Prop.DisassembleObject FUN_1435fae40 → FUN_142fb63e0 → FUN_142fb6740
        /// mode 3): the same PickUp with u8 <b>1</b>. <see cref="Refund.AsMaterials"/>. 0.589 sends the same
        /// (FUN_143548cc0 → FUN_142f17530 → FUN_142f17890, u8 1; Send to Inventory u8 0).</item>
        /// </list>
        /// A cancelled new placement sends one of the two pick-ups as well (<see cref="PlacementFlagRecycleOnCancel"/>).
        /// </summary>
        public enum Refund
        {
            /// <summary>Nothing back (Delete, a despawn).</summary>
            None,
            /// <summary>
            /// What paid for it: the bag item it was placed from, or for a prop that only exists as an item, that item; a
            /// prop paid with recipe materials gives its materials (so undoing or cancelling a placement is free, and
            /// materials never turn into prop items). <b>Inferred</b> for the material case: live's Send to Inventory on
            /// a recipe prop isn't documented (the wiki's prop menu lists Recycle; P4870 speaks against turning props
            /// into items).
            /// </summary>
            AsPlaced,
            /// <summary>
            /// The prop's recipe materials, "all ... no loss" (wiki Prop / Build Mode; trace/systems/building.md), with a
            /// loot notice per material (hotfix 11 May 2016, P5344: "When a prop is recycled, you will see what resources
            /// you got back in the loot window"). A prop without a recipe gives its item.
            /// </summary>
            AsMaterials
        }

        /// <summary>
        /// Client text Chest.PickupErrorHasItems 560928 "Can't pick up chest. Please clear out items first." (no client
        /// code shows it: a server message, trace/code-strings.md).
        /// </summary>
        private const string ChestHasItemsKey = "Chest.PickupErrorHasItems";

        /// <summary>
        /// PickUp (PropBase 0x05 {u64 prop, u8 recycle}) or Delete (0x07 {u64 prop}) of a placed prop (see
        /// <see cref="Refund"/> for what each gives back). Answered with PickUpReply (0x06) or DeleteReply (0x08): u64
        /// player, bool success, u32 error, u64 prop guid. PickUpReply errors the client shows (0.695 FUN_142fba9f0 case
        /// 6; 0.589 FUN_142f1b980): 3 inventory full, 6 PropLocInvalid, 7 no-trade item, 9 vendor still has stock, 10 no
        /// permission, 11 chest with soulbound items, 13 the site is in Play Mode, 14 a loot chest that paid out; 0 shows
        /// nothing.
        /// <para>
        /// Chests (TASKS 6.41): chests can't be reclaimed on purpose, since they may hold items (hotfix 26 Apr
        /// 2016, P4853, answering a report that the right-click menu had no reclaim for chests, forum thread 56901). So
        /// the prop
        /// menu offers no Recycle for chests (<see cref="OffersRecycle"/>) and a recycle request for one is answered as
        /// Send to Inventory; a chest that holds items is not picked up at all, with the live server's own text
        /// <see cref="ChestHasItemsKey"/> (and error 0, so the client adds nothing). Deleting a full chest stays refused.
        /// </para>
        /// </summary>
        public static void PickUp(Player owner, ulong guid, bool delete, bool recycle = false)
        {
            PlacedProp prop;
            lock (sync)
                prop = props.FirstOrDefault(p => p.Spawn.Guid == guid);
            // Client pick-up errors (FUN_142f1b980): 9 vendor still has stock ("Prop.PickUpErrorVendorInventoryNotEmpty"),
            // 10 no permission, 13 the site is in Play Mode. Who may: see MayRemove (the owner, or Ultimate Power on the
            // site; not "Let's Decorate", which only moves props).
            bool stocked = prop != null && prop.PropId == Vendors.VendorProp && Vendors.HasStock(guid);
            Vector3 at = prop == null ? default : new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            ulong? site = prop == null ? null : Claims.ClaimAt(prop.Zone, at);
            bool playing = site is ulong siteId && Claims.IsPlaying(siteId);
            bool allowed = prop != null && MayRemove(owner, prop);
            // A reward chest that has given out items can't be picked up (0.695 FUN_142fba9f0 case 6: error 0xE →
            // "You cannot pickup a loot chest that has already given out items!"); deleting it stays allowed (no client
            // error exists for delete; spec-reward-chests.md §5.7).
            bool paidOut = !delete && prop != null && RewardChests.HasPaidOut(guid, prop.PropId);
            bool full = prop != null && Chests.HasItems(guid);
            bool ok = allowed && !playing && !full && !stocked && !paidOut;
            Refund mode = delete ? Refund.None
                : recycle && prop != null && Chests.Slots(prop.PropId) == 0 ? Refund.AsMaterials : Refund.AsPlaced;
            List<(uint Item, uint Count)> returned = null;
            if (ok)
            {
                RemoveOtherParts(prop);   // a mover's other parts go with it (Props.Movers)
                returned = Remove(prop, delete ? null : owner, mode);
            }
            else if (allowed && !playing && full)
            {
                if (delete)
                    Chat.System(owner, "Empty the chest before deleting it.");
                else
                    SystemMessages.ShowKey(owner, ChestHasItemsKey);
            }
            // PickUpReply 6 / DeleteReply 8 (0.695 FUN_142fa8940, dispatcher FUN_142fba9f0 cases 6 / 8): the error only
            // when refused.
            uint error = ok ? 0u : stocked ? 9u : playing ? SiteInPlayMode : !allowed ? NoClaimPermission
                : paidOut ? RewardChests.PartialLootChestError : 0u;
            if (delete)
                owner.Send(new PropDeleteReply { Player = owner.PlayerGuid, Success = ok, ErrorCode = error, Prop = guid });
            else
                owner.Send(new PropPickUpReply { Player = owner.PlayerGuid, Success = ok, ErrorCode = error, Prop = guid });
            // The loot window: one LootNotification per material a recycle gave back (P5344).
            if (mode == Refund.AsMaterials && returned != null)
                foreach ((uint item, uint count) in returned)
                    LootPinatas.Notify(owner, item, count);
            log.Info($"{owner.CharacterName} {(delete ? "deleted" : recycle ? "recycled" : "picked up")} prop 0x{guid:X}: "
                + $"{(ok ? "ok" : "refused")}{(returned is { Count: > 0 } ? $", back: {string.Join(", ", returned.Select(r => $"{r.Count} x {r.Item}"))}" : "")}.");
        }

        /// <summary>
        /// Does the prop menu offer "Recycle" (RadialMenuButtons row 64) for this prop? Props with a recipe give their
        /// materials back (wiki Prop: the menu's "Recycle"), except chests (P4853, see <see cref="PickUp"/>).
        /// </summary>
        public static bool OffersRecycle(ulong guid)
            => Find(guid) is PlacedProp prop && !GivesNothingBack(prop) && Chests.Slots(prop.PropId) == 0
               && RecipeCost(prop.PropId) is { Count: > 0 };

        /// <summary>
        /// Does the prop menu offer "Send to Inventory" (row 17)? For props that come back as an item: placed from a bag
        /// item (<see cref="PlacedProp.PaidByItem"/>, stored since the claim-inventory migration; older props have 0), or
        /// props that only exist as items (no
        /// recipe), and chests (live's only way to take one back, P4853). Free props (Starting Location, game markers)
        /// keep it so they can still be taken away. <b>Inferred</b> split: live's server chose the buttons; the wiki lists
        /// Recycle for recipe props.
        /// </summary>
        public static bool OffersSendToInventory(ulong guid)
            => Find(guid) is not PlacedProp prop || prop.PaidByItem != 0 || GivesNothingBack(prop)
               || Chests.Slots(prop.PropId) > 0 || RecipeCost(prop.PropId) is not { Count: > 0 };

        /// <summary>Picks up every prop an owner placed inside a local-space box (their build site going away).</summary>
        /// <summary>Zone of props packed away from a lapsed build site (no landscape: nobody sees them).</summary>
        public const uint StowedZone = 0;

        /// <summary>
        /// A lapsed site's props (an offline owner's, inside the box), TASKS 6.39. deleting a site, or losing it to
        /// upkeep, gives its props back as materials rather than as items in the overflow (hotfix 26 Apr 2016,
        /// P4870): every prop leaves the world and its materials (<see cref="Refund.AsMaterials"/>) are added to
        /// <paramref name="resources"/> for the expiry mail (<see cref="SiteContents.Pack"/>). Chests that hold items
        /// can't be emptied without their owner online, so they alone are kept, in the database too, on
        /// <see cref="StowedZone"/> until the owner opens their Build Site Contents (<see cref="Unstow"/>). Free placements
        /// (Starting Location, game markers) just go. Returns how many props left the site.
        /// </summary>
        public static int StowInBox(ulong ownerGuid, Vector3 min, Vector3 max, uint zone, List<(uint Item, uint Count)> resources)
        {
            List<PlacedProp> inside;
            lock (sync)
                inside = props.Where(p => p.OwnerGuid == ownerGuid && p.Placed && p.Zone == zone
                    && p.Spawn.Position.X >= min.X && p.Spawn.Position.X <= max.X
                    && p.Spawn.Position.Y >= min.Y && p.Spawn.Position.Y <= max.Y
                    && p.Spawn.Position.Z >= min.Z && p.Spawn.Position.Z <= max.Z).ToList();
            int count = inside.Count;
            // Free placements (the Starting Location, game markers) are not packed: they just go with the site.
            foreach (PlacedProp free in inside.Where(GivesNothingBack).ToList())
            {
                Remove(free, null);
                inside.Remove(free);
            }
            // Everything but full chests: its materials go into the mail. A mover pack goes as a whole and is refunded once,
            // as its spawner (as a pick-up, RemoveOtherParts): every part refunds the spawner's materials (ReturnOf uses
            // PackSpawner), so refunding each part paid a Magical Platform back three times and a Translocation Pad pair
            // twice (bughunt-build B1).
            var packs = new HashSet<ulong>();
            foreach (PlacedProp prop in inside.Where(p => !Chests.HasItems(p.Spawn.Guid)).ToList())
            {
                inside.Remove(prop);
                if (prop.PackGroup != 0 && !packs.Add(prop.PackGroup))
                    continue;   // gone with the first part of its pack
                resources.AddRange(ReturnOf(prop, Refund.AsMaterials));
                RemoveOtherParts(prop);
                Remove(prop, null);
            }
            foreach (PlacedProp prop in inside)
            {
                Hide(prop);
                lock (sync)
                    prop.Zone = StowedZone;
            }
            var ids = inside.Select(p => p.Spawn.Guid).ToHashSet();
            if (ids.Count > 0)
                Db.World.Save(c =>
                {
                    foreach (WorldPropModel stored in c.WorldProp.Where(p => ids.Contains(p.Id)))
                        stored.ZoneId = StowedZone;
                }).ContinueWith(t => log.Error(t.Exception, "Failed to stow props."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            return count;
        }

        /// <summary>
        /// Build Site Contents opened: every stowed prop leaves for good and its materials go to the owner (P4870: props
        /// as materials, <see cref="Refund.AsMaterials"/>); a chest's contents go to the overflow tab (wiki Chests: on a
        /// lost site the chest's items go to the overflow inventory). Props stowed before
        /// 2026-10-16 (any kind, not only chests) are handled the same way. Returns how many.
        /// </summary>
        public static int Unstow(Player owner)
        {
            List<PlacedProp> stowed;
            lock (sync)
                stowed = props.Where(p => p.OwnerGuid == owner.PlayerGuid && p.Zone == StowedZone).ToList();
            foreach (PlacedProp prop in stowed)
            {
                if (Chests.HasItems(prop.Spawn.Guid))
                    Chests.EmptyToOverflow(prop.Spawn.Guid, owner);
                List<(uint Item, uint Count)> back = Remove(prop, owner, Refund.AsMaterials);
                log.Info($"{owner.CharacterName}: stowed prop {prop.PropId} back as {string.Join(", ", back.Select(b => $"{b.Count} x {b.Item}"))}.");
            }
            return stowed.Count;
        }

        /// <summary>
        /// The owner deleted their site (Claims.Delete, owner online on its landscape): every prop of theirs inside the
        /// box leaves and comes back as materials (P4870 props come back as materials, not overflow items; <see
        /// cref="Refund.AsMaterials"/>); chests' contents go to the overflow tab.
        /// Returns how many props, and adds what came back to <paramref name="returned"/>.
        /// </summary>
        public static int ReturnInBox(Player owner, Vector3 min, Vector3 max, uint zone, List<(uint Item, uint Count)> returned = null)
        {
            List<PlacedProp> inside;
            lock (sync)
                inside = props.Where(p => p.OwnerGuid == owner.PlayerGuid && p.Placed && p.Zone == zone
                    && p.Spawn.Position.X >= min.X && p.Spawn.Position.X <= max.X
                    && p.Spawn.Position.Y >= min.Y && p.Spawn.Position.Y <= max.Y
                    && p.Spawn.Position.Z >= min.Z && p.Spawn.Position.Z <= max.Z).ToList();
            // A mover pack goes as a whole and is refunded once, as its spawner (see StowInBox; bughunt-build B1). The
            // removal is not inside "returned?.AddRange(...)": with no list given, that skipped the removal itself.
            var packs = new HashSet<ulong>();
            foreach (PlacedProp prop in inside)
            {
                if (prop.PackGroup != 0 && !packs.Add(prop.PackGroup))
                    continue;   // gone with the first part of its pack
                RemoveOtherParts(prop);
                List<(uint Item, uint Count)> back = Remove(prop, owner, Refund.AsMaterials);
                returned?.AddRange(back);
            }
            return inside.Count;
        }

        /// <summary>
        /// The Selection tool's Delete key and Cut (Building.HandleDeleteOrCut): every placed prop standing in the box that
        /// the player may remove (<see cref="MayRemove"/>) comes back to them as materials ("DELETE will remove both props and
        /// voxels ... Resources for all deleted items are returned to you", "Cut props are refunded": the client's help page
        /// Tools_Large.html; P2954; P0036 props must be refunded, not lost); a chest comes back as itself, as a recycle gives it.
        /// Left standing, as a pick-up leaves them: a chest that holds items, a reward chest that has paid out (PickUp error
        /// 0xE; it would come back as a fresh full chest), a vendor with stock, props on a site in Play Mode. A mover pack goes
        /// whole, refunded once. Returns how many props were taken down.
        /// <para>
        /// "Standing in the box": the prop's body point (2 cm up its own up axis from its pivot) inside the visible selection
        /// box by Building.HoldsProp's half-open rule (<see cref="StandingIn"/>, the same test as the copy's
        /// <see cref="InBox"/>), so a Cut takes down exactly the props it copied (and free placements, which a copy leaves
        /// out and which give nothing back).
        /// </para>
        /// </summary>
        public static int DisassembleInBox(Player player, Vector3 min, Vector3 max, uint zone)
        {
            List<PlacedProp> inside = StandingIn(zone, min, max);
            var packs = new HashSet<ulong>();
            int taken = 0;
            foreach (PlacedProp prop in inside)
            {
                if (!MayRemove(player, prop) || Chests.HasItems(prop.Spawn.Guid) || RewardChests.HasPaidOut(prop.Spawn.Guid, prop.PropId)
                    || prop.PropId == Vendors.VendorProp && Vendors.HasStock(prop.Spawn.Guid))
                    continue;
                Vector3 at = new(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
                if (Claims.ClaimAt(prop.Zone, at) is ulong site && Claims.IsPlaying(site))
                    continue;
                if (prop.PackGroup != 0 && !packs.Add(prop.PackGroup))
                    continue;   // gone with the first part of its pack
                RemoveOtherParts(prop);
                List<(uint Item, uint Count)> back = Remove(prop, player, Chests.Slots(prop.PropId) == 0 ? Refund.AsMaterials : Refund.AsPlaced);
                log.Info($"{player.CharacterName}: selection delete took down prop {prop.PropId} ({string.Join(", ", back.Select(b => $"{b.Count} x {b.Item}"))}).");
                taken++;
            }
            return taken;
        }

        /// <summary>Takes a prop out of the world (and the database); <paramref name="refundTo"/> gets its item back.</summary>
        /// <summary>Dev/testing: removes every prop a player owns (no refund). Returns how many.</summary>
        public static int DevClear(Player owner)
        {
            List<PlacedProp> mine;
            lock (sync)
                mine = props.Where(p => p.OwnerGuid == owner.PlayerGuid).ToList();
            foreach (PlacedProp prop in mine)
                Remove(prop, null);
            return mine.Count;
        }

        /// <summary>
        /// A prop placed for free: site game markers added from the game editor, the site's Starting Location (wiki: it
        /// costs no resources, and a new one can always be placed for free; every new site gets one,
        /// <see cref="Claims.EnsureStartingLocation"/>), and anything placed with <see cref="PlacedProp.Free"/> — unless it
        /// was placed from a bag item. Picking one up returns nothing, and a lapsed site's contents leave it out.
        /// </summary>
        private static bool GivesNothingBack(PlacedProp prop)
            => prop.PaidByItem == 0 && (prop.Free || InstancedGames.IsMarker(prop.PropId)
                || prop.PropId == StoryTools.StartingLocationProp);

        /// <summary>
        /// What a prop gives back when it leaves the world in <paramref name="mode"/> (see <see cref="Refund"/>): nothing
        /// for free placements (<see cref="GivesNothingBack"/>). Recipe materials are the PropRecipeComponentMaps
        /// components (<see cref="RecipeCost"/>), the same the palette charged.
        /// </summary>
        public static List<(uint Item, uint Count)> ReturnOf(PlacedProp prop, Refund mode)
        {
            var back = new List<(uint Item, uint Count)>();
            if (mode == Refund.None || GivesNothingBack(prop))
                return back;
            uint refundProp = prop.PackSpawner != 0 ? prop.PackSpawner : prop.PropId;   // a mover part: its spawner
            List<(uint Item, uint Count)> cost = RecipeCost(refundProp);
            uint itemForm = Inventory.ItemDefinitionManager.ItemsForProp(refundProp).FirstOrDefault()?.Id ?? 0;
            if (mode == Refund.AsPlaced)
            {
                uint item = prop.PaidByItem != 0 ? prop.PaidByItem : cost == null ? itemForm : 0;
                if (item != 0)
                {
                    back.Add((item, 1));
                    return back;
                }
            }
            if (cost != null)
                back.AddRange(cost.Where(c => c.Item != 0 && c.Count > 0));
            else if (itemForm != 0)
                back.Add((itemForm, 1));
            return back;
        }

        /// <summary>
        /// Takes a prop out of the world (and the database). <paramref name="refundTo"/> (when set) gets back
        /// <see cref="ReturnOf"/> the prop in <paramref name="mode"/>; returned is what they got. A chest's contents: when it
        /// comes back as its own item, the contents stay inside that item (<see cref="Chests.Move"/>); when it comes back
        /// as materials, they go to the overflow tab (<see cref="Chests.EmptyToOverflow"/>, as the wiki's lost-site chests).
        /// </summary>
        private static List<(uint Item, uint Count)> Remove(PlacedProp prop, Player refundTo, Refund mode = Refund.AsPlaced)
        {
            lock (sync)
            {
                props.Remove(prop);
                byGuid.Remove(prop.Spawn.Guid);
            }
            // An unplaced prop going away is a cancelled placement (Escape, re-zone): build mode closes again if a bag
            // placement opened it (BuildModeHolster).
            if (!prop.Placed)
                BuildModeHolster.PlacementEnded(prop.Spawn.Guid);
            if (prop.Placed && (Chests.Slots(prop.PropId) > 0 || IsSpawner(prop.PropId)))
                PropLimits.Changed(prop.Zone, new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z));
            StoryTools.PropRemoved(prop.Spawn.Guid);
            PropSettings.PropRemoved(prop.Spawn.Guid);
            // Linking Area hook: a Linking Area's trigger volume goes with its prop (TASKS 2.33).
            if (prop.PropId == StoryTools.LinkingAreaProp)
                AreaDefinitions.PropRemoved(prop.Spawn.Guid);
            Hide(prop);   // the players streaming it (a prop still on its owner's cursor: the owner)
            ulong id = prop.Spawn.Guid;
            Db.World.Save(c =>
            {
                WorldPropModel stored = c.WorldProp.FirstOrDefault(p => p.Id == id);
                if (stored != null)
                    c.WorldProp.Remove(stored);
            }).ContinueWith(t => log.Error(t.Exception, $"Failed to delete prop 0x{id:X}."),
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            // Free placements give nothing back (no farming of free placements) unless placed from a bag item.
            var none = new List<(uint Item, uint Count)>();
            if (refundTo == null || !prop.Placed || mode == Refund.None)
                return none;
            List<(uint Item, uint Count)> back = ReturnOf(prop, mode);
            bool asItem = back.Count == 1 && back[0].Count == 1 && Inventory.ItemDefinitionManager.Get(back[0].Item)?.PropId == prop.PropId;
            if (Chests.HasItems(prop.Spawn.Guid))
            {
                if (asItem)
                {
                    // A chest coming back as its item keeps its contents inside it: its own (unstacked) item.
                    var single = refundTo.Inventory.AddSingle(back[0].Item);
                    if (single != null)
                    {
                        refundTo.SendItem(single, replace: false);
                        Chests.Move(prop.Spawn.Guid, single.Id);
                        return back;
                    }
                    // No free bag slot (an admin's claimItemToInventory: a player's own pick-up of a full chest is
                    // refused): the contents go to the overflow tab and the chest item with them below. Before, nothing
                    // was given and the contents stayed keyed to the removed prop: the chest and its items were lost.
                }
                Chests.EmptyToOverflow(prop.Spawn.Guid, refundTo);
            }
            foreach ((uint item, uint count) in back)
                refundTo.GiveItem(item, count);
            return back;
        }
    }
}
