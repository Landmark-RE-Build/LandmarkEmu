// StoryTools.Execution.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// Running Links: raising an event, executing an action on a prop (the big action switch), Story Node activation and its
// creature's performance, kept creature poses, emote announcements, node text and questions, the IF Gate test, and the
// on / off and Logic Filter cog changes.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        /// <summary>Raises a prop's event: every Link from it runs its action.</summary>
        private static void Fire(Site site, Running source, uint eventId, Context ctx, int depth)
        {
            if (depth > MaxChain)
                return;
            foreach (WorldPropBindingModel link in LinksFrom(source.Guid, eventId))
                if (site.Props.TryGetValue(link.TargetId, out Running target))
                    Execute(site, target, link.ActionId, ctx, depth + 1);
        }

        /// <summary>Runs an action on a prop.</summary>
        private static void Execute(Site site, Running r, uint action, Context ctx, int depth)
        {
            Kind k = r.Kind;
            if (k.Toggle)
            {
                int i = Array.IndexOf(k.Actions, action);
                if (i is >= 0 and <= 2)
                {
                    // A locked door / gate / portcullis stays as it is.
                    if (r.Locked && k.LockEvents.Length > 0)
                        return;
                    SetOn(site, r, i == 0 || (i == 2 && !r.On), ctx, depth);
                    return;
                }
            }
            int li = Array.IndexOf(k.LockActions, action);
            if (li >= 0 && k.LockEvents.Length == 2)
            {
                bool locked = li == 0;
                if (r.Locked != locked)
                {
                    r.Locked = locked;
                    Fire(site, r, k.LockEvents[li], ctx, depth);
                }
                return;
            }
            switch (action)
            {
                case RewardChests.LootAction:
                    // "...Loot this chest": the chain's triggering player (and their group) loot it, locked or not (a
                    // Link is how builders deliver loot from locked chests, 57918 #7 [I]); no player in the chain:
                    // nothing [I]. "When this chest is looted..." runs only when someone got loot.
                    RewardChests.Loot(ctx.TriggerPlayer, r.Guid, () => Fire(site, r, RewardChests.LootedEvent, ctx, depth));
                    break;
                case 576358:                             // ...Open this chest.
                    if (!r.Locked)
                        Fire(site, r, 576464, ctx, depth);
                    break;
                case StartCog1: SetCogs(site, r, true, r.Cog2, ctx, depth); break;
                case StopCog1: SetCogs(site, r, false, r.Cog2, ctx, depth); break;
                case StartCog2: SetCogs(site, r, r.Cog1, true, ctx, depth); break;
                case StopCog2: SetCogs(site, r, r.Cog1, false, ctx, depth); break;
                case StartBoth: SetCogs(site, r, true, true, ctx, depth); break;
                case StopBoth: SetCogs(site, r, false, false, ctx, depth); break;
                case ToggleCog1: SetCogs(site, r, !r.Cog1, r.Cog2, ctx, depth); break;
                case ToggleCog2: SetCogs(site, r, r.Cog1, !r.Cog2, ctx, depth); break;
                case ToggleBoth: SetCogs(site, r, !r.Cog1, !r.Cog2, ctx, depth); break;
                case RollDice:
                    Fire(site, r, GameRandom.Shared.NextSingle() < DiceOdds(r) ? DiceWins : DiceLoses, ctx, depth);
                    break;
                case StartTimer:
                    if (!r.TimerRunning)
                    {
                        r.TimerRunning = true;
                        r.TimerEnds = GameClock.UtcNow + r.TimerLeft;
                        r.TimerContext = ctx;
                        Fire(site, r, TimerStarts, ctx, depth);
                    }
                    break;
                case PauseTimer:
                    if (r.TimerRunning)
                    {
                        r.TimerRunning = false;
                        r.TimerLeft = r.TimerEnds - GameClock.UtcNow;
                        Fire(site, r, TimerPauses, ctx, depth);
                    }
                    break;
                case ResetTimer:
                case PauseAndResetTimer:
                    if (action == PauseAndResetTimer)
                        r.TimerRunning = false;
                    r.TimerLeft = TimerLength(r);
                    if (r.TimerRunning)
                        r.TimerEnds = GameClock.UtcNow + r.TimerLeft;
                    Fire(site, r, TimerResets, ctx, depth);
                    break;
                case ActivateEverything: ActivateNode(site, r, NodeEverythingActivates, PerformEverything, ctx, depth); break;
                case ActivateMood: ActivateNode(site, r, NodeMoodActivates, SetMood, ctx, depth); break;
                case ActivateStance: ActivateNode(site, r, NodeStanceActivates, SetStance, ctx, depth); break;
                case ActivateEmote: ActivateNode(site, r, NodeEmoteActivates, PerformEmote, ctx, depth); break;
                case ActivateText: ActivateNode(site, r, NodeTextActivates, SayText, ctx, depth); break;
                case ActivateWeaponVisuals: ActivateNode(site, r, NodeWeaponVisualsActivates, SetWeaponVisuals, ctx, depth); break;
                case SetMood:
                case SetStance:
                case PerformEmote:
                case SayText:
                case PerformEverything:
                case SetWeaponVisuals:
                    if (r.Creature != 0)
                        Perform(site, r, action, ctx);
                    break;
                case EquipWeapon:
                case UnequipWeapon:
                    // "...Have this creature equip / unequip their weapon." (0.589 sentences, kept in 0.695): its weapons
                    // equipped or sheathed (Creatures.StoryWeapons; the same two selections as the Story Node's Weapon
                    // Visuals).
                    if (r.Creature != 0 && Creatures.StoryWeapons(r.Creature, action == EquipWeapon))
                        log.Debug($"Story creature 0x{r.Creature:X} {(action == EquipWeapon ? "equips" : "sheathes")} its weapons.");
                    break;
                case ActivateFocus:
                    r.NodeActive = true;
                    Fire(site, r, FocusActivates, ctx with { FocusNode = r.Guid }, depth);
                    break;
                case DeactivateFocus:
                    r.NodeActive = false;
                    Fire(site, r, FocusDeactivates, ctx with { FocusNode = r.Guid }, depth);
                    break;
                case WalkHere:
                    // The creature in the chain (a spawner's "spawns", a Travel Point's "arrives") walks to this point.
                    if (ctx.Creature != 0)
                        Creatures.StoryWalk(ctx.Creature, r.Position, r.Guid);
                    break;
                case FactionEnemy:
                case FactionNeutral:
                case FactionAlly:
                    if (r.Creature != 0)
                    {
                        Creatures.StoryFaction(r.Creature, action == FactionEnemy ? 0 : action == FactionNeutral ? 1 : 2);
                        log.Info($"Story creature 0x{r.Creature:X} is now {(action == FactionEnemy ? "an enemy" : action == FactionNeutral ? "neutral" : "an ally")}.");
                    }
                    break;
                case WalkRoute:
                    // "...Have this creature walk along their route.": the route is what the builder linked from the
                    // spawner's "When this creature is told to walk along their route..." (Travel Points in turn).
                    if (r.Creature != 0)
                        Fire(site, r, CreatureToldToWalk, ctx with { Creature = r.Creature }, depth);
                    break;
                case FocusOnNode:
                    // Look at the Focus Node, or at whoever set it off when the node says so ("Focus on What Activated This").
                    // "What activated this" is the chain's triggering character (2.34): the player, else the creature that
                    // set it off ([I] the creature case: P6536 "may be either a player or an NPC").
                    if (r.Creature != 0 && site.Props.TryGetValue(ctx.FocusNode, out Running focus))
                        Creatures.StoryFocus(r.Creature, PropSettings.Get(focus.Guid, PropSettings.FocusOnActivator) == 0 ? focus.Position
                            : ctx.TriggerPlayer != null ? ctx.TriggerPlayer.Position
                            : ctx.TriggerCreature != 0 && ctx.TriggerCreature != r.Creature && Creatures.StoryPosition(ctx.TriggerCreature) is System.Numerics.Vector3 c
                                ? c : focus.Position);
                    break;
                case StopFocusing:
                    if (r.Creature != 0)
                        Creatures.StoryFocus(r.Creature, null);
                    break;
                case ActivateDamage:
                    Fire(site, r, DamageActivates, ctx with { DamageNode = r.Guid }, depth);
                    break;
                case CombatSetTactics:
                {
                    // The node's tactics (its row 31) on its linked creature now, then its "tactics activates" Links (which
                    // reach spawners' "Set this creature's combat tactics" with this node in the chain).
                    if (CombatCreatureOf(r.Guid) is ulong linked)
                        Creatures.StoryTactics(linked, (int)PropSettings.Choice(r.Guid, PropSettings.SpawnerAi));
                    Fire(site, r, CombatTacticsActivates, ctx with { CombatNode = r.Guid }, depth);
                    break;
                }
                case SpawnerSetTactics:
                    // From a Combat Node's "tactics activates" Link: that node's tactics; otherwise the spawner's own row 31.
                    if (r.Creature != 0)
                        Creatures.StoryTactics(r.Creature, (int)PropSettings.Choice(ctx.CombatNode != 0 ? ctx.CombatNode : r.Guid,
                            PropSettings.SpawnerAi));
                    break;
                case SpawnerDeactivateAi:
                    if (r.Creature != 0)
                        Creatures.StoryTactics(r.Creature, Creatures.TacticsNothing);
                    break;
                case CombatLinkTarget:
                    break;                                        // only marks the creature a Combat Node controls
                case CompleteAdventure:
                    InstancedGames.CompleteAdventure(site.ClaimId);
                    break;
                case IfCheck:
                {
                    // The condition's prop: the gate's one "Choose the prop..." Link. No prop, or it isn't running: Else.
                    // A check on the triggering character needs no prop (P6535-P6538).
                    WorldPropBindingModel pick = LinksFrom(r.Guid, IfChooseProp).FirstOrDefault(l => site.Props.ContainsKey(l.TargetId));
                    bool result = PropSettings.IsTriggerCheck(PropSettings.Choice(r.Guid, PropSettings.IfProperty))
                        ? IfHolds(r.Guid, null, ctx)
                        : pick != null && IfHolds(r.Guid, site.Props[pick.TargetId], ctx);
                    log.Debug($"IF gate 0x{r.Guid:X}: {(result ? "if" : "else")}.");
                    Fire(site, r, result ? IfTrue : IfFalse, ctx, depth);
                    break;
                }
                case IfLinkTarget:
                    break;                                        // only marks the prop an IF Gate tests
                case RandomTrigger:
                {
                    // One of the filter's "potential action" Links, at random each time (P6167; help page
                    // ScriptObj_Random_FTE: "one link each time will be chosen at random"). None: nothing.
                    var links = LinksFrom(r.Guid, RandomPotential).Where(l => site.Props.ContainsKey(l.TargetId)).ToList();
                    if (links.Count == 0 || depth > MaxChain)
                        break;
                    int pick = GameRandom.Shared.Next(links.Count);
                    log.Debug($"Random filter 0x{r.Guid:X} chose link {pick + 1} of {links.Count}.");
                    Execute(site, site.Props[links[pick].TargetId], links[pick].ActionId, ctx, depth + 1);
                    break;
                }
                case CountUp:
                case CountDown:
                case CountToMax:
                case CountToZero:
                {
                    // Clamped to 0..Max; only a real change fires (as the Logic Filter's events, P5780 / P5819): up or down,
                    // then "reaches its maximum" / "reaches 0". The disc shows the count (state key 33).
                    int was = r.Count;
                    r.Count = Math.Clamp(action switch { CountUp => was + 1, CountDown => was - 1, CountToMax => r.Max, _ => 0 }, 0, r.Max);
                    if (r.Count == was)
                        break;
                    QueueState(site, r, CounterCurrent, (uint)r.Count);
                    log.Debug($"Counter 0x{r.Guid:X}: count {r.Count}{(r.Count == r.Max ? " (max)" : "")}.");
                    Fire(site, r, r.Count > was ? CountIncreased : CountDecreased, ctx, depth);
                    if (r.Count == r.Max)
                        Fire(site, r, CountReachedMax, ctx, depth);
                    if (r.Count == 0)
                        Fire(site, r, CountReachedZero, ctx, depth);
                    break;
                }
                case ActivateRespawnPoint:
                case DeactivateRespawnPoint:
                {
                    // "...Activate / Deactivate this Respawn Location." (577530 / 577531): only a real change fires "When
                    // this Respawn Location activates / deactivates..." (577528 / 577529). Inferred (ours): the "only real
                    // changes fire" rule is the Logic Filter's (P5780 / P5819), applied here as for the Counting Node
                    // (OPEN-LEADS L23). Play Mode only: the stored "Enabled" box (row 103) is left as the builder set it.
                    bool enable = action == ActivateRespawnPoint;
                    if (r.Enabled == enable)
                        break;
                    r.Enabled = enable;
                    log.Debug($"Respawn point 0x{r.Guid:X} {(enable ? "enabled" : "disabled")}.");
                    Fire(site, r, enable ? RespawnPointActivates : RespawnPointDeactivates, ctx, depth);
                    break;
                }
                case LaunchFirework:
                {
                    DateTime now = GameClock.UtcNow;
                    lock (sync)
                    {
                        if (lastLaunch.TryGetValue(r.Guid, out DateTime last) && now - last < FireworksInterval)
                            break;
                        lastLaunch[r.Guid] = now;
                    }
                    // Not to players in the middle of a re-zone (anything with it can hang their client).
                    PropEffects.Launch(PlayerManager.InZone(site.Zone)
                        .Where(p => p.RezoneTarget == null && System.Numerics.Vector3.Distance(p.Position, r.Position) <= FireworksRange),
                        r.PropId, r.Guid);
                    break;
                }
                case SignDisplaysText:
                case BookDisplaysText:
                case ScrollDisplaysText:
                    // Where (Text Location: on screen / chat bubble / chat) and for how long (Text Duration) are the
                    // prop's own settings.
                    Props.DisplayText(r.Guid, PropSettings.Choice(r.Guid, PropSettings.TextDisplayType),
                        (uint)Math.Max(1f, PropSettings.Get(r.Guid, PropSettings.TextDisplayTime)));
                    break;
                case ResetStory:
                    // Restarts Play Mode once this chain has finished (next tick).
                    lock (sync)
                        pendingResets.Add(site.ClaimId);
                    break;
                case DamageCreaturesInArea:
                case DamageAllInArea:
                case DamageLuminariesInArea:
                    if (action != DamageLuminariesInArea)
                        foreach (ulong creature in CreaturesIn(site, r))
                            HurtCreature(creature, ctx);
                    if (action != DamageCreaturesInArea)
                        foreach (Player p in PlayersOn(site).Where(p => InArea(r, p.Position)))
                            HurtPlayer(p, ctx);
                    break;
                case DestroyVoxelsInArea:
                case HealVoxelsInArea:
                    // The area's cylinder (as InArea) in the terrain destruction layer, honouring row 102 / the site rule for
                    // destroying; the WorldEditingPlayEffect goes to the 0.695 players near it (VoxelDestruction).
                    {
                        (System.Numerics.Vector3 centre, float radius, float halfHeight) = AreaCylinder(r.Guid, r.Position, r.Scale);
                        VoxelDestruction.AreaAction(site.ClaimId, site.Zone, r.Guid, centre, radius, halfHeight,
                            action == DestroyVoxelsInArea);
                    }
                    break;
                case ParseArea:
                    // "For every object in this area when parsed...": once per player, then per story creature inside.
                    foreach (Player p in PlayersOn(site).Where(p => InArea(r, p.Position)))
                        Fire(site, r, EntityParsed, ctx with { Player = p, Creature = 0, TriggerPlayer = p, TriggerCreature = 0 }, depth);
                    foreach (ulong creature in CreaturesIn(site, r))
                        Fire(site, r, EntityParsed, ctx with { Player = null, Creature = creature, TriggerPlayer = null, TriggerCreature = creature }, depth);
                    break;
                case SpawnCreature:
                    if (r.Creature == 0)
                        Spawn(site, r, depth);
                    break;
                case DespawnCreature:
                    if (r.Creature != 0)
                    {
                        Creatures.DespawnStory(r.Creature);
                        r.Creature = 0;
                        r.RespawnAt = null;
                    }
                    break;
                case DamageCreature:
                    if (r.Creature != 0)
                        HurtCreature(r.Creature, ctx);
                    break;
                case uint a when Array.IndexOf(CombatAbilityActions, a) >= 0:
                {
                    // "...Have this node's linked creature perform Ability N": the creature uses that ability now on the
                    // triggering player, else on whoever it is fighting (target not stated, L23: ours).
                    int n = Array.IndexOf(CombatAbilityActions, a) + 1;
                    if (CombatCreatureOf(r.Guid) is ulong linked && !Creatures.StoryUseAbility(linked, n, ctx.TriggerPlayer))
                        log.Debug($"Combat node 0x{r.Guid:X}: creature 0x{linked:X} can't use ability {n} now.");
                    break;
                }
                default:
                    // Score Node / Victory Node / Control Point actions belong to the site game (2.12).
                    // The triggering character: "Add points to the triggering Luminary's score", "Attempt to control" (2.34).
                    if (InstancedGames.LinkAction(r.Guid, action, ctx.TriggerPlayer, ctx.TriggerCreature))
                        break;
                    log.Debug($"Story action {action} on {k.Name} 0x{r.Guid:X} has no effect yet.");
                    break;
            }
        }

        /// <summary>
        /// A Story Node activates: its Links run; with no Link for that part, the fallbacks of 11 May 2016 (P5284-P5288,
        /// P5116): the Story Node looks at what first triggered the Link; a creature says the text itself (and plays
        /// the animations), otherwise the Story Node says it.
        /// </summary>
        private static void ActivateNode(Site site, Running node, uint eventId, uint creatureAction, Context ctx, int depth)
        {
            ctx = ctx with { StoryNode = node.Guid };
            bool linked = LinksFrom(node.Guid, eventId).Any(l => site.Props.ContainsKey(l.TargetId));
            Fire(site, node, eventId, ctx, depth);
            if (linked)
                return;
            Running spawner = ctx.Creature == 0 ? null : site.Props.Values.FirstOrDefault(s => s.Creature == ctx.Creature);
            if (spawner != null)
                Perform(site, spawner, creatureAction, ctx);
            else if (creatureAction is SayText or PerformEverything)
                SayNodeText(site, node.Guid, node.Guid, 0, node.Position, ctx);
        }

        /// <summary>
        /// A spawner's creature acts out the Story Node that set the chain off: its mood, stance and emote (each an
        /// AnimationSelection played on the creature, <see cref="PropSettings.DropDowns"/>) and its text
        /// (<see cref="SayNodeText"/>). The mood goes first: Emote_Emotion colours the stance's idle and the emote that
        /// follow (the player network's Emotion_Switch nodes, trace/systems/social.md). With "Announce Emotes in Chat"
        /// (row 24) on the node, each also prints the client's own third-person line (<see cref="AnnounceLines"/>).
        /// <para>
        /// Weapon visuals (row 41, <see cref="SetWeaponVisuals"/>) go first, being the pose the rest plays over. In "perform
        /// everything" (P6113 "...perform all actions") they are applied only when the node's Weapon Visuals was saved by
        /// its builder: [I, ours] the row is new in 0.695, so a node made before it (or never set) leaves the creature's
        /// weapons as they are instead of drawing them on every "everything".
        /// </para>
        /// </summary>
        private static void Perform(Site site, Running spawner, uint action, Context ctx)
        {
            ulong node = ctx.StoryNode;
            bool all = action == PerformEverything;
            bool announce = PropSettings.Get(node, PropSettings.EmoteSpam) != 0;
            System.Numerics.Vector3? at = Creatures.StoryPosition(spawner.Creature);
            if (action == SetWeaponVisuals || (all && node != 0 && PropSettings.TryGetSaved(node, PropSettings.WeaponVisuals, out _)))
                Creatures.StoryWeapons(spawner.Creature,
                    PropSettings.Choice(node, PropSettings.WeaponVisuals) == Creatures.AnimNpcWeaponsEquipped);
            void Play(uint selection)
            {
                Creatures.PlayStoryAnimation(spawner.Creature, selection);
                if (announce && at is System.Numerics.Vector3 where && AnnounceLines.TryGetValue(selection, out uint line))
                    AnnounceEmote(site, spawner, where, line);
            }
            if (all || action == SetMood)
            {
                spawner.Mood = PropSettings.Choice(node, PropSettings.Mood);
                Play(spawner.Mood);
                KeepPose(spawner, spawner.Mood, null);
            }
            if (all || action == SetStance)
            {
                uint stance = PropSettings.Choice(node, PropSettings.Stance);
                Play(stance);
                KeepPose(spawner, null, stance);
            }
            if (all || action == PerformEmote)
                Play(PropSettings.Choice(node, PropSettings.Emote));
            if ((all || action == SayText) && at is System.Numerics.Vector3 position)
                SayNodeText(site, node, spawner.Guid, spawner.Creature, position, ctx);
            log.Info($"{Creatures.StoryName(spawner.Creature)} 0x{spawner.Creature:X} performs story action {action} (node 0x{node:X}).");
        }

        /// <summary>
        /// The spawner's kept creature pose: the mood / stance a Story Node last gave its creature (7 Jun 2016 update notes,
        /// design/patchnotes-after-0589.md: creature moods and stances are kept between sessions and site visits) [P
        /// note; trace/0695/audit-wiki-gaps.md #6]. Saved with the spawner's settings under server keys (no
        /// window row: the spawner's window never shows them; PropSettings.SendSettings sends window rows only), so it
        /// outlives the creature, Edit / Play, the site's players leaving and a server restart; picking the spawner up
        /// clears it (PropSettings.PropRemoved). Each (re)spawn takes it (<see cref="Spawn"/>) and the creature keeps it for
        /// players who see it later (Creatures.StoryPose → SendPose). [I] how live stored it is not known; a duplicate
        /// starts at the defaults (CopySettings copies window rows only).
        /// WorldServer.json StoryPosePersists (Docker STORY_POSE_PERSISTS), on = live since 7 Jun 2016; off = as before
        /// that patch: the pose is played to the players there at the time only.
        /// </summary>
        public const string KeptMoodKey = "server_story_creature_mood", KeptStanceKey = "server_story_creature_stance";

        private static bool PosePersists
            => WorldConfig.Current?.StoryPosePersists ?? true;

        private static void KeepPose(Running spawner, uint? mood, uint? stance)
        {
            if (!PosePersists)
                return;
            Creatures.StoryPose(spawner.Creature, mood, stance);
            if (mood is uint m)
                PropSettings.Set(spawner.Guid, KeptMoodKey, m);
            if (stance is uint s)
                PropSettings.Set(spawner.Guid, KeptStanceKey, s);
        }

        /// <summary>
        /// Prints an announce line to the players near the creature: ChatPacketFromStringId (ChatBase 0x13 sub 4; 0.695
        /// handler FUN_143364980 case 4) fills [*speaker*] from the speaker entity it looks up with FUN_142f85390 — the same
        /// entity table as DisplayPropText (+0x50), which holds a creature only once it is a full entity (L96, bubble tested
        /// 2026-10-17) — so, as for the bubble, the creature speaks to players whose client has it full [I: same lookup, the
        /// chat line itself not tested] and its spawner prop (custom name or prop name) to the rest.
        /// </summary>
        private static void AnnounceEmote(Site site, Running spawner, System.Numerics.Vector3 at, uint line)
        {
            // Players whose client has the creature as a full entity see it named itself (L96, as the bubble).
            var near = PlayerManager.InZone(site.Zone).Where(p => p.RezoneTarget == null
                && System.Numerics.Vector3.Distance(p.Position, at) <= Emotes.ViewRange).ToList();
            var byCreature = near.Where(p => Creatures.IsFullFor(p, spawner.Creature)).ToList();
            if (byCreature.Count > 0)
                Emotes.ShowLine(byCreature, spawner.Creature, line);
            Emotes.ShowLine(near.Except(byCreature), spawner.Guid, line);
        }

        /// <summary>
        /// Shows a Story Node's text by its Text Location (row 25) for its Text Duration (row 37) (TASKS 6.33): 4 bubble,
        /// 5 bubble and chat, 2 on screen, 3 chat. DisplayPropText finds its speaker in the client's entity table
        /// (FUN_142f859b0: +0x50, key at entry +0x2b0), where a creature is only once it is a full entity: tested
        /// 2026-10-17 (L96), a bubble spoken by a promoted kobold shows over its head, while a lightweight creature showed
        /// nothing (2026-10-15). So the creature speaks to players whose client has it full and its spawner
        /// <paramref name="speaker"/> to the rest; chat (3) is the creature's Say line. With no creature the node speaks.
        /// </summary>
        private static void SayNodeText(Site site, ulong node, ulong speaker, ulong creature, System.Numerics.Vector3 at, Context ctx)
        {
            if (Props.Find(node) is not Props.PlacedProp storyNode || string.IsNullOrEmpty(storyNode.Text))
                return;
            uint mode = PropSettings.Choice(node, PropSettings.TextDisplayType);
            uint seconds = (uint)Math.Clamp(PropSettings.Get(node, PropSettings.TextDisplayTime), 1f, 20f);
            ulong question = 0;
            if (mode is 4 or 5 && PropSettings.Get(node, PropSettings.TextIsQuestion) != 0)
                question = AskQuestion(site, node, speaker, seconds);
            if (mode == 3 && creature != 0)
                Chat.NpcSay(creature, Creatures.StoryName(creature), site.Zone, at, storyNode.Text);
            else
                Props.DisplayTextBy(speaker, site.Zone, at, storyNode.Text, mode, seconds, question, creature);
            if (site.Props.TryGetValue(node, out Running nodeRun))
            {
                nodeRun.TextExpiresAt = GameClock.UtcNow + TimeSpan.FromSeconds(seconds);
                // "When the text on this node expires..." runs in this chain, with the creature that spoke as the chain's
                // creature (the triggering character is kept as it is; TASKS 2.34).
                nodeRun.TextContext = (creature != 0 ? ctx with { Creature = creature } : ctx) with { StoryNode = node };
            }
        }

        /// <summary>
        /// The IF Gate's test: the chosen property of the tested prop (2.31: count, lights, enabled, owning team, is alive;
        /// "Current Value" of an on / off prop is 1 when on) against the value. Comparisons other than "Equal To" are ours.
        /// The triggering-character checks (P6535-P6538) read the chain's triggering character instead
        /// (<see cref="Context.TriggerPlayer"/> / <see cref="Context.TriggerCreature"/>, fixed where the chain started): the
        /// player who started it, else the creature (an NPC walking into an area triggers as itself, P6537; a player
        /// clicking an NPC triggers as the player, P6538).
        /// </summary>
        private static bool IfHolds(ulong gate, Running target, Context ctx)
        {
            uint property = PropSettings.Choice(gate, PropSettings.IfProperty);
            int value = (int)PropSettings.Get(gate, PropSettings.IfValue);
            int actual = property switch
            {
                PropSettings.IfTriggerTeam => ctx.TriggerPlayer != null ? InstancedGames.TeamNumberOf(ctx.TriggerPlayer) : 0,
                PropSettings.IfTriggerDisposition => ctx.TriggerPlayer != null ? -1 : Creatures.StoryFactionOf(ctx.TriggerCreature),
                PropSettings.IfTriggerIsPlayer => ctx.TriggerPlayer != null ? 1 : 0,
                _ when target == null => int.MinValue,
                PropSettings.IfBlueLight => target.Cog1 ? 1 : 0,
                PropSettings.IfYellowLight => target.Cog2 ? 1 : 0,
                PropSettings.IfEnabled => target.Enabled ? 1 : 0,
                PropSettings.IfOwningTeam => InstancedGames.ControlPointOwner(target.Guid),
                PropSettings.IfIsAlive => target.Creature != 0 ? 1 : 0,
                _ => target.PropId is CountingNodeProp or ScoreboardProp ? target.Count : target.On ? 1 : 0,
            };
            return PropSettings.Choice(gate, PropSettings.IfCompare) switch
            {
                PropSettings.IfNotEqual => actual != value,
                PropSettings.IfLess => actual < value,
                PropSettings.IfGreater => actual > value,
                _ => actual == value,
            };
        }

        /// <summary>A question asked by a Story Node: its site, node, speaker (the creature's spawner), when it stops taking answers, and who answered.</summary>
        private sealed record Question(ulong ClaimId, ulong Node, ulong Speaker, DateTime Until, HashSet<Player> Answered);

        private static long nextQuestion;

        /// <summary>
        /// A new question id (never 0) for a Story Node's bubble. Answers count for its duration plus a minute (ours), one
        /// per player (plan-storytools-next.md Spec 17).
        /// </summary>
        private static ulong AskQuestion(Site site, ulong node, ulong speaker, uint seconds)
        {
            ulong id = (ulong)Interlocked.Increment(ref nextQuestion);
            DateTime now = GameClock.UtcNow;
            lock (sync)
            {
                foreach (ulong old in questions.Where(q => q.Value.Until < now).Select(q => q.Key).ToList())
                    questions.Remove(old);
                questions[id] = new Question(site.ClaimId, node, speaker, now + TimeSpan.FromSeconds(seconds + 60), new HashSet<Player>());
            }
            log.Info($"Story question {id} from node 0x{node:X} (speaker 0x{speaker:X}).");
            return id;
        }

        /// <summary>
        /// PropPacketDialogResponse: a player clicked Yes / No on a question bubble. While the site is still in Play Mode,
        /// the node's "When a Luminary accepts..." / "...denies..." Links run with the player as the triggering character.
        /// </summary>
        public static void DialogResponse(Player session, ulong id, bool accepted)
        {
            Question q;
            Site site;
            lock (sync)
            {
                if (!questions.TryGetValue(id, out q) || q.Until < GameClock.UtcNow || !q.Answered.Add(session))
                {
                    log.Debug($"{session.CharacterName}: answer to unknown / old question {id} ignored.");
                    return;
                }
                sites.TryGetValue(q.ClaimId, out site);
            }
            if (site == null || !site.Props.TryGetValue(q.Node, out Running node))
                return;
            log.Info($"{session.CharacterName} {(accepted ? "accepted" : "denied")} story question {id}.");
            // The creature that asked (the speaker is its spawner) is the one the Links act on.
            ulong creature = site.Props.TryGetValue(q.Speaker, out Running asker) ? asker.Creature : 0;
            Fire(site, node, accepted ? NodeAccepted : NodeDenied, new Context(session, creature, StoryNode: q.Node), 0);
        }

        private static void SetOn(Site site, Running r, bool on, Context ctx, int depth)
        {
            if (r.On == on)
                return;
            r.On = on;
            ShowOn(site, r, on);
            Fire(site, r, r.Kind.Events[on ? 0 : 1], ctx, depth);
            Fire(site, r, r.Kind.Events[2], ctx, depth);
        }

        /// <summary>Lights, fires and glows show it (their composite effect on or off, as PropBase SetPropEnable does).</summary>
        private static void ShowOn(Site site, Running r, bool on)
        {
            // Doors, gates, portcullises, shutters, levers and fans move (SimpleAnimation sets); lights glow.
            // Only to players streaming the prop (Props.Stream.cs; others get the look when it is streamed to them,
            // SendStateTo) and not in the middle of a re-zone (anything with it can hang their client).
            if (PropAnimations.SetFor(r.PropId) != 0)
            {
                foreach (Player p in Props.ViewersOf(r.Guid))
                    if (p.RezoneTarget == null)
                        PropAnimations.Send(p, r.PropId, r.Guid, on ? PropAnimations.Open : PropAnimations.Close);
                return;
            }
            if (!PropEffects.HasEffect(r.PropId))
                return;
            foreach (Player p in Props.ViewersOf(r.Guid))
                if (p.RezoneTarget == null)
                    PropEffects.Send(p, r.PropId, r.Guid, on);
        }

        private static void SetCogs(Site site, Running r, bool cog1, bool cog2, Context ctx, int depth)
        {
            bool was1 = r.Cog1, was2 = r.Cog2;
            (r.Cog1, r.Cog2) = (cog1, cog2);
            if (cog1 != was1)
                QueueState(site, r, LogicGateA, cog1 ? 1u : 0u);
            if (cog2 != was2)
                QueueState(site, r, LogicGateB, cog2 ? 1u : 0u);
            if (cog1 != was1)
                Fire(site, r, cog1 ? Cog1Starts : Cog1Stops, ctx, depth);
            if (cog2 != was2)
                Fire(site, r, cog2 ? Cog2Starts : Cog2Stops, ctx, depth);
            if ((cog1 && !was1) || (cog2 && !was2))
                Fire(site, r, EitherStarts, ctx, depth);
            if ((!cog1 && was1) || (!cog2 && was2))
                Fire(site, r, EitherStops, ctx, depth);
            if (cog1 && cog2 && !(was1 && was2))
                Fire(site, r, BothStarted, ctx, depth);
            if (!cog1 && !cog2 && (was1 || was2))
                Fire(site, r, BothStopped, ctx, depth);
        }
    }
}
