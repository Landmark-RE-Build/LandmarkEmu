// ZoneIn.cs: zone entry after SendSelf (rewrite step H3b, B11; docs/refactor-plan.md "Handlers"): ClientIsReady, the
// rest of the initial world or the end of a re-zone with its arrival holds, and ClientFinishedLoading. Moved verbatim from
// Network/Handlers/Core/ZoneInHandler, which calls them; the captured bodies (hex literals, the PropBase dump) stay until
// the static-data and packet steps replace them here.

namespace LandmarkEmulator.WorldServer.Game.Sessions
{
    /// <summary>
    /// Zone entry after SendSelf: <see cref="ClientIsReady"/> (the rest of the initial world, or the end of a re-zone)
    /// and <see cref="ClientFinishedLoading"/>. The handlers are in Network/Handlers/Core/ZoneInHandler.
    /// </summary>
    public static class ZoneIn
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>How long a re-zone onto a Spire holds the zone-done flags while the deck's bodies build (see ClientIsReady).</summary>
        private const int SpireBodyMs = 6000;

        /// <summary>How long a re-zone into the air over placed props holds the flags (bodies took ≤2.9 s; ours).</summary>
        private const int PropBodyMs = 4000;

        /// <summary>
        /// Does the player arrive at least 1.5 m above the landscape's ground with a placed prop under them (within 4 m
        /// sideways, 12 m down)? Then they would stand on that prop, which has no body yet.
        /// </summary>
        private static bool ArrivesOverProps(Player session)
        {
            System.Numerics.Vector3 at = session.Position;
            if (TerrainHeights.HeightAt(at.X, at.Z, session.ZoneId) is not float ground || at.Y - ground < 1.5f)
                return false;
            return Game.Fixtures.Props.PlacedInBox(session.ZoneId, at - new System.Numerics.Vector3(4f, 12f, 4f),
                at + new System.Numerics.Vector3(4f, 0.5f, 4f)).Count > 0;
        }

        /// <summary>
        /// The end of a re-zone: the flags WaitForConfirmationPacket waits on, then the landscape's players, sites and
        /// props, and the arrival.
        /// </summary>
        private static void FinishZoneIn(Player session)
        {
            // The player can drop during an arrival hold (Spire / props, below); a dead session must not re-enter the
            // world (review 2026-10-18 #2).
            if (session.Disconnected)
                return;
            session.Send(new ClientUpdateDoneSendingPreloadCharacters());
            session.Send(new ZoneDoneSendingInitialData());
            // A session re-attached after a zone restart (WorldSession.OnReattach) joins the player list on its first
            // movement update, but an idle client sends none: it then stayed out of the list (invisible to others,
            // skipped by chat and commands) until it moved — seen 2026-10-16 on the split-stack test. Its re-zone
            // finishing here is the point it is back in the world.
            if (session.WorldReady && !Game.Sessions.PlayerManager.Snapshot().Contains(session))
                Game.Sessions.PlayerManager.Enter(session);
            Game.Sessions.PlayerManager.Reintroduce(session);
            // An admin's /setmodel look on the player's own, newly built character (SendSelf has no such field).
            Game.Characters.TemporaryAppearance.SendOwn(session);
            Game.World.Teleport.FinishRezone(session);
        }

        /// <summary>
        /// Runs <see cref="FinishZoneIn"/> after an arrival hold of <paramref name="ms"/>, for this re-zone only: when another
        /// re-zone has started since (<see cref="Player.RezoneSerial"/>), the hold is stale and does nothing — its
        /// zone-done flags and Reintroduce would land in the middle of that load, which can hang the client
        /// (docs/terrain.md), and its FinishRezone would end the newer re-zone early (review 2026-10-18 #3).
        /// </summary>
        private static void HoldZoneIn(Player session, int ms)
        {
            int serial = session.RezoneSerial;
            Game.World.Teleport.After(session, ms, () =>
            {
                if (session.RezoneSerial == serial)
                    FinishZoneIn(session);
                else
                    log.Info($"{session.CharacterName}: arrival hold of re-zone {serial} dropped (re-zone {session.RezoneSerial} started meanwhile).");
            });
        }

