// Props.Network.cs: part of the partial class Props (main file: Props.cs).
//
// Packets to the clients: spawning props for a viewer, the name update, interaction info (what the cursor may pick),
// full prop data, removing a prop from a viewer, and the tint palette.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>
        /// Sends the tint palette, PropBase 0x17 <see cref="PropAvailableTintsReply"/> (at login, and whenever the build
        /// tray's tint tab asks: AvailableTintsRequest 0x18), with the recipient's guid in its u64.
        /// </summary>
        public static void SendTintList(Player session)
        {
            PropTintPalette palette = tintPalette.Value;
            session.Send(new PropAvailableTintsReply
            {
                Palette = new PropTintPalette
                {
                    PlayerGuid = session.PlayerGuid,
                    Success = palette.Success,
                    ErrorCode = palette.ErrorCode,
                    Unknown28 = palette.Unknown28,
                    Groups = palette.Groups,
                    Tints = palette.Tints
                }
            });
        }

        /// <summary>
        /// A new placed prop: streamed by its region (Props.Stream.cs) to the players holding it.
        /// </summary>
        private static void Broadcast(PlacedProp prop)
        {
            lock (sync)
                IndexLocked(prop);
            Show(prop);
        }

        /// <summary>
        /// Spawns props for one client, then flags the crafting stations among them as interactable in a single
        /// packet (the client then asks for their interaction info).
        /// </summary>
        private static void SendSpawns(Player session, IEnumerable<PlacedProp> spawns)
        {
            var flagging = new DynamicInteractionFlagging();
            foreach (PlacedProp prop in spawns)
            {
                // Story tools stay out of the world while their site plays (Props.PlayModeVisibility.cs, L20).
                if (HiddenFrom(session, prop))
                    continue;
                // A Respawn Point carries its enabled / disabled look (AnimationSelection 848 / 849).
                if (prop.PropId == StoryTools.RespawnPointProp)
                    prop.Spawn.SpawnAnimations = SpawnLook(prop);
                prop.Spawn.Enabled = !prop.Disabled;   // switched off from the prop menu: a pad / flinger stays off
                session.EnqueueMessage(prop.Spawn);
                ReleaseIfServerMoved(session, prop);   // a moving platform: the client must not keep it (Props.Platforms)
                if (!string.IsNullOrEmpty(prop.CustomName))
                    session.Send(PropNameUpdate(prop));
                if (!prop.Disabled)
                    PropEffects.Send(session, prop.PropId, prop.Spawn.Guid);
                StoryTools.SendStateTo(session, prop.Spawn.Guid);
                // Usable props, and the props this viewer may edit: the client only lets the cursor pick (right-click
                // menu, tint, edit tools) entities the server flagged and answered as interactable (editable ones
                // only while in build mode, see SendInteractionInfo).
                if (CraftingStations.StationForProp(prop.PropId) != 0 || Chests.Slots(prop.PropId) > 0 || StoryTools.IsClickable(prop.PropId)
                    || RewardChests.IsRewardChestProp(prop.PropId)
                    || StoryTools.IsClickLinked(prop.Spawn.Guid) || IsReadable(prop.Spawn.Guid)
                    || prop.PropId == 489 || Vaults.IsVaultProp(prop.PropId) || MayRearrange(session, prop))
                    flagging.Guids.Add(prop.Spawn.Guid);
            }
            if (flagging.Guids.Count > 0)
                session.EnqueueMessage(flagging);
        }

        /// <summary>
        /// PlayerUpdate 0x7C <see cref="PlayerUpdateUpdatePropName"/>: the prop entity's shown name (its custom name; an
        /// empty one shows the spawn's name text), see Props.MenuName.cs.
        /// </summary>
        private static PlayerUpdateUpdatePropName PropNameUpdate(PlacedProp prop) => PropNameUpdate(prop.Spawn.Guid, prop.CustomName ?? "");

        /// <summary>The 0x7C message for any name (the build menu's label, Props.MenuName.cs).</summary>
        private static PlayerUpdateUpdatePropName PropNameUpdate(ulong guid, string name) => new() { Prop = guid, Name = name ?? "" };

        /// <summary>Cursors.txt 10 cursor_interaction_generic.</summary>
        private const uint InteractionCursor = 10;

        /// <summary>
        /// Answers the client's InteractionInfoRequest: crafting stations, chests and the Spire's usable props are
        /// interactable, everything else not.
        /// </summary>
        public static void SendInteractionInfo(Player session, IEnumerable<ulong> guids)
        {
            var reply = new PlayerUpdateInteractionInfoReply();
            foreach (ulong guid in guids)
            {
                bool usable = StationAt(guid) != 0 || Chests.IsChest(guid) || Vendors.IsVendor(guid) || Spire.Usable(guid)
                    || IsMailbox(guid) || IsParlor(guid) || Vaults.IsVault(guid) || IsReadable(guid)
                    || WarpNetwork.IsCrystal(guid) || Outposts.Usable(guid) || LootChests.IsChest(guid)
                    || (Find(guid) is PlacedProp switchProp && StoryTools.IsClickable(switchProp.PropId)) || StoryTools.IsClickLinked(guid)
                    || RewardChests.IsRewardChest(guid)
                    || Creatures.IsInteractable(guid);
                // A prop the player may edit is pickable too (right-click menu, tint, move), without the highlight,
                // but only in build mode: outside it the client would show the interact / tool cursor on fences and
                // decorations that do nothing (user request 2026-10-13). RefreshEditable updates them on Tab.
                bool editable = !usable && BuildModeHolster.InBuildMode(session)
                    && Find(guid) is PlacedProp own && own.Placed && MayRearrange(session, own);
                uint cursor = usable ? InteractionCursor : 0;
                reply.Entries.Add(new PlayerUpdateInteractionInfoReply.Entry
                {
                    Guid = guid,
                    Type = usable || editable ? PlayerUpdateInteractionInfoReply.Interactable : PlayerUpdateInteractionInfoReply.None,
                    // Entity +0x4118; the client's default leaves a station out of reach.
                    Range = usable || editable ? StationRange : -1f,
                    // The gold / red highlight (InteractionProcessor highlighter FUN_143324bd0): the 0.589 client lights
                    // the nearest usable entity near the player (gold in reach, red out of reach); there is no
                    // mouse-only hover outline in this build. On for usable objects (user request 2026-10-13).
                    Outline = usable,
                    // Hovering a usable prop within reach shows the interaction cursor. Props that are only editable
                    // (fences, decorations) keep the normal cursor: they do nothing when used (user request 2026-10-13).
                    // Both cursor pairs the same (the interactable pair and the other one).
                    CursorInReach = cursor,
                    OtherCursorInReach = cursor
                });
            }
            if (reply.Entries.Count > 0)
                session.Send(reply);
        }

        /// <summary>
        /// Build mode toggled: re-sends the interaction info of the nearby props this player may edit, so they become
        /// pickable (build mode) or plain scenery (out of it) at once. The client applies a reply whether or not it
        /// asked (FUN_142ee6b90); type 0 clears the interactable state. About 48 bytes per prop.
        /// </summary>
        public static void RefreshEditable(Player session)
        {
            var guids = PlacedNear(session, EditableRefreshRange).Where(p => p.Placed && MayRearrange(session, p) && !HiddenFrom(session, p)
                    && Streams(session, p.Spawn.Guid))
                .Select(p => p.Spawn.Guid).ToList();
            if (guids.Count > 0)
                SendInteractionInfo(session, guids);
        }

        /// <summary>Metres: the client asks again about anything further away once it comes near.</summary>
        private const float EditableRefreshRange = 64f;

        /// <summary>How close a player must be to use a crafting station, in metres.</summary>
        private const float StationRange = 6f;

        /// <summary>
        /// Answers the client's FullCharacterDataRequest for a prop, and starts its owner's placement session if it
        /// was waiting for that.
        /// </summary>
        public static bool SendFull(Player session, ulong guid)
        {
            PlacedProp prop;
            lock (sync)
                prop = props.FirstOrDefault(p => p.Spawn.Guid == guid);
            if (prop == null)
                return false;

            session.EnqueueMessage(new PlayerUpdateLightweightToFullProp { TransientId = prop.Spawn.TransientId });
            bool replacing = prop.ReplacingBy != 0 && prop.ReplacingBy == session.PlayerGuid;
            if (prop.AwaitingPlacement && (replacing || (prop.ReplacingBy == 0 && session.PlayerGuid == prop.OwnerGuid)))
            {
                prop.AwaitingPlacement = false;
                byte flags = replacing ? PlacementFlagRestoreOnCancel
                    : prop.PaidByItem == 0 && !prop.Free && RecipeCost(prop.PropId) != null ? PlacementFlagRecycleOnCancel : (byte)0;
                session.Send(BuildPropData(session.PlayerGuid, prop, flags: flags));
            }
            return true;
        }

        /// <summary>
        /// Removes a prop from one viewer. Its light/fire effect is switched off first: the composite effect outlives
        /// the entity (seen after cancelling a placement: the prop vanished, its glowing wisps stayed).
        /// </summary>
        private static void SendRemove(Player session, PlacedProp prop)
        {
            PropEffects.Send(session, prop.PropId, prop.Spawn.Guid, on: false);
            session.EnqueueMessage(EntityPackets.Remove(prop.Spawn.Guid));
        }
    }
}
