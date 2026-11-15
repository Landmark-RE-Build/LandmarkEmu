// Props.Placement.cs: part of the partial class Props (main file: Props.cs).
//
// Putting props into the world: the build palette's placement session (BeginPlacement, the client's Save that confirms
// or moves a prop), placements from items, designs, admins and dev commands, the Starting Location replacement,
// unfinished placements, and the placement rules and refusal codes (build permission, site prop / chest / spawner
// limits, Play Mode).

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>Why a prop of a pasted copy or design was not placed (<see cref="PlaceDesignProp"/>).</summary>
        public enum DesignPropShortfall
        {
            /// <summary>Placed, or left out for a reason the player isn't told about (no model, no build permission).</summary>
            None,
            /// <summary>
            /// Neither a bag item of it nor the materials for it: VoxelConstruction 9 ZoneMissingPropList, client text
            /// Construction.SkippedProps 562273 "The following props were skipped because you lack sufficient resources
            /// or they were not found in your inventory:".
            /// </summary>
            Missing,
            /// <summary>
            /// No bag item of it and the recipe isn't known: VoxelConstruction 8 ZoneUnknownPropList, client text
            /// Construction.MissingPropKnowledge 576184 "You seem to be missing the required knowledge of one or more of
            /// the props included in this action:".
            /// </summary>
            Unknown
        }

        /// <summary>
        /// Places one prop of a pasted copy or design (TASKS 6.40). Live's rule, from the developers: a prop that
        /// already exists in your inventory can be placed, but without the recipe Build Mode or a design can't create
        /// one (hotfix 1 Apr 2016, P4462 — so with the recipe a design does
        /// create it), and designs use the prop items in the inventory even when the character lacks the recipe (13 Apr
        /// 2016, P4569). So, in order:
        /// <list type="number">
        /// <item>a bag item of the prop is used up (no recipe needed);</item>
        /// <item>else, when the player knows the prop's recipe (<see cref="RecipeBook.KnowsProp"/>) and holds its
        /// materials (<see cref="RecipeCost"/>), the materials are used up — the prop is then a recipe placement like
        /// one from the palette (<see cref="PlacedProp.PaidByItem"/> 0: Recycle returns the materials);</item>
        /// <item>else it is skipped: <see cref="DesignPropShortfall.Unknown"/> when it has a recipe the player doesn't
        /// know, <see cref="DesignPropShortfall.Missing"/> otherwise (recipe known but materials short, or a prop
        /// without a recipe and none in the bag). The caller lists them in the client's two skipped-props messages.</item>
        /// </list>
        /// The server's free-build setting (testing) places it for nothing, as it does palette placements. Returns the
        /// new prop's guid, or 0 when it wasn't placed (also when it has no model or the spot is not theirs to build on:
        /// <see cref="DesignPropShortfall.None"/>).
        /// </summary>
        public static ulong PlaceDesignProp(Player owner, DesignProp design, Vector3 position, Vector4 rotation, out DesignPropShortfall shortfall)
        {
            shortfall = DesignPropShortfall.None;
            if (!propModels.TryGetValue(design.PropId, out uint modelId) || !MayPlaceAt(owner, position, owner.ZoneId))
                return 0;
            var item = Inventory.ItemDefinitionManager.ItemsForProp(design.PropId)
                .SelectMany(d => owner.Inventory.Items.Where(i => i.ItemDefinitionId == d.Id && i.Count > 0))
                .FirstOrDefault();
            uint paidByItem = 0;
            if (item != null && owner.TakeItem(item.ItemDefinitionId, 1))
                paidByItem = item.ItemDefinitionId;
            else if (!FreeBuild)
            {
                List<(uint Item, uint Count)> cost = RecipeCost(design.PropId);
                if (cost == null)
                {
                    shortfall = DesignPropShortfall.Missing;      // only ever placed from a bag item
                    return 0;
                }
                if (!RecipeBook.KnowsProp(owner, design.PropId))
                {
                    shortfall = DesignPropShortfall.Unknown;
                    return 0;
                }
                if (!Pay(owner, design.PropId))
                {
                    shortfall = DesignPropShortfall.Missing;
                    return 0;
                }
            }
            PlacedProp prop = Create(owner, design.PropId, modelId, NameIdOf(design.PropId), position);
            prop.Spawn.Rotation = rotation;
            prop.Spawn.Scale = design.Scale;
            prop.Spawn.TintAlias = design.Tint ?? "";
            prop.CustomName = design.Name ?? "";
            prop.Text = design.Text ?? "";
            prop.PaidByItem = paidByItem;
            prop.Placed = true;
            Persist(prop);
            Broadcast(prop);
            Achievements.PropPlaced(owner, prop.PropId);
            if (Chests.Slots(prop.PropId) > 0 || IsSpawner(prop.PropId))
                PropLimits.Changed(prop.Zone, position);
            return prop.Spawn.Guid;
        }


        /// <summary>
        /// Furthest a prop can be put from the player; further targets (the cursor on the horizon) put it at their
        /// feet instead, nudged toward the target.
        /// </summary>
        private const float MaxPlaceDistance = 5f;

        /// <summary>How far below the player a prop waiting for its placement session is spawned (BeginPlacement).</summary>
        private const float PlacementSpawnDepth = 20f;

        /// <summary>
        /// Where a prop waiting for its placement session is spawned: <see cref="PlacementSpawnDepth"/> below the player,
        /// but inside the height of the player's build site (<paramref name="site"/>, local metres). The 0.695 cursor is
        /// valid only while the drop point is in the same site as the prop's position when the session opened
        /// (FUN_142fbd5f0 / FUN_142fc1950 compare FUN_142dbbf20 of tool +0x200, recorded by FUN_142fb19b0, with the
        /// cursor's; a 3-D box test), so a prop spawned below the site's box could never be put down: a player in the
        /// bottom 20 m of their site's box got a cursor that stayed red (trace/0695/phaseE3-deep.md F1). With less than
        /// 3 m of room below, the prop goes above the player instead, still in the site.
        /// </summary>
        internal static Vector3 PlacementSpawnPoint(Vector3 feet, (float MinY, float MaxY)? site)
        {
            float y = feet.Y - PlacementSpawnDepth;
            if (site is (float min, float max) && y < min + 1f)
            {
                y = min + 1f;
                if (feet.Y - y < 3f)
                    y = Math.Max(feet.Y, Math.Min(feet.Y + PlacementSpawnDepth, max - 1f));
            }
            return new Vector3(feet.X, y, feet.Z);
        }

        /// <summary>
        /// Places a temporary prop by using an item (the Cozy Campfire): it goes straight into the world near the aim
        /// point, isn't saved (the item's effect removes it again) and is returned as (guid, position).
        /// </summary>
        public static (ulong Guid, Vector3 Position) PlaceFromItem(Player owner, uint itemDefinitionId, Vector3 target)
        {
            Vector3 feet = owner.Position;
            Vector3 position = target;
            if (Vector3.Distance(target, feet) > MaxPlaceDistance)
            {
                Vector3 toward = new(target.X - feet.X, 0f, target.Z - feet.Z);
                position = toward.LengthSquared() > 0.01f ? feet + Vector3.Normalize(toward) * 2f : feet;
            }

            var definition = Inventory.ItemDefinitionManager.Get(itemDefinitionId);
            PlacedProp prop = Create(owner, 0, itemModels[itemDefinitionId], definition?.NameId ?? 0, position);
            prop.Placed = true;
            Broadcast(prop);
            return (prop.Spawn.Guid, position);
        }

        /// <summary>PlacePropById (Prop 0xED sub 0x12 {u32 prop id}): placing a prop from the build palette.</summary>
        public static void PlaceFromPalette(Player session, uint propId)
        {
            // The palette shows (and places from) the prop items the player carries: spend one of those when
            // there is one, else the prop's recipe materials.
            var owned = Game.Inventory.ItemDefinitionManager.ItemsForProp(propId)
                .SelectMany(d => session.Inventory.Items.Where(i => i.ItemDefinitionId == d.Id && i.Count > 0))
                .FirstOrDefault();
            if (owned != null)
                Game.Fixtures.Props.BeginPlacement(session, propId, owned.ItemDefinitionId, owned.Id);
            else
                Game.Fixtures.Props.BeginPlacement(session, propId);
        }

        /// <summary>
        /// The build palette asked to place a prop: spawn it for its owner and start the client's placement session
        /// (PropBase sub 2), which lets the player move it; the client then sends Save.
        /// </summary>
        public static PlacedProp BeginPlacement(Player owner, uint propId, uint paidByItem = 0, ulong paidByItemGuid = 0, bool free = false)
        {
            if (!propModels.TryGetValue(propId, out uint modelId))
            {
                log.Debug($"Placement of unknown prop {propId}.");
                return null;
            }
            // One Starting Location per site (TASKS 6.37): placing a second Starting Location picks up the one already
            // on the site and puts it on the cursor to move (hotfix 26 Apr 2016, P4818).
            if (propId == StoryTools.StartingLocationProp && paidByItem == 0
                && Claims.ClaimAt(owner.ZoneId, owner.Position) is ulong startSite
                && StartingLocationOn(owner.ZoneId, startSite) is PlacedProp existingStart)
                return BeginReplacement(owner, existingStart);
            if (paidByItem != 0 ? owner.Inventory.CountOf(paidByItem) == 0 : !free && !FreeBuild && !CanAfford(owner, propId))
            {
                log.Info($"{owner.CharacterName} tried to place prop {propId} without the materials or item for it.");
                return null;
            }
            if (paidByItem == 0 && !free && !FreeBuild && !RecipeBook.KnowsProp(owner, propId))
            {
                Chat.System(owner, "You haven't learned how to place that yet.");
                log.Info($"{owner.CharacterName} tried to place prop {propId} without knowing its recipe.");
                return null;
            }
            // Props go only where the player may build. The live server refused the request (PropBase sub 2, success
            // false): the client's placement handler (FUN_142f1ab30) then resets its placement state and animation
            // (FUN_142fe7780) and shows the error. Without the refusal the client was left holding a prop it could
            // neither move nor cancel.
            if (!MayPlaceAt(owner, owner.Position, owner.ZoneId))
            {
                owner.Send(PropAccessReply.Refusal(owner.PlayerGuid, NoClaimPermission));
                log.Info($"{owner.CharacterName} tried to place prop {propId} where they may not build.");
                return null;
            }
            if (PlacementRefusal(owner, propId) is (uint error, ulong detail))
            {
                owner.Send(PropAccessReply.Refusal(owner.PlayerGuid, error, detail));
                log.Info($"{owner.CharacterName} was refused prop {propId}: error {error}.");
                return null;
            }
            var definition = GameTables.PropDefs.GetEntry(propId);
            // Spawned out of the player's way: the client starts its placement session (FUN_142f1ab30 →
            // FUN_142f215a0) only after it has asked for and received the prop's full data, and until then the prop is
            // an ordinary solid entity — at the player's feet it pushed them up (2026-10-14). The session then moves it
            // with the cursor and Save sends the real transform, so where it first appears doesn't matter.
            PlacedProp prop = Create(owner, propId, modelId, definition?.NameStringId ?? 0,
                PlacementSpawnPoint(owner.Position, Claims.SiteHeightAt(owner.ZoneId, owner.Position)));
            prop.AwaitingPlacement = true;
            prop.PaidByItem = paidByItem;
            prop.PaidByItemGuid = paidByItemGuid;
            prop.Free = free && paidByItem == 0;
            // The placement session (FUN_142f1ab30) only takes a full prop; the client asks for the full data after
            // the spawn, and the session is started once that is sent (see SendFull).
            SendSpawns(owner, new[] { prop });
            log.Info($"{owner.CharacterName} is placing prop {propId} (model {modelId}).");
            return prop;
        }

        /// <summary>The newest placed Starting Location standing on a site (null: none).</summary>
        public static PlacedProp StartingLocationOn(uint zone, ulong site)
        {
            List<PlacedProp> starts;
            lock (sync)
                starts = props.Where(p => p.Placed && p.Zone == zone && p.PropId == StoryTools.StartingLocationProp).ToList();
            return starts.Where(p => Claims.ClaimAt(zone, new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z)) == site)
                .OrderByDescending(p => p.Spawn.Guid).FirstOrDefault();
        }

        /// <summary>
        /// Puts a placed prop back on a player's cursor as if it were a new placement (TASKS 6.37, the site's Starting
        /// Location). Same refusals as picking it with the prop tool (<see cref="Access"/>: 13 the site is in Play Mode,
        /// 10 no "Let's Decorate" there). The prop keeps its guid, so its Links and story state stay. The player's client
        /// gets it removed and spawned again: the placement session (FUN_142f1ab30 / 0.695 FUN_142fb9ba0) only takes a
        /// prop it has asked the full data of (see <see cref="BeginPlacement"/>), and <see cref="SendFull"/> then opens
        /// the session with the new-placement flag and <see cref="PlacementFlagRestoreOnCancel"/>, so Escape puts it back
        /// where it stood (and the client's restoring Save tells the server) instead of picking it up. Its moves are the
        /// ordinary Saves of a placed prop; other players see it settle (<see cref="Update"/>). Nothing is paid.
        /// </summary>
        private static PlacedProp BeginReplacement(Player player, PlacedProp prop)
        {
            Vector3 at = new(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            uint error = Claims.ClaimAt(prop.Zone, at) is ulong site && Claims.IsPlaying(site) ? SiteInPlayMode
                : !MayRearrange(player, prop) ? NoClaimPermission : 0u;
            if (error != 0)
            {
                player.Send(PropAccessReply.Refusal(player.PlayerGuid, error));
                log.Info($"{player.CharacterName} may not move the Starting Location 0x{prop.Spawn.Guid:X}: error {error}.");
                return null;
            }
            prop.ReplacingBy = player.PlayerGuid;
            prop.AwaitingPlacement = true;
            Respawn(player, prop);
            log.Info($"{player.CharacterName} placed another Starting Location: the site's one (0x{prop.Spawn.Guid:X}) goes on the cursor.");
            return prop;
        }

        /// <summary>
        /// Cancels a placement the player hasn't finished (a prop they own that isn't placed yet), as the client's own
        /// Escape would: the placement-start refusal (PropBase sub 2, success false) with error 0 makes the client
        /// reset its placement state silently (FUN_142f1ab30 → FUN_142fe7780; codes 4-8 / 10-13 show a message), then
        /// the prop goes away. Needed before a re-zone: re-zoning in the middle of a placement crashed the client in
        /// the ProxiedCharacter destructor (FUN_142dee1b0, entity +0x4998) — reproduced 2026-10-11 (scenario crashB).
        /// Returns whether there was one.
        /// </summary>
        /// <summary>
        /// Dev ("placeat x y z [yaw°]"): finishes the player's pending placement as the client's PropSave would, with the
        /// prop at that spot (local metres) — the client's own Save carries the cursor transform, which a harness without
        /// mouse input never moves (FinishPlaceObject then saves 0, 0, 0). Goes through <see cref="Save"/> unchanged.
        /// </summary>
        public static bool DevSavePending(Player owner, Vector3 at, float yawDegrees = 0f)
        {
            PlacedProp pending;
            lock (sync)
                pending = props.LastOrDefault(p => p.OwnerGuid == owner.PlayerGuid && !p.Placed);
            if (pending == null)
                return false;
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yawDegrees * MathF.PI / 180f);
            Save(owner, new PropSave
            {
                Unknown4 = 1,
                Prop = pending.Spawn.Guid,
                Position = new Vector4(at, 1f),
                Rotation = new Vector4(turn.X, turn.Y, turn.Z, turn.W),
                Scale = new Vector4(1f, 1f, 1f, 1f),
                PreviousPosition = pending.Spawn.Position,
                PreviousRotation = pending.Spawn.Rotation,
                PreviousScale = pending.Spawn.Scale
            });
            return true;
        }

        /// <summary>Is the player in the middle of a placement (a prop of theirs not placed yet, or one put back on their cursor)?</summary>
        public static bool HasPendingPlacement(Player session)
        {
            lock (sync)
                return props.Any(p => (p.OwnerGuid == session.PlayerGuid && !p.Placed) || p.ReplacingBy == session.PlayerGuid);
        }

        public static bool CancelPendingPlacement(Player session)
        {
            List<PlacedProp> pending, replacing;
            lock (sync)
            {
                pending = props.Where(p => p.OwnerGuid == session.PlayerGuid && !p.Placed).ToList();
                replacing = props.Where(p => p.ReplacingBy == session.PlayerGuid).ToList();
            }
            if (pending.Count == 0 && replacing.Count == 0)
                return false;
            session.Send(PropAccessReply.Refusal(session.PlayerGuid, 0));
            foreach (PlacedProp prop in pending)
                Remove(prop, null);
            // A placed prop put back on the cursor (BeginReplacement) just stays where it stood.
            foreach (PlacedProp prop in replacing)
            {
                prop.ReplacingBy = 0;
                prop.AwaitingPlacement = false;
            }
            log.Info($"{session.CharacterName}: unfinished placement of {pending.Count + replacing.Count} prop(s) cancelled (re-zone).");
            return true;
        }

        /// <summary>
        /// The player left the world (PlayerManager.Leave): a prop still on their cursor goes (it was never paid for: the
        /// first Save pays), a placed prop they had put back on the cursor (<see cref="BeginReplacement"/>) stays where it
        /// stands, and their prop edit session is dropped. Before 2026-10-18 nothing did this on a disconnect: the unplaced
        /// prop stayed in memory for good (one per disconnect mid-placement), HasPendingPlacement stayed true for the
        /// character (BuildModeHolster then never closed a bag placement's build mode, the next re-zone waited a second
        /// for a cancel), and a Starting Location left with ReplacingBy / AwaitingPlacement set opened the placement
        /// session on the cursor again whenever that player's client next asked for its full data (SendFull)
        /// (bughunt-build B7). Nothing is sent to the player who left. A newer session of the same character (a login
        /// that kicked this one) keeps its own placement.
        /// </summary>
        public static void LeftWorld(Player session)
        {
            if (PlayerManager.FindByGuid(session.PlayerGuid) is Player newer && newer != session)
                return;
            List<PlacedProp> pending, replacing;
            lock (sync)
            {
                pending = props.Where(p => p.OwnerGuid == session.PlayerGuid && !p.Placed).ToList();
                replacing = props.Where(p => p.ReplacingBy == session.PlayerGuid).ToList();
                editSessions.Remove(session.PlayerGuid);
            }
            foreach (PlacedProp prop in pending)
                Remove(prop, null);
            foreach (PlacedProp prop in replacing)
            {
                prop.ReplacingBy = 0;
                prop.AwaitingPlacement = false;
            }
            if (pending.Count + replacing.Count > 0)
                log.Info($"{session.CharacterName} left with {pending.Count + replacing.Count} unfinished placement(s): dropped.");
        }

        /// <summary>
        /// Puts a prop straight into the world at an offset from the player (dev command).
        /// </summary>
        public static ulong PlaceNear(Player owner, uint propId, Vector3 offset)
        {
            if (!propModels.TryGetValue(propId, out uint modelId))
                return 0;
            var definition = GameTables.PropDefs.GetEntry(propId);
            PlacedProp prop = Create(owner, propId, modelId, definition?.NameStringId ?? 0,
                owner.Position + offset);
            prop.Placed = true;
            Persist(prop);
            Broadcast(prop);
            if (Chests.Slots(propId) > 0 || IsSpawner(propId))
                PropLimits.Changed(owner.ZoneId, owner.Position + offset);
            return prop.Spawn.Guid;
        }

        /// <summary>
        /// Linking Area hook (TASKS 2.33): the Linking Area prop (1590, the server-side setting
        /// <c>GameScripting.PropNpcDefinitionId</c>) that stands for a trigger volume made with the Area Tool. It is placed
        /// at the box centre with the box size as its scale (the model is a unit cube: the tool reads the box back as
        /// position ± scale / 2, 0.695 FUN_143739860) and carries the area guid in its spawn. Free: the tool has no cost
        /// path. Persisted and shown to everyone on the landscape. Returns null when the prop has no model.
        /// </summary>
        public static PlacedProp PlaceLinkingArea(Player owner, Vector3 centre, Vector4 rotation, Vector3 size, ulong areaGuid)
        {
            uint propId = StoryTools.LinkingAreaProp;
            if (!propModels.TryGetValue(propId, out uint modelId))
                return null;
            var definition = GameTables.PropDefs.GetEntry(propId);
            PlacedProp prop = Create(owner, propId, modelId, definition?.NameStringId ?? 0, centre);
            prop.Free = true;
            prop.Placed = true;
            prop.Spawn.Rotation = rotation;
            prop.Spawn.Scale = new Vector4(size, 1f);
            prop.Spawn.AreaGuid = areaGuid;
            Persist(prop);
            Broadcast(prop);
            return prop;
        }

        /// <summary>
        /// Linking Area hook (TASKS 2.33): a Linking Area prop whose box was changed through its area (UpdateDefinition)
        /// rather than by moving the prop: everyone streaming it, its owner included, gets it again in its new place
        /// (and it is streamed by its new region). Rare (the old area window), so a despawn + spawn is fine.
        /// </summary>
        public static void RespawnLinkingArea(PlacedProp prop)
        {
            Persist(prop);
            Reconcile(prop, respawn: true);
        }

        /// <summary>Puts a prop straight into the world at a local position on the owner's landscape.</summary>
        public static ulong PlaceAt(Player owner, uint propId, Vector3 position)
            => PlaceNear(owner, propId, position - owner.Position);

        /// <summary>
        /// Admin /prop (AdminCommandPacketSpawnProp 0x1E / 0x4EA, <see cref="AdminCommands.SpawnProp"/>): a free prop
        /// (no cost, no refund) at the position, rotation and scale the client computed (the ground under the admin's
        /// look-at point, facing the camera yaw), owned by the admin, persisted and shown to everyone on the landscape.
        /// Returns the guid, or 0 when the prop id has no model.
        /// </summary>
        public static ulong PlaceAdmin(Player owner, uint propId, Vector3 position, Vector4 rotation, Vector4 scale)
        {
            if (!propModels.TryGetValue(propId, out uint modelId))
                return 0;
            var definition = GameTables.PropDefs.GetEntry(propId);
            PlacedProp prop = Create(owner, propId, modelId, definition?.NameStringId ?? 0, position);
            prop.Free = true;
            prop.Placed = true;
            if (rotation != Vector4.Zero)
                prop.Spawn.Rotation = rotation;
            if (scale.X > 0f && scale.Y > 0f && scale.Z > 0f)
                prop.Spawn.Scale = scale;
            Persist(prop);
            Broadcast(prop);
            if (Chests.Slots(propId) > 0 || IsSpawner(propId))
                PropLimits.Changed(owner.ZoneId, position);
            return prop.Spawn.Guid;
        }

        /// <summary>
        /// Props go on a build site where the player has build permission ("This prop can be placed on your build
        /// site"): unclaimed land, open to mining and terrain edits, takes no props. Positions are landscape-local.
        /// </summary>
        private static bool MayPlaceAt(Player owner, Vector3 local, uint zone)
        {
            if (Claims.ClaimAt(zone, local) == null)
                return false;
            var global = TerrainEdits.ToGlobal(local);
            return Claims.MayEdit(owner.PlayerGuid, global.X, global.Y, global.Z, zone);
        }

        /// <summary>
        /// Placement errors (FUN_142f1ab30): 4 chest cap (with the cap), 5 rule failure (a reason text), 6 PropLocInvalid,
        /// 7 no-trade item, 8 rule set, 10 no claim permission, 11 chest holds soulbound items, 13 not in edit mode.
        /// </summary>
        private const uint LocationInvalid = 6, NoClaimPermission = 10;

        /// <summary>
        /// PropBase sub 2 refusing a placement: the header with success false, the error (u32) and a u64 (FUN_142f09c10),
        /// then the usual body, empty. +0x6c is set as in a granted placement so the client handles the reply.
        /// </summary>
        /// <summary>
        /// Placement refusal codes the client's placement session shows (FUN_142f1ab30, reply +0x24, detail +0x28):
        /// 4 chest limit ("Only [maxCount] chests can be placed", detail = the limit), 6 "You cannot put that there.",
        /// 7 soulbound item on someone else's site, 8 a second game table on a site, 10 no site permission, 11 chest with
        /// soulbound items on someone else's site, 12 site limit for a prop category (detail: category text id in the high
        /// half, limit in the low), 13 the site is in Play Mode.
        /// </summary>
        private const uint ChestLimitReached = 4, SecondGameTable = 8, CategoryLimitReached = 12, SiteInPlayMode = 13;
        /// <summary>PropCategory 93 "Chests" name text: the site's category limit (<see cref="PropLimits"/>).</summary>
        private const ulong ChestsCategoryName = 573121;
        /// <summary>
        /// Storage chests one account may have placed across all its sites; 0 = no account cap (WorldServer.json
        /// <c>ChestAccountCap</c>, Docker CHEST_ACCOUNT_CAP). Live's rule is the developer notes' per-site cap (21 March
        /// 2016: at most 50 chests per site, <see cref="Chests.MaxPerSite"/>) [P]; the per-account cap is
        /// only the wiki's reading (Chests: 50 chests per account) [W], so it is off by
        /// default (trace/0695/audit-wiki-gaps.md #9). The client has an error for each (4 "Only [maxCount] chests can be
        /// placed", 12 the category limit; FUN_142f1ab30), so both existed at some point [P]; which one live enforced in
        /// 2016 is not proven.
        /// </summary>
        private static int MaxChestsPerAccount =>
            Math.Max(0, WorldConfig.Current?.ChestAccountCap ?? 0);
        /// <summary>
        /// Props one build site may hold: the 0.695 client constant Claims.PropLimit (StringHashToValue.txt) is still
        /// 20,000, although the 25 May 2016 notes (P4195-P4198) speak of 100,000; the client's own number is kept.
        /// </summary>
        private const int MaxPropsPerSite = 20000;

        /// <summary>Creature spawners one build site may hold (25 May 2016, P4195-P4198: at most 125 creature spawners
        /// per site).</summary>
        public const int MaxSpawnersPerSite = 125;

        /// <summary>PropCategory 98 "Creatures" name text: the spawner limit's category (<see cref="PropLimits"/>).</summary>
        public const ulong CreaturesCategoryName = 573378;

        /// <summary>Whether a prop is a creature spawner (StoryTools' spawner kind).</summary>
        public static bool IsSpawner(uint propId) => StoryTools.KindOf(propId)?.Name == "creature spawner";

        /// <summary>Placed creature spawners standing inside a build site.</summary>
        public static int SpawnersOn(uint zone, ulong site)
        {
            List<PlacedProp> spawners;
            lock (sync)
                spawners = props.Where(p => p.Placed && p.Zone == zone && IsSpawner(p.PropId)).ToList();
            return spawners.Count(p => Claims.ClaimAt(zone, new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z)) == site);
        }

        /// <summary>
        /// The live server's placement rules beyond build permission, checked where the player stands (where the prop
        /// starts): the site is in Play Mode; a game table where the site already has one; the site's prop, chest and
        /// creature-spawner limits; the account's chest limit when the server owner set one. Null when the prop may be placed.
        /// </summary>
        private static (uint Error, ulong Detail)? PlacementRefusal(Player owner, uint propId)
        {
            ulong? site = Claims.ClaimAt(owner.ZoneId, owner.Position);
            if (site is ulong siteId)
            {
                if (Claims.IsPlaying(siteId))
                    return (SiteInPlayMode, 0);
                List<(ulong Guid, uint PropId, Vector3 Position, string Name)> onSite;
                lock (sync)
                    onSite = props.Where(p => p.Placed && p.Zone == owner.ZoneId)
                        .Select(p => (p.Spawn.Guid, p.PropId, new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z), ""))
                        .Where(p => Claims.ClaimAt(owner.ZoneId, p.Item3) == siteId).ToList();
                if (InstancedGames.IsGameTable(propId) && onSite.Any(p => InstancedGames.IsGameTable(p.PropId)))
                    return (SecondGameTable, 0);
                if (onSite.Count >= MaxPropsPerSite)
                    return (LocationInvalid, 0);
                // "You've reached the limit of [max] placeable props for category: Chests" (error 12; detail = category
                // name text in the high half, the limit in the low half; Prop.PickupErrorReachedClaimPropLimitCategory).
                if (Chests.Slots(propId) > 0 && onSite.Count(p => Chests.Slots(p.PropId) > 0) >= Chests.MaxPerSite)
                    return (CategoryLimitReached, (ChestsCategoryName << 32) | (uint)Chests.MaxPerSite);
                if (IsSpawner(propId) && onSite.Count(p => IsSpawner(p.PropId)) >= MaxSpawnersPerSite)
                    return (CategoryLimitReached, (CreaturesCategoryName << 32) | (uint)MaxSpawnersPerSite);
            }
            if (Chests.Slots(propId) > 0 && MaxChestsPerAccount is int accountCap && accountCap > 0)
            {
                var characters = Db.Characters.GetCharacters(owner.Account.Id)
                    .GetAwaiter().GetResult().Select(c => c.Id).ToHashSet();
                int chests;
                lock (sync)
                    chests = props.Count(p => p.Placed && characters.Contains(p.OwnerGuid) && Chests.Slots(p.PropId) > 0);
                if (chests >= accountCap)
                    return (ChestLimitReached, (ulong)accountCap);
            }
            return null;
        }

        /// <summary>
        /// PropBase 0xED Save (sub 3, <see cref="PropSave"/>): the owner confirmed where the prop goes: move it there,
        /// show it to everyone, and confirm with <see cref="PropSaveReply"/> (sub 4). A body too short for a save is
        /// only logged.
        /// </summary>
        public static void Save(Player owner, PropSave save)
        {
            if (save.Truncated)
            {
                log.Warn($"Short prop save from {owner.CharacterName}: {BitConverter.ToString(save.Tail)}");
                return;
            }
            ulong guid = save.Prop;
            Vector4[] vectors = save.Vectors;
            log.Debug($"Prop save from {owner.CharacterName}: guid 0x{guid:X} u32 {save.Unknown0} u8 {save.Unknown4} u32 {save.UnknownD} vectors "
                + string.Join(" ", vectors.Select(v => v.ToString())));

            PlacedProp prop;
            lock (sync)
                prop = props.FirstOrDefault(p => p.Spawn.Guid == guid);
            // The owner, or (for a placed prop) a visitor with "Let's Decorate" on its site, who may only move it
            // within decorate access.
            bool isOwner = prop != null && prop.OwnerGuid == owner.PlayerGuid;
            if (prop == null || (!isOwner && !(prop.Placed && MayRearrange(owner, prop))))
                return;
            if (prop.ReplacingBy == owner.PlayerGuid)
                prop.ReplacingBy = 0;   // the re-placement session is under way (its first Save), as a new one is placed

            var position = new Vector4(vectors[0].X, vectors[0].Y, vectors[0].Z, 1f);
            var target = new Vector3(position.X, position.Y, position.Z);
            // A placed prop stays in its build site: the 0.695 cursor is invalid once the drop point's site differs from
            // the one the session started in (FUN_142fbd5f0), so the client never sends a move into another site.
            bool leavesItsSite = prop.Placed && Claims.ClaimAt(prop.Zone, new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y,
                prop.Spawn.Position.Z)) != Claims.ClaimAt(prop.Zone, target);
            if ((isOwner ? !MayPlaceAt(owner, target, prop.Zone)
                : Claims.ClaimAt(prop.Zone, target) == null || !MayDecorateAt(owner, target, prop.Zone))
                || !PackAllows(prop, target) || leavesItsSite)
            {
                // SaveReply failure (FUN_142f1c7b0): "That object can not be placed there."; the gizmo stays open so
                // the player can move it back onto their site or cancel.
                owner.Send(new PropSaveReply { Player = owner.PlayerGuid, Success = false, ErrorCode = LocationInvalid, Prop = guid });
                return;
            }
            bool wasPlaced = prop.Placed;
            // The client repeats Save while the placement gizmo is open; an unchanged one only needs its reply.
            bool changed = !wasPlaced || prop.Spawn.Position != position || prop.Spawn.Rotation != vectors[1]
                || prop.Spawn.Scale != vectors[2];
            if (wasPlaced && changed)
            {
                EditSession editing;
                lock (sync)
                    editSessions.TryGetValue(owner.PlayerGuid, out editing);
                if (editing != null && editing.Guid == guid)
                    Building.RememberPropMove(owner, editing, guid, editing.Start, new Transform(position, vectors[1], vectors[2]));
            }
            prop.Spawn.Position = position;
            prop.Spawn.Rotation = vectors[1];
            prop.Spawn.Scale = vectors[2];
            // First save of a palette placement uses up the item (unless the server allows free building).
            // A prop placed from an inventory item always uses that item up.
            if (!wasPlaced && Chests.Slots(prop.PropId) > 0 && Claims.ClaimAt(owner.ZoneId, new Vector3(position.X, position.Y, position.Z)) is ulong site
                && CountChestsOn(owner.ZoneId, site) >= Chests.MaxPerSite)
            {
                // At most 50 chests per site (update notes, 21 March 2016).
                Chat.System(owner, $"A build site can hold at most {Chests.MaxPerSite} chests.");
                return;
            }
            // A chest that still holds items is taken as that very item, and its contents move into the new chest.
            bool carried = !wasPlaced && prop.PaidByItemGuid != 0 && Chests.HasItems(prop.PaidByItemGuid);
            if (carried)
            {
                var removed = owner.Inventory.RemoveFrom(prop.PaidByItemGuid, 1);
                if (removed == null)
                    return;
                owner.EnqueueMessage(new ClientUpdateItemDelete { Guid = prop.PaidByItemGuid });
                Chests.Move(prop.PaidByItemGuid, prop.Spawn.Guid);
            }
            else if (!wasPlaced && (prop.PaidByItem != 0 ? !TakePlacementItem(owner, prop)
                    : !prop.Free && !FreeBuild && !Pay(owner, prop.PropId)))
            {
                log.Info($"{owner.CharacterName} no longer has the materials or item for prop {prop.PropId}.");
                return;
            }
            prop.Placed = true;
            // First Save settles a bag placement's mark; build mode stays open while the gizmo can still move it
            // (BuildModeHolster.PlacementSettled — closing on first Save tore the ghost down mid-positioning).
            if (!wasPlaced)
                BuildModeHolster.PlacementSettled(guid);
            // Props To You "Place the Starting Location prop" (1313): every site gets one by itself (EnsureStartingLocation),
            // so moving it is the placement a player makes (the 7 Jun 2016 "Props to You" fix; audit-equipment-goals F4).
            if (wasPlaced && changed && prop.PropId == StoryTools.StartingLocationProp)
                Achievements.PropPlaced(owner, prop.PropId);
            if (!wasPlaced)
            {
                Achievements.PropPlaced(owner, prop.PropId);
                FirstTimeEvents.PropPlaced(owner, prop.PropId);   // story-tool help pages (moment inferred, Spec 2)
                // A duplicate takes its original's settings now that it exists (TASKS 6.30); the original may be gone.
                if (prop.DuplicateOf != 0)
                {
                    int copied = PropSettings.CopySettings(prop.DuplicateOf, prop.Spawn.Guid, prop.PropId);
                    if (copied > 0)
                        log.Info($"{owner.CharacterName}: duplicate 0x{prop.Spawn.Guid:X} took {copied} setting(s) of 0x{prop.DuplicateOf:X}.");
                    prop.DuplicateOf = 0;
                }
                if (Chests.Slots(prop.PropId) > 0 || IsSpawner(prop.PropId))
                    PropLimits.Changed(prop.Zone, new Vector3(position.X, position.Y, position.Z));
                log.Info($"{owner.CharacterName} placed prop {prop.PropId} (paid with {(carried ? "a carried chest" : prop.PaidByItem != 0 ? $"item {prop.PaidByItem}" : FreeBuild ? "nothing (free build)" : "its recipe materials")}).");
                // A mover's spawner (Translocation Pad, Flinger, Magical Platform …) becomes its pack's parts (TASKS E.1).
                if (PackOf(prop.PropId) != 0 && ExpandPack(owner, prop).Count > 0)
                {
                    owner.Send(new PropSaveReply { Player = owner.PlayerGuid, Success = true, Prop = guid });
                    return;
                }
            }
            if (changed)
            {
                Persist(prop);
                if (wasPlaced)
                {
                    prop.MovedAt = GameClock.UtcNow;
                    prop.MovedBy = owner.PlayerGuid;
                }
                // Linking Area hook: the Area Tool edits a box by moving / scaling its prop and saving it (0.695
                // FUN_143739440), so the area's shape follows the prop (TASKS 2.33).
                if (prop.PropId == StoryTools.LinkingAreaProp)
                    AreaDefinitions.PropSaved(prop);
            }
            // A new placement: streamed to the players holding its region (the owner has it already, from BeginPlacement).
            if (!wasPlaced)
            {
                lock (sync)
                    IndexLocked(prop);
                MarkStreamed(owner, prop);
                Show(prop, except: owner);
            }

            // Handler FUN_142f1c7b0: follow-up 0 = done (a non-zero value starts a follow-up step, FUN_142f1aa00).
            owner.Send(new PropSaveReply { Player = owner.PlayerGuid, Success = true, FollowUp = 0, Prop = guid });
        }
    }
}