        /// <summary>
        /// ClientIsReady: the client has loaded SendSelf and is ready for the rest of the zone. Sent once per session:
        /// quick chat, "done sending preload characters", calculated stats and visible equipment, achievements and the
        /// activity list (captured from a live server), the health/resource records, the default loadout, the emote list,
        /// ZoneDoneSendingInitialData, zone details again (continent 406, its biome/shape/height-layer bitmaps), zone
        /// population, the welcome screen, experience, the prop tint list, ZoneCoordinateInfo (the zone origin), the
        /// character's default chest attachment, the movement version (1), client settings (help/shop URLs), the terrain
        /// manifest of cells this server changed (<see cref="TerrainStore.SendManifest"/>) and area
        /// definitions. Most of these bodies are captures that the client accepts as they are; they are replaced with real
        /// data as each system is built.
        /// </summary>
        public static void ClientIsReady(Player session)
        {
            if (session.ReadySent)
            {
                // Again after a re-zone (Game.World.Teleport.Rezone): zoning deleted every entity but the player (ClientBeginZoning,
                // FUN_142d1ccf0 case 8 → FUN_142d60340 [P]) and cleared three flags that WaitForConfirmationPacket
                // (FUN_142cc5120) waits on: preload done (ClientUpdateDoneSendingPreloadCharacters), initial zone data
                // complete (ZoneDoneSendingInitialData) and area definitions loaded.
                // Area definitions (SetDefinitions, 0xEA/1): the new landscape's trigger volumes (Linking Area boxes);
                // the client clears its list on it (Game.Games.AreaDefinitions).
                Game.Games.AreaDefinitions.SendAll(session);
                // The new voxel engine only starts streaming once it has the cell manifest (TerrainCell 0x0A sets its
                // "manifest received" flag, core +0x5a75, via FUN_143ed1000), so send it again.
                Game.Terrain.ZoneTerrain.SendManifest(session);
                // Each re-zone starts with no prop on the client (ClientBeginZoning deleted them; Teleport.RezoneNow forgot
                // the stream already): a hold whose FinishZoneIn never ran (Teleport.After drops it for a player who left)
                // must not leave props marked as sent (bandwidth audit R5).
                Game.Fixtures.Props.Forget(session);
                session.SpireSentEarly = false;
                // Arriving on a Spire: its props first, and the flags held SpireBodyMs, so the deck's collision bodies
                // exist before the client lets the player move. Frida, 2026-10-17 (re/hooks/physics, revisit1.jsonl):
                // the Spire props' bodies were built 2.7-4.4 s after the zone load (AddLightweightProp → model load →
                // FUN_1430aab50 / FUN_143d0c110 world add); where the landscape's terrain was already cached the client
                // dropped its loading screen sooner and the player fell through the not-yet-built deck (391), where the
                // terrain took longer the deck was ready (395 / 397 / 398) [P bodies and times; I that the hold covers a
                // slow PC]. The props are not sent again by Reintroduce (a duplicate guid is ignored, FUN_142f8a800).
                if (Game.World.Spire.Covers(session.ZoneId, session.Position.X, session.Position.Z))
                {
                    Game.World.Spire.Enter(session);
                    session.SpireSentEarly = true;
                    HoldZoneIn(session, SpireBodyMs);
                    return;
                }
                // The same for an arrival in the air over placed props (a Magical Platform, a walkway of props): the
                // re-zone deleted them and their bodies come back 2.5-2.9 s after the zone load (physics hook, round 71,
                // re/hooks/physics/logs/r71.jsonl: platform 0x20001CF and its docks) [P], while ClientIsReady lets the
                // player move at once, so a player put 1.5 m over a platform fell through it
                // (trace/0695/agent-platform-collision.md §3) [I strong]. The props go first and the flags wait.
                // Only those near the arrival (Props.ArrivalReach), not the whole landscape (~250 B a prop): the rest follow
                // the flags in Reintroduce, so the burst ahead of the flags can't push the deck's own props back in the
                // reliable queue during the hold (bandwidth audit 2026-10-18 R5).
                if (ArrivesOverProps(session))
                {
                    Game.Fixtures.Props.SendArrival(session);   // StreamIn (Reintroduce, or the stream hold's end) skips them
                    HoldZoneIn(session, PropBodyMs);
                    return;
                }
                FinishZoneIn(session);
                return;
            }

            session.ReadySent = true;
            // Tint definitions: the client replaces its tint table with these lists (FUN_142c6ec20 → FUN_143c113c0) and
            // builds the character-create / barbershop option lists. Empty lists left every tint blank (Game/Characters/ArtTints:
            // the ArtDataTintDefinitionManagerData model, serialized once for every login).
            session.Send(Game.Characters.ArtTints.Packet);
            Game.Construction.Palettes.Send(session);
            // T-KIRMMIN-WIRE-TIMING (logging only)
            session.Session.MarkClientIsReadyWireTiming();
            session.Send(QuickChatSendData.Live());
            session.Send(new ClientUpdateDoneSendingPreloadCharacters());
            session.SendCalculatedStats();
            // The character stats live sent at login (movement tuning; Game.Combat.CharacterStats, L162).
            Game.Combat.CharacterStats.SendOwn(session);
            // Saved chat bubble colours (only when not the client's defaults; Game.Social.ChatBubbleColor).
            Game.Social.ChatBubbleColor.SendOwn(session);
            Game.Combat.CasterInfo.SendTravelCasterInfo(session);
            foreach (var slotPacket in session.EquipmentSlotPackets())
                session.EnqueueMessage(slotPacket);
            // Achievement
            // Achievement
            Game.Progression.Achievements.SendInitial(session);
            session.Send(ActivityManagerProfileActivityList.Live());
            // EffectTagCompositeEffectsEnable (PlayerUpdate 0x1F): composite effects on (layout in the model).
            session.Send(new PlayerUpdateEffectTagCompositeEffectsEnable { Enabled = true });
            // Removed (2026-10-11): captured ResourcesBase sub 3 / sub 1 and EquipmentBase sub 1 bodies. Each names the
            // live capture's character (guid 0x4B561BAE72200691); the client applies them only to that entity / the local
            // player (FUN_143568b00, FUN_143568e40, FUN_142da4b10), so they were ignored. Real values come from
            // CharacterResources (sub 2) and the equipment slot updates.
            session.Send(LoadoutsDefaultLoadout.Live());
            Game.Characters.Emotes.SendCommandList(session);
            // GrapplingHookEquipped (Inventory 0x2D sub 0x18): the grappling hook flag, true (layout in the model).
            session.Send(new InventoryGrapplingHookEquipped());

            session.Send(new ZoneDoneSendingInitialData());
            // Zone Details are sent a second time for some reason in logs.
            session.Send(Game.World.Landscapes.ZoneDetailsOf(session.ZoneId));
            session.Send(new ClientUpdateZonePopulation());


            // (A captured "LoadWelcomeScreen" 0x60 body was sent here. 0.589 has no handler for 0x60: it falls past the
            // zone dispatcher's table to the fallback listeners, which all refuse it (probe secdispatch.js, 2026-10-12).
            // Dropped to save the bytes.)
            session.Send(ExperienceSetExperienceRanks.Live());
            Game.Fixtures.Props.SendTintList(session);
            session.Send(ZoneCoordinateInfo.Live());
            session.Send(new WorldDisplayInfo { Value = 0 });
            session.Send(new ClientUpdateMovementVersion { Version = 1 });
            // ClientSettings (0xE9): the help and shop addresses. The capture this replaced still pointed at PlanetSide 2's
            // site; they now lead to this server's own pages (Game.Economy.Store / WebPages).
            {
                string showcase = Game.WorldChannel.WorldChannelServices.Commerce.ShowcaseUrl;
                session.Send(new ClientSettings
                {
                    HelpUrl = $"{showcase}/#!/help",
                    ShopUrl = $"{showcase}/#!/marketplace",
                    ShopUrl2 = $"{showcase}/#!/marketplace",
                    Unknown0 = 1,
                    Unknown1 = false,
                });
            }


            // Our own manifest (cells this server changed); the live capture's cells have no data here.
            Game.Terrain.ZoneTerrain.SendManifest(session);
            // Area definitions (SetDefinitions, 0xEA/1): the landscape's trigger volumes made with the Area Tool (Linking
            // Area boxes, TASKS 2.33); an empty list for older clients, as before (Game.Games.AreaDefinitions).
            Game.Games.AreaDefinitions.SendAll(session);
            // Client preferences (BasePreferencePacket 0x03, Game.Characters.Preferences), where the live capture had it: the stored
            // document, else live's default (01000000 8e000000 <Root Version="1.0">…, the captured body this line used to
            // hold commented out). The client loads it and runs ChatManager:RestoreSavedChatWindows; without it the client
            // never saves or sends its chat windows. Once per login: a re-zone keeps the client's own copy.
            Game.Characters.Preferences.SendOwn(session);
            // The prop definition list (PropBase 0xED sub 0x0A, 354 KB, captured from live): u8 sub, u64, bool (1: no
            // u32 / u64 follow), u32 n = 1982, n × 0x68-byte entries {str model, u32 prop id, str internal name, str name,
            // f32, f32, u32 image set, u32, u32 flag, u32 model id} (agent-leads-sweep.md L52). Both clients read it with
            // the same code — 0.695 FUN_142faa9b0 (dispatcher part_0079 :39031, case 10) and 0.589 FUN_142f0bc80
            // (FUN_142f1b980 case 10 under 0xED) — and the dump parses to its last byte with it [P], so it goes to both
            // (it was 0.695-only before, on the wrong belief that 0.589 had no reader). The server reads it for prop models.
            // The body is made once from the prop-base definitions (Defs.PropBaseBody), the capture's bytes; the packet
            // (the PropListReply model with that body, PropBase 0xED sub 0x0A) is made once per definition snapshot and
            // the same ZonePacket goes to every session, so the 354 KB list is never written again per zone-in.
            session.Send(DefinitionStore.Derived("PropListReplyPacket", () => ZonePacket.Of(PropListReply.OfBodyWithSub(Defs.PropBaseBody))));
            session.Send(ActivityListOfActivities.Live());
        }

        /// <summary>
        /// ClientFinishedLoading: WaitForWorldReady is done and the client runs (FUN_142cc3050, run state 0x10 → 0x12), but
        /// its loading screen stays up until the terrain around it is ready, 15-25 s more on the dev world (ClientLoading
        /// 0x6C {0}, <see cref="Network.Handlers.PlayerUpdateHandler.HandleLoading"/>) [P]. The player enters the world on its next position update; it and the
        /// other players are shown to each other once the screen drops (PlayerManager.LoadingScreenLeft).
        /// </summary>
        public static void ClientFinishedLoading(Player session)
        {
            // The player is added on the first position update, so everyone else spawns this player where they
            // actually are.
            session.WorldReady = true;
            // A relog from build mode left the hotbar hidden until Tab: the client syncs its native build mode from
            // SendSelf (+0x286, off) at login (FUN_142c78ac0 -> FUN_1433bec40), which changes nothing when its tool
            // manager (kept across relogs) is already off, so the Lua HUD never hears HudStateManager:OnDisableBuildMode
            // and the ActionBar, resource bars and ability bar its OnEnableBuildMode hid stay hidden. Once per login
            // (not after a re-zone, where the player may still be building) the server runs that function itself; it
            // only shows those windows and hides the build mode widgets (UI/ScriptsBase.bin, re/tools/luadis.py).
            if (!session.BuildHudReset)
            {
                session.BuildHudReset = true;
                Game.ClientUi.ClientLua.RunCode(session, "if HudStateManager and HudStateManager.OnDisableBuildMode then HudStateManager:OnDisableBuildMode() end");
            }
        }
    }
}
