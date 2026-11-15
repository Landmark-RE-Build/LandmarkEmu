# Open leads: things not found yet

Nothing here is "lost" or "unknown for good". Each entry lists what is missing, every path already searched, and the
paths still to try. Come back to this list regularly (BUILD-PATH-0695.md rule 2), especially once
re/decomp_all_695 exists. Move an entry to **Found** with its answer and source when it is resolved.

## Open

## Found

### L276. Travel window claim-capacity icon fixed at 'Low' (divergence sweep SW-3, 2026-11-12)
- **Client [P]:**  [P] FUN_1431749f0: world Low < 34, Medium < 67, else High; FUN_143174ca0: zone Low < 0.33, Medium <
  0.66, else High; AS3 claimDensityIcon.gotoAndStop(ClaimCapacity)
- **Effect:**  Every world and landscape shows the 'Low' claim-density icon
- **Need (live value only inferred):**  Claim fill per landscape / world (total claims / the continent's claim limit;
  ContinentMaxClaims 10000 in the 406 capture) [I formula]
- **Try next:**  2016 footage of the Spire / Other Worlds lists with Medium / High icons; user memory
- **Server change (once settled):**  Zone f32 = clamp(claims on zone / maxClaims, 0, 1) (maxClaims a setting); world
  u32 = round(100 x fill over its landscapes); toggle for the old fixed Low
- **CLOSED 2026-11-12 (outside data + client code):** Footage [P]: MassivelyOP 'Landmark with MJ: Touring Halloween
  Island' 0L5ERPnB7y0 (2016-10-17, 720p; <scratch>\leads10\dl2\0L5ERPnB7y0.mp4, frames dl2\hw\f_21..f_29)
  2:47-2:55: the Spire Landscapes window's Worlds dropdown lists Courage 0, Determination 1, Events 0, Liberation 0,
  Rebellion 0, Serenity 0, every world with the same dot of hue 60-65 deg. [P SWF] TeleportSpireWidget.swf
  DefineSprite 54 frames none / low / medium / high = bitmap 48 green (hue about 103), 50 yellow, 52 red: live showed
  Medium (34-66) for all six worlds, including empty ones ('Events' -> 'Halloween Party' 0 Claims, Courage 0). [I
  strong] so live's value was not the claim fill (empty worlds would read Low) but a mid-band number, fixed or
  population-based; no Low / High dot seen. [P SWF] only the world renderers have a density icon
  (TeleportSpireServerListItemRenderer 'claimDensityIcon', WorldDropdownMenu 'icon'); no landscape renderer has one
  (TeleportSpireContinentListItemRenderer, ListViewContinentListItemRenderer), so the zone f32 is never drawn. Also
  searched: e1V_mRaJn_0 (June 2016), JXOBNgCNqFQ (Jan 2017), Tn3pddaLDGw, MoyaHdAyjt4 (partial); the 2014 Yogscast
  videos are pre-0.695 UI.
- **Server change:** Landscapes.WriteWorld: world capacity 50 (Medium) instead of 20, from setting
  WORLD_CAPACITY_PERCENT (default 50 = live); optional computed mode clamp(100 x claims / maxClaims); the zone f32 is
  not drawn (0.5 for consistency). This corrects SW-3's claim-fill proposal.

### L277. Creature spawns turn off the character's default collision (divergence sweep SW-9, 2026-11-12)
- **Client [P]:**  [P] ProxiedCharacter ctor FUN_142e88840 sets +0x1459 |= 7 (collidable on); SetupLightweightNpc
  FUN_142d54040 calls SetCollidable FUN_142ec2c20(+0x299 >> 3 & 1), so 0 removes the model's collision body
  (FUN_143d0c060); remote players keep the default; the client turns collision off itself at death (FUN_142e9a8f0,
  Despawn FUN_142e978c0)
- **Effect:**  Creatures with collision files (Kobolds Char_Biped_Kobold_* .cdt, Highfall Catapult, chomper vine) can
  be walked through by players and the camera
- **Need (live value only inferred):**  bit set for living creatures [I] (ctor default, shipped .cdt files, death-time
  removal)
- **Try next:**  Walk into a Kobold / Highfall Catapult before and after; 2016 footage of bumping into them
- **Server change (once settled):**  AddLightweightNpc: bool Collidable (default true) -> flag byte 1 = 0x08 (byte 0
  keeps the L275 bits); per-kind override; server-owner toggle default on
- **CLOSED 2026-11-12 (outside data + client code):** [P] Update Notes 30 June 2016
  (design\forum\all\2016-06-29-57596, Domino [DEV]): 'NPCs should no longer have collision after they die.' So live
  NPCs had collision while alive (before the fix it stayed on corpses); the 0.695 client (PE timestamp 2017-01-04)
  includes the fix, and its own death-time removal (FUN_142e9a8f0, Despawn FUN_142e978c0) is only needed if the spawn
  left collision on, i.e. AddLightweightNpc flag byte 1 bit 0x08 set (SetupLightweightNpc FUN_142d54040 ->
  SetCollidable FUN_142ec2c20). Supporting [P]: forum 57064 #18 (5 May 2016) 'NPCs need their collision boxes adjusted
  ... slightly smaller then rendered size'; 7 June 2016 notes on prop collision vs creature pathing. No clip shows a
  clear bump against a Kobold or the Catapult (Dungeon Crawl 1 pxWw7UfFApA too crowded); the Highfall Catapult is
  spawned as a creature (forum 57252), same rule [I]. The Yogscast Landmark videos are all April-October 2014
  (luc43nzs1SM ... SysDWPkxpUo, 1egXMX5XGv0), before Kobolds and creature collision.
- **Server change:** AddLightweightNpc: Collidable (default true) -> flag byte 1 = 0x08 for living creatures with a
  collision model (Kobolds, Highfall Catapult, chomper vine...); keep the L275 byte-0 bits and the client's death-time
  removal; server-owner toggle default on.

### L278. Proximity Mine / Vine Trap show a red name and health bar (divergence sweep SW-11, 2026-11-12)
- **Client [P]:**  [P, as L275] FUN_142cddaa0 / FUN_142f8a0b0 / FUN_142d54040; bar FUN_1434471e0 / FUN_143449e00; name
  requirement 39 (FUN_1437119c0)
- **Effect:**  A hidden trap shows a red 'Proximity Mine' name and a full bar from 25-100 m, giving it away
- **Need (live value only inferred):**  0x30 like the fungus [I]: hotfix 11 May 2016 (forum 57105) mines 'are treated
  as creatures ... same faction and respawn settings as other non-pathing creatures like fiery fungi'; pets have no
  Life so no indicator; no evidence to hide others
- **Try next:**  2016 footage of an armed mine / vine trap at full health; user memory
- **Server change (once settled):**  Apply the L275 flag-byte-0 setting (0x30) to Kind.Mine kinds (Proximity Mine 1220
  / 2991, Vine Trap 2932 / 2994) under the same toggle
- **CLOSED 2026-11-12 (outside data + client code):** Footage [P]: 6 finger wizard 'Landmark Dungeon Crawl 1: Battle
  for Courage Cove' pxWw7UfFApA (2016-08-01, 720p; <scratch>\leads10\dl\pxWw7UfFApA.mp4; crops dl\m287z.png,
  m289z.png, bar_284.jpg, mines_280.jpg): at 4:48 the narrator says 'we land mines oh great they're just gonna keep
  spawning'; 4:46.5-4:47 a group of red and green dome objects spawns on the sand (full health); 4:47-4:53 about ten
  domes in view, the nearest 3-5 m away, one with a hover outline: none shows a name or a health bar, while in the
  same frames creatures show names and bars ('Stoneskin Riftmender', 'Highfall Centurion', a skeleton with red name
  and bar - the one red bar near the domes moves with that skeleton, bar_284.jpg); 5:15-5:18 the domes stay bare among
  the battle. The domes are Proximity Mines [I strong] (narration, timing, the 11 May 2016 hotfix making mines
  respawning creatures). Vine Trap: no footage (MJ 0L5ERPnB7y0 1:02:27: 'never seen them used'); same Kind.Mine and
  spawner, same setting [I]. Matches the L275 fungus.
- **Server change:** AddLightweightNpc flag byte 0 = 0x30 for Kind.Mine (Proximity Mine 1220 / 2991, Vine Trap 2932 /
  2994) under the same toggle as L275 (default on); target frame / combat unchanged.

### L279. No green heal / blue energy floating numbers (divergence sweep SW-15, 2026-11-12)
- **Client [P]:**  [P] FUN_142cdfa60 case 0x66: change > 0 type 1 -> FUN_14308e520 (green number), type 2 ->
  FUN_14308e2c0 (blue), type 11 -> FUN_14308dd70 (heal)
- **Effect:**  Regrowth, Siphon, Rejuvenate and potions heal with no green '+N'; energy gains no blue number
- **Need (live value only inferred):**  positive events for ability / potion heals [I]
- **Try next:**  2016 footage with combat text (green numbers?); client test +100 type 1
- **Server change (once settled):**  SendCombatEvent(int change, uint type) with +healed type 1 at ability / potion
  heal sites (not regen)
- **CLOSED 2026-11-12 (outside data + client code):** Client [P]: every floating number in 0.695 goes through
  FUN_14308c690 (green FUN_14308e520 -> e3a0, blue e2c0, damage e060, armor), which returns at once unless
  DAT_14544f120 is set: the BoolCommand 'togglefloatingcombattext' (FUN_140fc9270), 0 by default, no key or ini (the
  FloatingCombatText ini keys FCTOutAboveTarget / FCTInInHUD / FCTIcons / FCTCasterNames only set layout); own numbers
  go to a left lane, others right. The combat-spam call FUN_142fe25d0 (chat channel 0x13) runs without that gate;
  CombatSpam row 11 'Heal': 'YOUR [*Ability*] healed #Owns([*TargetPlayer*]) for [*Value*].' [P text; spam id for a
  +type-1 event I]. Footage 2016 [P]: no floating numbers in default-client combat (Tn3pddaLDGw 1:12:14 launch;
  pxWw7UfFApA 5:05-5:20 a 'healing node' fight); forum 1 Apr 2016 (56713 #62): 'What about the Scrolling Combat Text
  ??? It's gone'. Footage 2014 [P]: Yogscast 'Landmark - Thunderdome - Part 4' SysDWPkxpUo (2014-09-30,
  leads10\yog\z748.jpg) 12:27-12:32: green '+25' numbers in the own lane with red damage numbers and armor icons on
  targets: the live server sent positive health events, drawn green by the same system. Blue energy numbers not seen
  [I].
- **Server change:** SendCombatEvent(int change, uint type): +healed type 1 at ability / potion / heal-node sites (not
  natural regen), +energy type 2 at energy gains [I]; the default client shows them only after
  /togglefloatingcombattext and they also feed the combat chat log; toggle default on.

### L280. PlayCompositeEffect source guid sent as 0 for hit impacts (divergence sweep SW-17, 2026-11-12)
- **Client [P]:**  [P] FUN_142cdfa60 case 10 -> FUN_142b20a20 -> FUN_142d10eb0 param_4 -> entity actor id (+0x334) ->
  FUN_142eb7e10 param_11 -> effect record +0x84 ('from source to target')
- **Effect:**  [I] source-relative parts of impacts (Directional_Slashing orientation) have no source; what +0x84
  drives is not traced
- **Need (live value only inferred):**  attacker guid for hit impacts [I]
- **Try next:**  Trace readers of effect record +0x84 or A/B client test
- **Server change (once settled):**  HitEffects.Build / PlayOn take 'ulong source'; Play passes attacker / creature
  guid
- **CLOSED 2026-11-12 (client code):** Readers of composite record +0x84 (source actor id) [P]: FUN_142ecca20 ->
  FUN_142eb4c90 hands it to two child types only: type 1 PARTICLE (FUN_142e82730 -> PlayerParticleEmitterEvent +0x118
  -> FUN_142e965d0 -> ActorParticleEmitter +0x178) and type 12 FX (FUN_142e81f80 -> PlayerFxEvent +0x118 ->
  FUN_14359c2c0 -> ActorFxEmitter +0x170); SOUND, LIGHT, MESH, CAMERA, MODELMATERIAL and MATERIALTYPETRIGGER never get
  it; FUN_142eb54b0 copies it only when rec+0x88 != 0, and FUN_142d10eb0 passes 0 there. What it does [P]:
  FUN_143d983d0 / FUN_143dda0f0 look up the definition's sourceBoneName on the source actor; the source goes to the
  particle system (FUN_143ce2ed0 +0x19e0/+0x19e4, used by FUN_143ce2fd0 only with system flag 0x20 and source != 0) or
  AppFxEntity (FUN_143df4dd0 +0x84/+0x88; FUN_143df4660 stretches a matrix from the target bone to the source bone):
  the source is only the far end of a beam. Directional FX (def +0x108 bit 3) take their branch in FUN_143dd9120 only
  when record +0x130 (direction 0..5) != -1, and PlayCompositeEffect FUN_142d10eb0 always passes 0xffffffff
  (DAT_1451f31c8) there, so 0x0B Directional_Slashing impacts always use the target-bone orientation. Data [P, script
  <scratch>\leads10\code\L280_src.py]: 21 composites have a sourceBoneName: PointToPoint beams 11908-11919,
  11954-11959, Quadbot 12416-12419, P2P_Drain 11573, WispWhite_Heal 11661, GrapplingHook 10570, TEST 11530; none of
  the 23 impact composites in HitEffects.cs uses a source. So for hit impacts the attacker guid changes nothing
  visible [P]; [I] live probably filled it anyway (the client's own two-entity hit path FUN_142ce71d0 fills the
  attacker). Beam composites require it [P]: without a source no beam is built.
- **Server change:** Hit impacts: no visible change needed (optionally pass the attacker guid, harmless). Required:
  beam composites (PointToPoint 11908-11919 / 11954-11959 / 12416-12419, P2P_Drain 11573, WispWhite_Heal 11661,
  GrapplingHook 10570) must send the caster guid in the u64 after the target: HitEffects.Build / PlayOn take 'ulong
  source'; rename the 'instance' comment to 'source guid'.

### L241. Which tree model is which size (healthbar-d-sources.md §2; Gathering.TreeSize)
- **Need:** live's tree → size (Health row 18 / 16 / 14 / 15 / 21, profile 200-214) table. It was server data: the client's
  ProfileResourceMappings loader exists but the table was never shipped, and the PropBase dump has no profile [P]. Ours:
  the size word in the model name, else the footprint [I] (palms and cacti least certain).
- **Try next:** archived screenshots / videos of a named tree's target frame, the wiki tree prop pages, the in-game
  Resources Guide (P1103), the 0.695 .adr files.
- **STILL OPEN 2026-11-05 (client map):** Nothing new in the 0.695 client map: no summary mentions
  ProfileResourceMappings, a tree size table or a per-model profile. Still [P]:
  ProfileDefinitionManager::AddDefinition FUN_143bdecc0 reads ProfileResourceMappings.txt, the file was never shipped,
  and neither PropBase nor the template carries a profile (healthbar-d-sources.md §2). So which model is which size
  was server data. Best next sources: 2016 videos or screenshots of a tree's health bar or target frame (yt-dlp +
  ffmpeg); the wiki tree prop pages in design/wiki, e.g. 'Deciduous Birch Tree (Medium)', whose size words can confirm
  the name-word rule; the Resources Guide (P1103); a runtime check of the names the 0.695 client shows for Resources
  rows 14-21 on a targeted tree.
- **Server change:** none (keep the size-word rule; the wiki prop pages' size words can be used to fill in palms and
  cacti if they list them)
- **STILL OPEN 2026-11-11 (client map, all waves):** Second pass found nothing new in the client. [P] Neither the tree
  .adr files (e.g. Biome_Ashfang_Trees_Cacti_Tall02.adr in Assets_086.pack: Base / Lods / CollisionData / tint and
  texture aliases only) nor any summary carry a profile or size. Resources 14/15/16/18/21 are just named 'Tree -
  Medium/Large/Small/Very Small/Very Large' (text 559210/559209/559208/560637/562052). Gathering-side summaries
  (HarvestingFlagHandler FUN_142f82fb0, ResourceDefinitionManager loaders FUN_143b979f0..) never map a model to a
  profile. The wiki prop pages don't help either: palms, banyans and dead desert trees all cost 60 Cut Plain Wood,
  pines and firs 250 Cut Striped Wood, cacti '?', so cost does not follow size. The only forum hit is 'large trees
  have about 2,250 hit points' (matches row 15). Which model is which size was live server data. Best next source: a
  2016 video (yt-dlp + ffmpeg in <tools folder>) of someone chopping a Feerrott palm (Palms_Curvy01 / Tall01) and an Ashfang
  cactus (Cacti_Tall01-03). Count the axe swings to fell each, or read how much of the health bar each swing takes,
  against a named-size tree cut with the same axe in the same clip.
- **Server change:** none (keep the size-word rule; palms and cacti stay Medium until a video shows otherwise)
- **ADVANCED 2026-11-11 (client map, third pass):** New measurement from a 2016 video. Video E1a9Od92SJk, 'Landmark
  (Everquest) - Testing the Beta(again) before launch', uploaded 2016-06-04, the same date as the launch exe. It shows
  the new-player tutorial in a Feerrott jungle, chopping with the starter axe; both trees give 'Plain Wood'. I
  measured the health bar with numpy on frames at 10 fps (bar track about 80 px at 640x360). Tree 1 (about 11:20-11:33
  in the video) has a straight, thick, segmented palm trunk with drooping fronds, and its outline includes the fronds.
  Readings, one per swing: 72, 62, 54, 44, 36, 28, 18, 8, gone. That is about 8-10 px a swing, so about 10 swings for
  the whole bar, or 10% of health per hit. Tree 2 (about 11:44-11:57) has a thin, smooth, curved trunk with a flared
  base and grey-brown bark like the banyans next to it; its top is never in frame. Readings: 68, 62, 58, 54, 49, 44,
  40, 34, 30, 27. That is about 4.5 px a swing (5.7%), so about 18 swings for the whole bar. One step about every 1.1
  s for both trees. Tree 2 has about twice tree 1's health. With the live Adventurer's axe at 80 damage
  (healthbar-d-sources.md §3), tree 1 is about 800 HP, which is Small (row 16, 750), and tree 2 is about 1,440 HP,
  which is Medium (row 14, 1500). Very Small/Small would need a 35-40 damage axe. Which model is which: I read the
  four Feerrott candidates' .dme bounding boxes and trunk radii from the packs (Assets_028/031/085/142). Palms_Tall01
  is 14 m tall with a straight trunk (centre about 0,0 at every height). Palms_Curvy01 is 15 m with a curved trunk
  (centre moves to 0.7,-0.3 by 11 m). Banyans_Small01 is 26 m tall, trunk radius 0.3-0.7 m, ground flare radius 3.1 m.
  Banyans_Small02 is 37 m. So tree 1 is Palms_Tall01 = Small [I strong: palm fronds, straight trunk]. Tree 2 is
  Banyans_Small01 = Medium [I: bark matches the banyans, thin trunk with buttress flare, taller than the frame]. Note:
  the 'Small' in a banyan's name does not mean the Small size row. Swing pace of about 1.1 s fits Harvesting Speed 50
  in June 2016, not the 60 in the 2017 capture. Still missing: Palms_Curvy01 (the thin palms with orange segments in
  the background were not chopped) and the Ashfang cacti. Searched with no result: yt-dlp searches 'landmark game
  harvesting trees 2016', 'landmark game chopping palm tree', 'landmark sony online entertainment harvesting wood
  cactus', 'everquest landmark tree harvesting axe', 'landmark feerrott 2016', 'landmark ashfang cactus' (no results),
  'landmark game palm heart wood', 'landmark 2016 gathering wood axe', 'landmark daybreak 2016 gameplay harvesting',
  'landmark launch 2016 first look tree chopping', 'landmark game cactus harvesting'. Every palm or cactus hit was
  from 2014 alpha/beta, when tree HP and axes were different. The wiki Jungle Palm (Curvy)/(Tall) pages have only the
  prop cost (60 Cut Plain Wood). I watched the whole 39-minute E1a9Od92SJk video as contact sheets: no desert or
  cactus section. Frames are in <scratch>\leads3\6\f1, f3 and hd. [needs: outside-data-not-found]
- **Server change:** Proposed, [I] from video E1a9Od92SJk: in Gathering.TreeSize, map
  Biome_Feerrott_Trees_Palms_Tall01 to Small (Resources row 16, 750 HP) instead of Medium. Map
  Biome_Feerrott_Trees_Banyans_Small01 (and probably Small02) to Medium (row 14, 1500) instead of the size-word Small.
  Keep Palms_Curvy01 and the Ashfang cacti at Medium until footage turns up. Keep it as a toggle-able table entry, per
  the live-default rule.
- **ADVANCED 2026-11-11 (outside data):** Model sizes from the 0.695 packs [P] (LOD0 .dme bounding boxes, DMOD v4,
  AABB after the DMAT block; script <scratch>\leads3\1\packfind695.py; models in <scratch>\leads4\B\dme), width
  x height m: Feerrott Palms_Tall01 8.6 x 15.0; Palms_Curvy01 7.9 x 15.9; Banyans_Small01 10 x 30; Banyans_Small02 22
  x 40; Ashfang Cacti_Tall01 4.1 x 8.3, Tall02 3.7 x 9.0, Tall03 3.3 x 7.5; SmallTree01/02 17 x 16; SmallDeadTree01 9
  x 15; MediumDeadTree01 9-11 x 19; Paddle_Medium01 24 x 24; Thornleaf_Medium01 19 x 28; DeadLog01 13.6 long, 4 high.
  [I] Against the third-pass measurement (E1a9Od92SJk: Palms_Tall01 Small 750 HP, Banyans_Small01 Medium 1500 HP),
  live's sizes follow model height, not the name: about 15-16 m Small (Tall01, SmallTree, SmallDeadTree), 19-30 m
  Medium (MediumDeadTree, Paddle, Thornleaf, Banyans_Small01). Palms_Curvy01 is within 1 m of Tall01 in every axis, so
  Small [I strong]. The cacti (7.5-9 m, half any Small tree) are Very Small (row 18, 350 HP) or at most Small [I
  medium]. No tree-chopping footage in rr6Tuv22M6c, Bn3TXu-prt4, sIDEvjUshdg, tujzufXo3-w, d3EBs-K_ZPI, uq-zSh3W4Dw,
  YouTube searches, a reddit archive (arctic-shift) search of r/Landmark 2016, or design/wiki cactus pages (sheets
  <scratch>\leads4\B\shm). Still open: [P] for the Curvy palm and cacti. Next: a 2016 video felling a cactus or
  Curvy palm with the Adventurer's axe, counting swings (Very Small 5, Small 10 at 80 damage); Sweeter g5sfyvyx160
  (2016-03-26) may show the tutorial chop.
- **Server change:** Proposed [I], as toggle-able Gathering.TreeSize entries defaulting to live: Palms_Tall01 and
  Palms_Curvy01 Small (row 16, 750); Banyans_Small01 and Banyans_Small02 Medium (row 14, 1500); Ashfang
  Cacti_Tall01-03 Very Small (row 18, 350) instead of Medium. A height rule (about 15-16 m Small, 19-30 m Medium), not
  the name.
- **ADVANCED 2026-11-11 (outside data):** Pass 5: Sweeter g5sfyvyx160 ('Landmark Episode 364 - New Start', 2016-03-26,
  pre-launch; download fixed with yt-dlp --js-runtimes node; clips <scratch>\leads5\B\g5hd_chop.mp4 /
  g5hd_early.mp4, frames hd\), Feerrott at night, health bar measured with numpy at 10 fps (track about 163 px). [P]
  From 4:16 every chop uses the Charmed Axe (chat '16:00:49 Charmed Axe x1'; recipe icon ax_226.png = hotbar slot 2).
  Four trees: (a) 4:16-4:24 and (b) 4:59-5:07 thin trunks about 0.65 m with flared base and leafy crown (looks like
  Banyans_Small01): 18.2-18.3 px a hit (11.2%), 10 hits; (c) 5:50-6:03 and (d) 6:40-6:52 thick straight trunks about
  2.8 m: 12.0 px a hit (7.4%), 14 hits. [P] ratio 1.52: among HP rows 350/750/1500/2250/3000 only Medium 1500 vs Large
  2250 fits, both giving about 165 axe damage [I]. Rough .dme vertex scan (trunk.py): trunk radius Small01 about 0.5-1
  m, Small02 1-2.3 m, Banyans_Large01/02 7-14 m (84-124 m tall). So (c)/(d) = Banyans_Small02 = Large [I], (a)/(b) =
  Banyans_Small01 = Medium [I strong] (matches E1a9Od92SJk: Adventurer's 80, 18 swings). Height rule: about 15-16 m
  Small, about 30 m Medium, about 40 m Large. Palms_Curvy01 and cacti not chopped in the 36 minutes (sheets shg5\);
  they stay [I] (Curvy01 Small, cacti Very Small). Next: a 2016 video felling a Curvy palm or a cactus (nearby Sweeter
  episodes about 355-380).
- **Server change:** Proposed [I], toggle-able Gathering.TreeSize entries defaulting to live: Banyans_Small02 -> Large
  (row 15, 2250) instead of Medium; Banyans_Small01 Medium (row 14, 1500); Palms_Tall01 and Palms_Curvy01 Small (row
  16, 750); Ashfang Cacti_Tall01-03 Very Small (row 18, 350); Banyans_Large01/02 stay Very Large (3000). Size by model
  height, not the name.
- **ADVANCED 2026-11-12 (outside data + runtime):** Pass 6. New [P]: launch-build chops with the Charmed Axe: Sweeter
  Bn3TXu-prt4 ('Landmark #1 LAUNCH DAY', 2016-06-11; chat '[05:30] Charmed Axe x1' and 'Charmed Pick x1' about
  1595-1730 s, axe in hotbar slot 3) chops an OceangreenHills Serpentine tree (twisted mossy trunk, grassland)
  1811.5-1823.9 s; sIDEvjUshdg (#2) 1038.8-1051.4 s the same tree type (Burled Wood). Bar measured with numpy at 10
  fps on 720p (track 565-729 px): both 13 steps of about 12.1 px (7.4%), 7 px left after hit 13, felled on 14 =
  March's Banyans_Small02-type tree (12.0 px, 14 hits). [I strong] only Medium:Large fits March's 1.52 ratio, so
  Charmed about 165 and the Serpentine is Large (2250). Pack .dme boxes [P]: Serpentine_ArchSmall01 19x42x30 m (36.7 m
  above ground), ArchSmall02 22x48x29 (44 m), Large01 34x87x117, Large03 73x74x70; the chopped tree is one tall
  S-shaped stalk = ArchSmall01/02 [I medium]; the name rule makes ArchSmall Small (750), the height rule (about 40 m =
  Large) predicts Large, as measured. R3KT S1EM9uG7XyU (2016-04-07) 445-461.6 s: a pale straight Everfrost trunk
  (Plain Wood) with the Founder's Pickaxe also 14 hits of 12.1 px (size open: Grove_Small01/02 38 m, Firs_Large 50-56
  m, Grove_Large 62-70 m, SpindlePine_Medium 15 m, Centipine_Medium 49-56 m). Palms_Curvy01 and cacti still not found:
  35 Sweeter episodes (355-377, hotfix video, #1-#17) scanned at 144p with a bar detector, hits checked on sheets;
  only #1, #2 and 2015 birches (LzLaqQgKnx4); BuzWeaver UTSh9zXjOJk 5:16 desert tree is 2014 beta; searches 'landmark
  desert biome 2016', 'landmark game ashfang' only 2013-14 trailers. Files <scratch>\leads6\G (bars2.txt,
  hd_bn1800.mp4, hd_si1030.mp4, hd_r3.mp4, chk\, scripts\bardet2.py, barmeas.py, aabb.py). Next: June-Sept 2016
  Ashfang / Feerrott footage from other channels; MJ mG15MIvfyTM (2016-03-24) by eye.
- **Server change:** Proposed, toggle-able Gathering.TreeSize entries defaulting to live: Serpentine_ArchSmall01/02 ->
  Large (row 15, 2250) [I strong], Serpentine_Large01/03 -> Very Large (3000) by height [I]; keep Banyans_Small01
  Medium, Banyans_Small02 Large, Palms_Tall01/Curvy01 Small, Ashfang Cacti_Tall01-03 Very Small [I]. Size by model
  height (about 15-16 m Small, about 30 m Medium, about 37-50 m Large), not the name.
- **ADVANCED 2026-11-12 (outside data):** Pass 7 (outside data). No footage of a Palms_Curvy01 or Ashfang cactus being
  felled; Curvy01 Small and cacti Very Small stay [I] by model height. Searched: about 90 YouTube queries (ytsearch40)
  in German, French, Polish, Russian, Spanish and Portuguese plus biome / tool / wood / event / month terms Jun
  2016-Feb 2017 (about 2,000 hits; dates for 400 candidates, 67 launch-to-shutdown; <scratch>\leads7\B dates.txt,
  dates2.txt); scanned with the bar detector and sheets: Yani 64 Onk3gRHqhqw (10 Jun 2016, savanna, mining only), Yani
  65 rjDhaKmxpB0 (Chaos Cavern), Marlos 2psduIEd4Qg (tutorial, creature bars), NOELonPC EjU1FQAmkvc, Feral Crafter
  ZjPNJOduAPU / uq-zSh3W4Dw / wTAMC9-H7G8 / rzekGqvN5gs / _gdPineABT0 / JjBBM-fx-ME / effYIV7Ph3U, MJ k0ynlxkudK4 /
  QM8px3A_6G8, One For All TV 6gTJTS2Y33A, Pentapod JbCWpm8RNE8, 6 finger wizard Farewell Tour 1-5, EnsignEdwards
  T2Z4P2-rTCk / CH_tsB9DvYQ, donbaby58 aAlBOZwk2os, illumANark AiZ4rMy9how (Dec 2016; 36-40 min on a sand-dune desert,
  mining only, no cacti seen, biome unconfirmed); archive.org / Dailymotion only 2013-15, Vimeo none, Bilibili needs a
  cookie, Arctic Shift 'goliath' / 'novatech' 0, 'cactus' timed out. Next: illumANark's desert section at 720p
  (2140-2340 s); Yani episodes after 65 (playlist URL); slow Arctic Shift retries ('cactus', 'palm').
- **Server change:** None new (keep the pass-6 height-rule proposal).
- **ADVANCED 2026-11-12 (outside data):** Pass 8 (outside data). None of the named sources shows a Palms_Curvy01 or an
  Ashfang cactus being felled; Curvy01 Small and cacti Very Small stay [I] by model height. [P] illumANark AiZ4rMy9how
  (2016-12-15, v0.691.1.132456) at 720p 2080-2480 s (<scratch>\leads9\B\vid2\il_desert.mp4; sheets fr\il_sheet.jpg,
  il_dense.jpg): the sand stretch (2187-2334 s) is an ocean beach with dark rock, a sandstone arch and an underwater
  swim; only grass tufts and ground plants, no cactus, palm or tree; mining only ('Marble', 'Tin Ore'); then a loading
  screen to a cave: a shoreline, not Ashfang [I]. [P] Yani: playlist PLP1b_Xf5GcPk6AB5k4MUOrUk_PFRD2jIU (70 entries)
  and the channel list (910 videos) have only one episode after 65, 'The End - R.I.P. Landmark' y9matkOKAls
  (2017-01-06), a build tour, no chop. [P] Arctic Shift: the whole r/Landmark archive 2016-01-01..2017-03-01 paged
  (205 posts, 1,680 comments; <scratch>\leads9\B\as, scripts\asdump.py): 0 hits for 'cact', 'palm', 'ashfang',
  'feerrott'; nothing for r/EQNLandmark or r/EQNext in 2016. Feral Crafter (00)-(03): grassland / coast, Plain Wood
  only. Paths left: Twitch re-uploads; imgur screenshot links in the dumped posts.
- **Server change:** None new (keep the pass-6 height-rule proposal).
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12 (user: close the rest as decisions after the final targeted
  round). Tree size follows model height, not the name word [P where measured: Palms_Tall01 Small 750 and
  Banyans_Small01 Medium 1500 (E1a9Od92SJk); Banyans_Small02 and Serpentine_ArchSmall01/02 Large 2250 (Charmed-axe hit
  counts, March and launch builds)]. Decision for the unmeasured models [I, by height]: Palms_Curvy01 Small (750,
  within 1 m of Tall01 on every axis), Ashfang Cacti_Tall01-03 Very Small (350, 7.5-9 m), Serpentine_Large01/03 and
  Banyans_Large01/02 Very Large (3000). All searches for a palm or cactus chop are listed in the pass 5-8 entries
  (Sweeter, Yani, Feral Crafter, illumANark, about 90 multi-language searches, the whole 2016-17 r/Landmark archive).
  Reopen if 2016 footage of a Curvy palm or cactus being felled turns up.
- **Server change:** Toggle-able Gathering.TreeSize entries defaulting to these values: Palms_Tall01 / Palms_Curvy01
  Small (row 16, 750); Banyans_Small01 Medium (row 14, 1500); Banyans_Small02, Serpentine_ArchSmall01/02 Large (row
  15, 2250); Serpentine_Large01/03, Banyans_Large01/02 Very Large (3000); Ashfang Cacti_Tall01-03 Very Small (row 18,
  350); otherwise by model height (about 15-16 m Small, about 30 m Medium, about 37-50 m Large).

### L242. Harvesting Damage of axes other than the Adventurer's (healthbar-d-sources.md §3; Abilities.ToolHarvestDamage)
- **Need:** stat 12 for the Charmed / Hotfoot / Whirlwind / Goliath axes, the crafted Logger's..Lumberjack's (1925-1928),
  the NovaTech extractors and the Founder's Pickaxe. Only the Adventurer's 80 is on disk (SendSelf.bin) [P]; ours: 80 for
  all, Goliath 1.5 × [I]. items.json u41_46[1] groups them (350 / 351 / 352 / 276-279) [P values, I meaning].
- **Try next:** wiki axe item images (tooltips), 2016 forum posts quoting tooltips, any other capture with an item record.
- **STILL OPEN 2026-11-05 (client map):** Not in the client: item stat values arrive per item from the server, and
  items.json 'stats' is empty for every definition [P]. The client map only gives the consumers: harvest cast time =
  constant / stat 13 + base (FUN_142e15ef0), and calculated-stat updates go through FUN_142e5d990. The wiki dump pages
  for Charmed, Goliath, Hotfoot, Whirlwind, Logger's, Lumberjack's, Woodcutter's and Treesplitter's Axes, the NovaTech
  Extractor and the Founder's Pickaxe carry no numbers ('Harvesting Damage' is a stub). Best next sources: 2016 videos
  of axe tooltips (<tools folder> yt-dlp + ffmpeg frames), archive.org copies of the wiki item images, forum posts quoting
  tooltips, or any other live capture with an item record.
- **Server change:** none (keep 80 for all axes and Goliath at 1.5x as [I])
- **STILL OPEN 2026-11-11 (client map, all waves):** Still not in the client. -
  gameData695/ClientItemDatasheetData.txt has 0 rows. ItemCategoryStatMappings.txt only maps stat ids to categories
  (stat 12 → categories 2, 34). items.json stats are empty, so values arrive per item from the server [P]. -
  design/forum 2015-04-16-54307 (crafting/harvesting changes) only says it in words: axes got a much higher damage
  stat and slightly less speed, higher tiers chop faster, and the top-tier Founder's Pickaxe line matches the highest
  crafted tier. No numbers. The 2014 'how stats work' thread gives beta-era pick values (297 damage), not usable for
  the 2016 axes. - Best next source: 2016 (launch-era) YouTube videos via <tools folder> yt-dlp + ffmpeg frames. Look for
  the item tooltip's 'Harvesting Damage' line for the Logger's / Woodcutter's / Treesplitter's / Lumberjack's,
  Charmed, Hotfoot, Whirlwind and Goliath axes, the NovaTech extractors and the Founder's Pickaxe tiers.
- **Server change:** none (keep 80 for all axes and Goliath at 1.5x as [I]; scale by tier per the 2015 note when
  numbers are found)
- **ADVANCED 2026-11-11 (client map, third pass):** New this pass: launch-era evidence on which axes existed and how
  they differ. Still no numbers. (1) Wiki image File:Goliath-axe.jpg was uploaded 2016-06-22, at launch. Fetched from
  the fandom API: imageinfo, then static.wikia.nocookie.net .../c/c5/Goliath-axe.jpg?cb=20160622122017, saved as
  <scratch>\leads3\3\wikiimg\G.png. It is an in-game tooltip from the recipe view: title 'Goliath Axe', type 'Axe',
  'Condition: 100%', description 'A slow, extremely powerful logging axe.' It has no stat lines; the recipe-preview
  tooltip shows none. The same description is client item 3261 in gameData695/items.json / en_us_data.dat, and Goliath
  Pick 3255 has the matching pick text. So Goliath = higher Harvesting Damage (stat 12) and lower speed (stat 13) [P
  direction, from the description]. The server's 1.5x Goliath is the right direction; the factor is still [I]. The
  same API listed Charmed-axe.jpg (2016-06-22), Hotfoot-axe.jpg (2016-06-22) and Whirlwind-axe.jpg (2016-06-27) at the
  same 287x233 size, so they are the same recipe-view tooltips (no stats). Their downloads hit a Cloudflare challenge
  page this pass. (2) items.json descriptions and u41_46 groups: Charmed / Hotfoot / Whirlwind axes and the Charmed /
  Whirlwind / Farseer picks all have u41_46 = [83,351,0,369,1,108]. Goliath axe and pick alone have
  [83,352,0,368,1,108]. The Adventurer's tools have [71,350,0,0,0,108]. The NovaTech Extractor / Holoseeker /
  Velocitizer / Harvestron have [80,354,0,367,5,108]. The Whirlwind text is 'grants a chance for increased harvesting
  speed', so its speed is a chance-based proc, not a higher base stat. Charmed = 'lucky bonuses to harvesting yields';
  Hotfoot = run-speed boost after a tree is felled. So the three special axes share one stat group [P], and only
  Goliath differs in power [P description]. (3) The Logger's / Woodcutter's / Treesplitter's / Lumberjack's axes
  (1925-1928) and the Hewer's..Overseer's picks are pre-launch tier tools. Their descriptions speak of mining tiers, a
  forum post of 2015-03-05 mentions the Lumberjack's Axe, and design/wiki/pages/Axe.wiki 'Axes by Tier ... as of June
  2016 (game launch)' lists only Adventurer's, Charmed, Hotfoot, Whirlwind and Goliath. Their values matter only for
  legacy items. (4) design/forum 2016-03-21-56259 says only 'Picks and Axes now have different abilities such as
  increased speed, damage, or resource bonus'. 2016-03-25-56508 says the Founder's Pickaxe 'should be better than the
  starting picks', and hotfix 2016-03-31-56713 says 'Founder's Pickaxe stats have been improved'. So the Founder's
  Pickaxe is above Adventurer's 80 [P direction], number not found. Searched this pass with no numbers: grep of
  design/forum + design/wiki for 'harvest(ing) damage' with digits (only the 2014 beta 297); every wiki page for the
  axes, picks, extractors and Founder's Pickaxe; gameData695 ClientItemDatasheetData.txt and
  CharacterStatSetMappings.txt (both empty, header only); items.json stats (empty); the LandmarkEmu packet dumps
  (Resources/PacketDumps: only SendSelf.bin carries an item record) and NetworkCaptures/_research; YouTube searches
  (yt-dlp, about 20 queries: axe / tool / Goliath / Charmed / Whirlwind / Hotfoot / NovaTech / Founder's Pickaxe /
  2016 harvesting). They returned only 2014 beta tool videos and 2016 streams. I took captions of 'Landmark with MJ:
  Launch!!' (Tn3pddaLDGw, 2016 launch) and frames at 44:50-46:20, every 5 s, after the 'better pickaxe' line at 45:39.
  They show harvesting with no tooltip open, and 360p is too small for tooltip text anyway. Feral Crafter S2E01
  (AnZOsn7464M, 2015-06-13) captions have no tool stats. [needs: outside-data-not-found]
- **Server change:** Keep Adventurer's 80 [P] and Goliath above it and slower (the description 'A slow, extremely
  powerful logging axe' is [P]; 1.5x stays [I]). Give Charmed, Hotfoot and Whirlwind the same base damage as one
  another (shared u41_46 group 351/369). Implement Whirlwind's speed as a chance-based proc ('grants a chance for
  increased harvesting speed'), not a flat base speed, if Abilities.ToolHarvestDamage / the speed stat model it as
  flat. Founder's Pickaxe: at least the Adventurer's values (the 2016-03/04 notes say better than the starter picks).
  Cite design/wiki Axe.wiki, items.json 3255/3261/3262 and the File:Goliath-axe.jpg tooltip in healthbar-d-sources.md
  §3.
- **ADVANCED 2026-11-11 (outside data):** Why no footage shows an axe's Harvesting Damage [P video]: Feral Crafter
  uq-zSh3W4Dw (2016-08-28, 720p; crops <scratch>\leads4\B\tt c_15.5.png, b_grid.jpg, f_249.png): the live tooltip
  of the NovaTech Harvestron shows only name, 'Exceptional Extractor', Condition 100% (99% later), description and
  hotbar hint; the Founder's Pickaxe tooltip only name, description and Soulbound. No stat block, so live tooltips did
  not show tool stats. [P code] The 0.695 tooltip fill FUN_14376a020 (part_0120.c:25400-25677) loops an item stat-id
  list (+0x100/+0x108) formatted by FUN_143518e50 into 'Stats'; TooltipItem.swf hides the panel when Stats is nil [I:
  the list comes from the item definition]. Sweeter Bn3TXu-prt4 (launch day, about 1496-1556 s,
  <scratch>\leads4\B\ax\r_256.png): the Replicator's Axe list = Adventurer's Logging Axe, Hotfoot, Goliath,
  Charmed, Whirlwind; the recipe pane shows no stats (confirms Axe.wiki). Weak [P caption 729-737 s]: 'my pick does
  just as much if not better' (opinion). Also searched: web, arctic-shift r/Landmark 2016, Feral Crafter captions
  00-12. Still open: stat 12/13 of Charmed, Hotfoot, Whirlwind, Goliath, Founder's Pickaxe, NovaTech extractors. Next:
  a 2016 capture with item records; footage of a named-size tree felled with one of these tools, counting swings
  (Goliath on Palms_Tall01 = Small 750 HP); footage of the Forge / ItemUpgradeStatsPanel view (relic texts
  560231/560232 name Harvesting Damage/Speed).
- **Server change:** No new values (keep Adventurer's 80/60 [P], Goliath 1.5x slower/higher [I],
  Charmed/Hotfoot/Whirlwind shared base group 351, Founder's Pickaxe at least Adventurer's). New: send no tool stat
  lines in item tooltips (live showed none for tools).
- **ADVANCED 2026-11-11 (outside data):** Pass 5: first measured tool damage beyond the Adventurer's, from Sweeter
  g5sfyvyx160 (2016-03-26, pre-launch; see L241). [P] Charmed Axe crafted on screen (recipe then 1500 Smelted Iron +
  3000 Cut Ruby), swing about every 1.0 s: on a Banyans_Small01-type tree (Medium 1500 [I]) 10 hits of 18.2/163 px,
  about 2 px left after hit 9; on a Banyans_Small02-type tree (Large 2250 [I]) 14 hits of 12.0 px, 6.5 px left after
  13: both bounds give about 161-167, best fit 165 (about 2x the Adventurer's 80; exactly 160 would need 15 hits on
  2250). [P] NovaTech Extractor (1:14-1:21, slot 3; recipe tooltip 2:48 'NovaTech's famous Mark I Extractor ...
  rapidly harvests trees as well as dirt, stone, ore, and gems'), swing about every 0.82 s: a straight trunk of about
  0.9 m in 7 hits of 27.4 px (1 px left after 6): about 248 if Medium [I medium], about 373 if Large. [P] Replicator
  lists then: Axe = Hotfoot, Goliath, Charmed, Whirlwind; Extractor = NovaTech Extractor, Holoseeker, Velocitizer,
  Harvestron. Goliath, Hotfoot, Whirlwind, other NovaTech tools and the Founder's Pickaxe not used. Caveat: 10 weeks
  before launch, stats still changing (hotfix 2016-03-31 'Founder's Pickaxe stats have been improved'). Next: a June
  2016+ clip of these tools on a known tree (Banyans_Small01 = Medium is the best reference) and the Forge stats
  panel.
- **Server change:** Proposed, toggle-able defaulting to live: Charmed Axe Harvesting Damage about 165 [P video
  2016-03, I tree sizes] instead of 80; Hotfoot and Whirlwind as Charmed (shared group 351); Goliath above Charmed and
  slower ([P] description, factor [I]); NovaTech Extractor about 250 [I] with about 0.8 s swing vs 1.0 s; keep
  Adventurer's 80. Mark these as 2016-03 values in healthbar-d-sources.md section 3.
- **ADVANCED 2026-11-12 (outside data + runtime):** Pass 6. [P] The Charmed Axe on the launch build matches March:
  Sweeter Bn3TXu-prt4 (2016-06-11) crafted at the Replicator (chat '[05:30] Charmed Axe x1'; launch recipe 1500
  Smelted Iron + 2250 Cut Ruby vs 3000 ruby in March), 1811.5-1823.9 s on a Serpentine tree: 13 steps of 12.1/164 px,
  7 px left, felled on hit 14, one swing about every 0.96 s; sIDEvjUshdg (#2) 1038.8-1051.4 s the same, 14 hits. On a
  Large tree (2250, L241) that bounds damage to 161-173, best 166 [I size]: the March value of about 165 held at
  launch. [P] Founder's Pickaxe: R3KT S1EM9uG7XyU (2016-04-07, after hotfix 2016-03-31 'stats improved') 445-461.6 s
  (slot 2 icon = the Founder's Pickaxe tooltip icon in Feral Crafter uq-zSh3W4Dw) on a pale Everfrost trunk: 14 hits
  of 12.1 px, 7 px left after 13, swing about every 1.04 s: about 166 if Large 2250 (fits the 2015-04-16 note that the
  Founder's line matches the top crafted tier), about 222 if Very Large 3000 [I]. Still not found: Goliath, Hotfoot,
  Whirlwind, the other NovaTech tools, a June 2016 NovaTech chop, the Forge / upgrade stats panel. Searched: Sweeter
  channel (870 videos listed; 35 Landmark episodes scanned with a bar detector), YouTube 'landmark game charmed axe',
  'landmark game goliath axe', 'landmark 2016 gameplay part 2 harvesting', 'landmark daybreak lets play episode 2016
  tree'; web 'Landmark 2016 forge relic axe harvesting damage'. Files <scratch>\leads6\G (hd_bn1800.mp4,
  hd_bn1600.mp4, hd_si1030.mp4, hd_r3.mp4, chk\b16_chat2.png, chk\r3_hot.png). Next: June-Sept 2016 clips of Goliath /
  NovaTech / Whirlwind on a Serpentine ArchSmall or Banyans_Small01; MJ launch streams by eye.
- **Server change:** Proposed, toggle-able defaulting to live: Charmed Axe Harvesting Damage 165 (launch-confirmed
  hits [P], tree size [I]); Hotfoot and Whirlwind the same (group 351); Founder's Pickaxe about 165 [I] with about 1.0
  s swing instead of 'at least 80'; keep Adventurer's 80, Goliath above Charmed and slower, NovaTech Extractor about
  250 [I, 2016-03]. Note in healthbar-d-sources.md section 3 that Charmed was measured on the launch build.
- **ADVANCED 2026-11-12 (outside data):** Pass 7 (outside data). No new numbers; Charmed about 165 stays the only
  measured value besides the Adventurer's 80. Searched: YouTube 'landmark goliath axe', 'whirlwind axe', 'hotfoot
  axe', 'novatech extractor', 'game axe', 'chopping trees', 'wood harvesting', 'cut plain / burled / striped wood',
  'heartwood', 'relic forge 2016', 'harvesting guide 2016' plus the multi-language sweep (L241): no launch-era hit
  with these tools; all new launch-era videos scanned with bardet2.py: no tree target bar (2psduIEd4Qg 2:43 / 3:15
  creatures; QM8px3A_6G8 53:18 / 53:52 false; AiZ4rMy9how 29:02 / 32:02 cave mining); full Feral Crafter (07)
  uq-zSh3W4Dw: no tree chop with a bar (mostly night NovaTech mining). Web '"Goliath Axe" Landmark', '"harvesting
  damage" landmark axe pick 2016': other games only; Arctic Shift 'goliath' / 'novatech' 0, 'whirlwind' timed out;
  archive.org, Dailymotion, Vimeo, Bilibili: nothing launch-era. Next: Feral Crafter (06) 0-e67KGLG6I and (00)-(03) by
  eye; slow Arctic Shift retries ('whirlwind', 'hotfoot', 'harvestron', 'velocitizer'); June-Sept 2016 Twitch
  re-uploads with NovaTech / Goliath on a Banyans_Small01 or Serpentine ArchSmall.
- **Server change:** None new (keep the pass-6 proposal).
- **ADVANCED 2026-11-12 (outside data):** Pass 8. New [P]: a Founder's Pickaxe chop on the launch build: Feral Crafter
  (01) 'A Brief History' 7FC7kQr78dE (2016-06-17), 720p 398.7-411.5 s (<scratch>\leads9\B\vid\fc01_chop.mp4; crops
  fr\fc01_hb.png, fc01_bar2.png, fc01_loot.png): hotbar slot 2 = the Founder's Pickaxe icon (leads4\B\tt\f_249.png); a
  thick twisted broadleaf trunk on a grassy coast, loot 'Plain Wood x3-x6'; bar track 575-738 px (letterboxed, found
  with scripts\bardet3.py): 727, 715, 703, 691, 679, 666, 655, 642, 631, 617, 605, 593, 581, felled = 13 steps of
  about 12.2 px (7.4 %), 6 px left, felled on hit 14, swing about 0.99 s: the same as R3KT S1EM9uG7XyU (2016-04, 14
  hits, 1.04 s) and the launch Charmed Axe (14 hits, 0.96 s). [I] the Founder's Pickaxe was unchanged April -> launch
  and matched Charmed per hit and per swing (about 165 on Large 2250, 222 on Very Large 3000; tree model not
  identified). (06) 0-e67KGLG6I is age-gated (not fetched, no sign-in); (00) gvVR8UyeXE8, (02) SI5ZbAac5Io, (03)
  yBwh2noZbJU and re-scans of (04), (07), (10)-(13): no chop. Arctic Shift all r/Landmark 2016-01..2017-02: 0 hits for
  whirlwind, hotfoot, harvestron, velocitizer, holoseeker, goliath, 'harvesting damage', 'hit points'; only [P] the
  2016-03-21 notes: NovaTech Extractors work on trees and nodes, each with a special effect (run speed boost, resource
  location). Still missing: Goliath, Hotfoot, Whirlwind and NovaTech values.
- **Server change:** Proposed, toggle-able defaulting to live: Founder's Pickaxe = Charmed Axe Harvesting Damage and
  swing (about 165, about 1.0 s; equal hit fraction [P], absolute value [I]); it also chops trees. Rest as in pass 6.
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12. Measured [P hit counts, I absolute via tree size]:
  Adventurer's axe 80; Charmed Axe about 165 (March and launch builds, 14 hits on Large); Founder's Pickaxe equal to
  Charmed per hit and swing (April and launch, 14 hits, about 1.0 s); NovaTech Extractor about 250 (March 2016, 0.82 s
  swing). Decision for the unmeasured tools [I]: Hotfoot and Whirlwind = Charmed (shared stat group 351); Goliath 1.5
  x Charmed with a slower swing (its description: bigger, slower); the other NovaTech tools (Holoseeker, Velocitizer,
  Harvestron) = NovaTech Extractor damage with their own special effects (2016-03-21 notes: run speed boost, resource
  location). Live tooltips showed no tool stats [P], so no tooltip lines are needed. Reopen if June 2016+ footage of a
  Goliath / Hotfoot / Whirlwind / NovaTech chop on a known tree turns up.
- **Server change:** Toggle-able values defaulting to: Adventurer's 80; Charmed, Hotfoot, Whirlwind, Founder's Pickaxe
  165 (about 1.0 s swing); Goliath about 250 with a slower swing; NovaTech Extractor and the other NovaTech tools
  about 250 (about 0.8 s swing) plus their effects; no tool stat lines in tooltips.

### L244. Who put a tree in target slot 9 on live (healthbar-b-harvest-target.md)
- **Need:** live's mechanism. Slot 9 is the client's own slot for a neutral entity (SetCurrentTarget) [P]; ours sends
  nodes neutral (LightweightToFullProp +0x90 = 1) and answers any node target request with slot 9 [I]. A featherweight
  object (AddFeatherweightObject 0x74, FUN_142cdd710: disposition 1 and a profile) would also be neutral [P code].
- **Try next:** a capture with tree traffic (the Courage session bins, if they turn up): which spawn packet trees used,
  and the TargetBase replies.
- **STILL OPEN 2026-11-05 (client map):** Nothing new proves live's spawn packet for trees. [P] client side: the
  lightweight-prop handler FUN_142cde1c0 and the featherweight handler FUN_142cdd710 both create normal client
  entities (both set the lightweight flag +0xcb4). SetCurrentTarget FUN_142d4e890 puts any neutral one in slot 9. The
  tree-logging action (ActionStateLogging, FUN_143730390 / hover FUN_1437327b0) picks any hovered entity that passes a
  requirement and writes no target slot. So the client accepts trees from either path, and only traffic shows which
  one live used. Best other sources: a capture with tree traffic (the Courage session bins), or 2016 videos (<tools folder>
  yt-dlp/ffmpeg) to see whether a selected tree showed the default ring (slot 9) and a Prop health bar.
- **Server change:** none (ours: LightweightToFullProp neutral + slot 9 answer stays)
- **ADVANCED 2026-11-11 (client map, all waves):** New [I]: Pheebe's capture parser was written against an official
  capture (LandmarkEmu commit 4b7fcd54, LandmarkEmulator.Parser/ZoneTimelineMarkdown.cs:15-29, 67, 103, 130). It lists
  PlayerUpdateAddFeatherweightObject first among the high-volume burst opcodes ('featherweights'), uses it as a
  first-of anchor, and names phase E 'World stream (featherweight / lightweight)'. So live most likely streamed
  featherweight objects in bulk at zone-in. [P]: a featherweight spawn (FUN_142cdd710) has disposition 1, a profile
  and collision, which puts it in slot 9 when selected. The client also upgrades a featherweight entity to a
  lightweight prop on the same guid: FUN_142cde1c0 clears the featherweight bit through FUN_142ec18a0
  (agent-prop-collision.md:78). That fits trees sent as featherweights and turned into props on demand. The reaping
  check FUN_142ea9e60 reads only flags and disposition, not the spawn type. There are still no capture files on Z:
  (search for pcap / pcapng / courage found none). Best next source: the official capture or its timeline
  (AgentShare/ZoneEntryTimeline.md) if it appears in the org repo (re/tools/org_sync.sh). Look at which models the
  AddFeatherweightObject bursts carry (tree / plant adrs?).
- **Server change:** none now. Ours stays: LightweightToFullProp neutral plus the slot 9 answer. If the capture shows
  trees as featherweights, stream them as AddFeatherweightObject 0x74 (disposition 1, profile) and upgrade them on
  request.
- **ADVANCED 2026-11-11 (client map, third pass):** New [P, static, this pass]: (1)
  BaseClient::HandlePlayerUpdateRemoveFeatherweightObject FUN_142ce6650 removes an entity only while its featherweight
  bit is still set. It calls vslot 100 (+0x320) = FUN_142ea0110, which returns +0x1461 bit 3
  (re/decomp_annotated_695/part_0065.c:20228, part_0074.c:3734). (2) SpawnProxiedProp FUN_142f8a800 calls the same
  getter and reuses a live featherweight entity on the same guid (part_0079.c:1586). The prop handler FUN_142cde1c0
  then clears the bit through vslot 101 = FUN_142ec18a0. So once an object has been upgraded to a lightweight prop, a
  late RemoveFeatherweightObject for it is ignored. The client is built for 'stream many cheap featherweights, upgrade
  the one you use to a prop'. (3) The featherweight packet (reader FUN_142c26530) carries u64 guid, u32 model (+0x20),
  u32 second actor id (+0x24, FUN_142ec4480 stores it at +0x2140; it is generic, also used by SetupLightweightNpc),
  transform float4s and a profile at +0x70. The handler FUN_142cdd710 hard-codes disposition 1 (+0x147c = 1).
  Disposition 1 is what sends a selected entity to slot 9 in SetCurrentTarget FUN_142d4e890. The profile is what
  TargetIsProfile 200-214 ('Target is Harvestable Tree') tests. The slot-9 mechanism itself is fully proven [P,
  healthbar-b-harvest-target.md section 1]: the client picks slot 9 for any neutral entity and sends
  TargetPacketRequestSetTarget 0xB5/2 {guid, 9}, and the server confirms with SetTarget sub 6. The question that
  remains is only which spawn packet live used for trees: featherweight or lightweight prop with disposition 1. Both
  give slot 9, and nothing on screen tells them apart (same model, ring, bar and name rules), so a video cannot settle
  it. Searched this pass, with no tree spawn traffic found: LandmarkEmu/NetworkCaptures (only
  _research/combat-loot-probe; its script reads only *AddLightweightNpc* and S_LootPinataBase bins from the Courage
  session 5IewoKPQE2BqKg6Q, and those bins are absent); Resources/PacketDumps (145-PropBase, 39/41/44/71 reference
  data, PropTints.bin, SendSelf.bin from the 2017-02-20 live login, TerrainCellManifest.bin; none holds spawn
  packets); find over Z: (depth 7) and <user folder> (depth 6) for *5IewoKPQE2BqKg6Q*, *AddFeatherweight*.bin,
  *AddLightweightNpc*.bin, *_S_LootPinata*, *ZoneEntryTimeline*, *.pcapng (nothing); a repo grep for ZoneEntryTimeline
  (only in notes); the LandmarkEmulator.Parser featherweight code (ZoneTimelineMarkdown.cs only); design/forum,
  design/wiki and trace/ for 'featherweight' (client-trace notes only, no live statement); YouTube searches 'landmark
  game chopping trees axe 2016', '"landmark" daybreak harvesting trees', 'landmark game 2016 trees harvesting' and
  'Landmark daybreak launch gameplay first look'. Those turned up mostly 2014-2015 videos (dates checked: ak6NCIPTqNA
  2014-04-10, OE_uN42ci8k 2015-07-13, cZosPytNRqI 2015-06-22, zzqGlrNktpY 2014-12-24, 41yi-2Ixifs 2014-02-13). The
  2016 ones (E1a9Od92SJk 2016-06-04 with no captions, 394g6S5lJVU 2016-06-04 with commentary captions and no tree
  moment, UTSh9zXjOJk 2016-06-07) cannot show the packet type anyway. The only remaining source is the official
  capture Pheebe's parser was written against (LandmarkEmulator.Parser/ZoneTimelineMarkdown.cs, commit 4b7fcd54) or
  the raw Courage session bins: take the model ids of the AddFeatherweightObject 0x26/0x74 bursts and see whether they
  are tree or plant adrs. [needs: outside-data-not-found]
- **Server change:** None now. Ours stays: LightweightToFullProp with disposition 1 plus the slot-9 answer. If a
  capture shows trees as featherweights: stream them as AddFeatherweightObject 0x74 (disposition 1, profile 200-214 at
  +0x70) and upgrade the one in use with AddLightweightProp on the same guid. The client keeps the upgraded entity
  even if a RemoveFeatherweightObject arrives later (FUN_142ce6650 guard).
- **ADVANCED 2026-11-11 (outside data):** Re-checked the only remaining source. [P] The org repo
  Landmark-RE-Build/LandmarkEmu (read-only API): newest main commit e38f5e66 (2026-10-31), newest PR #21 (closed),
  branches as in the local mirror, no other repos but .github; no capture or AgentShare/ZoneEntryTimeline.md
  published. [P] All objects in the history of LandmarkEmu (1439 commits) and the org mirror searched for AgentShare,
  ZoneEntryTimeline, *.pcap*, Courage, 5IewoKPQE2BqKg6Q and *.bin outside Resources/PacketDumps: only parser sources
  (PcapUdpReader.cs, ZoneTimelineMarkdown.cs, Capture*.cs) and NetworkCaptures/_research/combat-loot-probe; no session
  bins ever committed. combat-loot-probe/loot-outcomes.tsv (140 loot rows, underground y about -780 to -843) has an
  unreliable NPC position column and no featherweight or tree data. The question stays: slot 9 is proven for any
  neutral entity [P]; only traffic shows whether live sent trees as AddFeatherweightObject 0x74 (disposition 1,
  profile +0x70) or LightweightProp with disposition 1. Next: the raw Courage session bins
  (5IewoKPQE2BqKg6Q_session\bins); watch org_sync.sh for them (no outreach).
- **Server change:** None now. Keep LightweightToFullProp with disposition 1 plus the slot-9 answer. If a capture
  shows featherweight trees: stream AddFeatherweightObject 0x74 (disposition 1, profile 200-214) and upgrade with
  AddLightweightProp on the same guid.
- **ADVANCED 2026-11-12 (client code + data):** 2026-11-12: the client can show a harvestable tree through either
  path, so the client alone does not settle it, but the evidence now leans to featherweights [I strong]. [P data]
  ProfileDefinitions 200-214 are 'Tree: Very Small..Very Large: Plain / Burled / Striped Wood' (texts 562065-562079),
  no model / type / faction, only LOS 2.75 and capsule 0.3; RequirementExpressions 20 'Target is Harvestable Tree' =
  profiles 200-214 (34 adds plants 90 / 91 / 296). [P code] both spawns carry the same tree fields: profile
  (featherweight +0x70 or lightweight base +0x1a0, both via FUN_142ec55e0 into +0x1474, read by TargetIsProfile
  FUN_143710dd0), persistent effect (+0x74 / +0x278 into +0x1588, FUN_142eb15f0), model, transform, scale; both set
  +0xcb4 and join +0x28118, so FUN_142f87230 sends FullCharacterDataRequest (FUN_142ebdc90) for either; health by
  SetCharacterResource 0xC4/2 by guid on any entity. The featherweight bit (vslot 800 = FUN_142ea0110) has only two
  readers: the remove handler FUN_142ce6650 and the reuse in SpawnProxiedProp FUN_142f8a800. Differences [P]: (1) only
  the featherweight sets disposition 1 (+0x147c) at spawn; AddLightweightProp FUN_142cde1c0 / base FUN_142d54040 never
  write it, so a lightweight tree is neutral (slot 9) only after LightweightToFullProp +0x90 or SetDisposition 0x14;
  (2) a featherweight gets no transient id (registration in +0x20100 only on fresh create with +0x1464 != a .bss
  sentinel), and LightweightToFullProp FUN_142cdf400 finds entities by transient id (FUN_142f85340), so it probably
  cannot reach a featherweight-only tree: health by guid, or an upgrade with AddLightweightProp on the same guid; (3)
  a featherweight carries no name / interaction / editable-property data. The built-in neutral + tree profile +
  collidable, the same-guid upgrade, the ignored remove after an upgrade and the featherweight bursts in the org's
  capture parser all fit trees as featherweights. Still open [P]: traffic proof (the Courage session bins / an
  official capture, model ids in the 0x26/0x74 bursts), watched through org_sync.sh.
- **Server change:** None required (LightweightToFullProp with disposition 1 plus slot 9 works [P]). If switched to
  featherweights (behind a setting): AddFeatherweightObject 0x74 (profile 200 + 3*size + wood at +0x70, model,
  transform, scale), Health by SetCharacterResource 0xC4/2 by guid (not LightweightToFullProp), upgrade with
  AddLightweightProp on the same guid only when needed.
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12. [P client] profiles 200-214 are exactly the tree profiles
  ('Tree: Very Small..Very Large: Plain / Burled / Striped Wood'); only the featherweight path sets the neutral
  disposition (slot 9) at spawn, featherweights have no transient id (health by guid, upgrade by AddLightweightProp on
  the same guid), and the org's capture parser expects featherweight bursts. Decision [I strong]: live sent trees as
  AddFeatherweightObject 0x74 and upgraded the one in use. Our LightweightProp + disposition 1 path also works on the
  client [P], so the switch is optional. Reopen if a live capture (Courage session bins or an official capture,
  watched through org_sync.sh) shows otherwise.
- **Server change:** Behind a setting (default featherweight = live): stream trees as AddFeatherweightObject 0x74
  (profile 200 + 3*size + wood at +0x70, model, transform, scale), health by SetCharacterResource 0xC4/2 by guid,
  upgrade with AddLightweightProp on the same guid when targeted; keep today's LightweightProp path as the other
  option.

### L250. Props under a selection Delete / Cut on live (voxdel-d)
- **Built [I]:** the props standing in the box that the player may remove are taken down and refunded as materials (help
  page Tools_Large.html; P2954; P0036). Unknown: whether live's undo of the Delete brought the props back, and which box
  (the copy's size + 1 voxels is used).
- **2026-11-01 (selection-offset.md; local/selection-props d0b4b6dd):** the box is now the visible one [P]
  ([(G − ½)v, (G + S − ½)v]) for Delete, Cut, Copy and Save Design props and for Get Inspired / the placed-design check
  (was [G·v, (G + S)·v] for Delete, [G·v, (G + S + 1)·v] for the rest); copied props are measured from clipboard grid
  point 0 = (G − 1)·v and land on their voxel for every on-grid turn and off-grid; the props' on-grid turn is built from
  the request's rows (it was the transpose since org #12). **Tie rule [I, ours]:** a pivot on a face counts half-open,
  [min − 1 cm, max − 1 cm) per axis: on the floor taken, on the top left. **Still open:** live's own tie rule and box;
  live's undo of the props; whether the client's paste preview shows PropData offsets from its clipboard grid point 0
  (not traced); in-game check of a quarter-turned paste with props (facing).

- **2026-11-01 (814df329):** tie rule now a body point 2 cm along the prop's up axis (floor props taken, props on the
  box's top left; wall / ceiling props go with the side their body is on) [I, L263].
- **ADVANCED 2026-11-05 (client map):** Client part answered [P, from a scan of the code]: the paste preview shows no
  props. The 0xF4/6 ClipboardData handler FUN_143162750 copies the PropData array into the clipboard at +0xf0. The
  only readers of +0xf0 are the paste request FUN_1431642e0, which sends the array back unchanged in the
  SelectionAreaRequest, and the content / material checks FUN_1436cbd60 / FUN_1436cc8c0. The per-frame preview
  FUN_1436cc520 draws only the VoxelFarm CClipboardData. So pasted props appear only where the server places them.
  Still only on live: the tie rule and box live used, and whether undo of a Delete brought the props back. Try: 2016
  videos of selection Delete / undo with props (<tools folder> yt-dlp / ffmpeg), the forum search for 'undo' + 'props'.
- **Server change:** none (drop the 'paste preview origin' item from the open list)
- **ADVANCED 2026-11-11 (client map, all waves):** New [P, live player report]: forum thread 57064 '[Feedback] Story
  Tools' post #199 (Bugfinder, 20 Sep 2016, post-launch; design/forum/all/2016-05-04-57064-feedback-story-tools.md
  line 3814). The player says that hitting selection Cut instead of Delete 'ate the npc and props', and that undo puts
  them back but with their options reset. So on live a selection Cut took the props (and NPCs) in the box, and undo
  restored them as props, losing their rule-set / Story Tools settings (defaults). An older note, 'Props should now
  work correctly with add/delete/pickup and undo/redo' (Update Notes 02.07.14, wiki), is from 2014 and too early to
  count. Still only on live: the exact box and face tie rule. Best next source: 2016 YouTube build videos (<tools folder>
  yt-dlp/ffmpeg, frames) where a selection Delete/Cut box cuts through props resting on its floor or top face. Note
  which of those props disappear.
- **Server change:** Make undo of a selection Delete/Cut restore the props it removed as placed props at their old
  transforms, taking back the materials refunded, with their per-prop settings reset to defaults (as live). Put it
  behind a setting that defaults to live behaviour, with an option to keep the settings.
- **ADVANCED 2026-11-11 (client map, third pass):** Live's undo is already answered (forum 57064 post #199,
  2016-09-20: Cut took props and NPCs, and undo brought them back with their settings reset). New [P, player reports],
  this pass: design/forum/all/2015-12-08-55919-holiday-update-notes-12-09-2015.md:232, Fredelas, 9 Dec 2015, thread
  55919 post #16, quoted again at :240 and :249 and answered by the developer Domino at #17 without correcting it. The
  post says selecting and pressing the Delete key 'will deconstruct props anchored within that selection (and return
  their resources)'. So live took a prop by its anchor point, not by its bounds, which matches our pivot-in-box rule.
  Also 2016-08-29-57902-game-update-august-29-2016.md:439 (Fredelas, 29 Aug 2016, #43): to recycle a prop, select 'the
  prop and some blocks (or air)' and press Delete, so a box around the prop takes it. The client help page
  testcopy695/HelpPages/Tools_Large.html says 'Both cut and copy affect props as well as blocks', 'Cut props are
  refunded' and 'DELETE will remove both props and voxels'. New [P, client]: the box is the only thing the client
  sends. ClientSelectionAreaRequest (writer FUN_14315ae20, voxdel-a-client-delete.md section 4) carries the box and,
  for Delete, no prop list. So which props are taken was decided only on the live server, and no client code holds a
  face tie rule. Still open: live's exact tie rule for an anchor lying exactly on a box face. Searched this pass:
  design/forum/all and design/forum/patches (greps for prop with
  selection/copy/paste/cut/delete/undo/edge/partial/anchor/pivot/inside/outside), design/wiki/pages (Selection
  Tool.wiki has no prop text, and no anchor or pivot rule anywhere), the 0.695 HelpPages (no anchor text), and YouTube
  searches 'landmark everquest selection tool delete props', 'landmark selection tool tutorial copy paste delete',
  'landmark game build tutorial selection tool 2016', 'landmark copy paste props selection', 'landmark tips selection
  tool props delete' and 'landmark daybreak building guide selection 2016'. Every selection video found is from 2014:
  _L3QOWeU4v0 2014-08-18, 3vT8tBFTbkM 2014-04-20, ZMmiAzMC9wA 2014-04-20, 2Yomy4dvjhA 2014-10-22, X2wZiKg6Xfg
  2014-08-10. The 2016 ones (zSZst8c90Pg 2016-06-05 UI basics; J-YDmIWHMzM 2016-06-09, 2 h 20 min) show no box cutting
  through props on a face. No video was downloaded, since none was relevant. [needs: outside-data-not-found]
- **Server change:** Keep the pivot/anchor-in-box rule (live: 'props anchored within that selection'). The face tie
  stays ours (L263 body point). As the 11-11 pass said: make undo of a selection Delete/Cut restore the removed props
  at their old transforms and take back the refunded materials, with per-prop settings reset to defaults (live). Put
  it behind a setting that defaults to live, with an option to keep the settings.
- **ADVANCED 2026-11-11 (outside data):** New [P video]: Pentapod 'Landmark Demo: Important differences between the
  delete TOOL and the delete KEY' (5plF7YtYpVg, 2015-06-24, client v0.498.1.111380; frames <scratch>\leads4\C\p
  g62.jpg, h70.jpg, h_undo.png). 63 s: a table prop is placed on a voxel disc; 65-71 s a selection box (21 x 11 x 8)
  is drawn around the prop and a column base; 72.5 s the Delete TOOL inside the box erases the voxels and the prop
  stays (73-77 s); 77.75 s the Delete KEY clears the selection and the prop disappears; 80.0 s the first undo brings
  the prop back at its old spot while the voxels are still missing; 80.25 s the second undo brings the voxels back. So
  the Delete key took the props anchored in the selection, the Delete tool did not, and undo of the Delete key
  restored the prop at its old transform as its own undo step. Matches the official notes of 26 Mar 2015
  (design/forum/all/2015-03-26-54066-game-update-notes-26-march-2015.md:74: the Delete key converts props in the
  selection back into resources; with the Delete TOOL only voxels are deleted and props remain), forum 55919 #16 (Dec
  2015, 'anchored within that selection') and 57064 #199 (Sep 2016, undo restores props with settings reset). The 0:52
  erase in 7MIP295YYtg was the Delete tool, not the key. Still open: live's tie rule for an anchor exactly on a box
  face (no clip found; searches in <scratch>\leads4\C\search1.txt / search2.txt, Pentapod / Eleven06 / Verlin
  2015-16 lists), and whether undo took back the refunded materials. Next: a 2016 video with a floor-flush selection
  and props on that floor; untested Pentapod demos P0sZ4vow6R4, 8zTYbjlNQ74, wLlieCLUj40.
- **Server change:** Keep: the Delete key and Cut take props anchored inside the box. A Delete-tool brush inside a
  selection leaves props alone (live). Make undo of a selection Delete/Cut its own undo step restoring the removed
  props at their old transforms and taking back the refund; per-prop settings reset to defaults (live, 57064 #199),
  behind a setting defaulting to live. The face tie rule stays ours (L263).
- **ADVANCED 2026-11-11 (outside data):** Pass 5. Undo and materials [P official notes]: hotfix 2015-03-31
  (design/forum/all/2015-03-31-54153-hotfix-notes-31-march-2015.md:44) 'Placing a prop from the prop palette then
  using undo now disassembles it rather than dropping the item into your inventory'; known issue 2015-03-26
  (54066:16); update 2014-05-22 (38569:70) undo refunds go to overflow when the inventory is full; update 2016-06-07
  (57252:100) 'Props that have been duplicated should now undo correctly'. So live's undo settled props in resources
  both ways; [I strong] undoing a Delete-key/Cut recycle re-placed the prop and charged back the refund (else
  delete/undo would duplicate materials, which the June 2016 fix closed); no post states the charge-back outright. Tie
  rule, weak hint [P video, I meaning]: Pentapod wLlieCLUj40 (2015-06-10; clip <scratch>\leads5\B\pk_hd2.mp4, sheet
  pk\hd_copy.jpg) at about 489-491 s draws a 13x5x2 box snug around a counter with drawer-pull props on its front
  face, widens the depth from 2 to 3 units past that face, then copies; the paste at 492 s carries the pulls: she
  pushed the box past the face rather than trust a flush face. 602-612 s inconclusive. 8zTYbjlNQ74 and P0sZ4vow6R4
  show no props. Still open [P]: live's rule for an anchor exactly on a box face. Next: a 2016 Delete/Cut with props
  flush on a box face; other Pentapod 2015 prop demos.
- **Server change:** Keep the anchor-in-box rule and the L263 body-point tie (a 2 cm body point on a wall-mounted prop
  lies just outside the voxel face, which fits Pentapod widening the box). Undo of a selection Delete/Cut is its own
  undo step restoring props at old transforms and charging back the refund [I strong]; if the player lacks the
  materials, refuse or restore only what they can pay (toggle-able). Per-prop settings reset to defaults (live, 57064
  #199), behind a setting defaulting to live.
- **ADVANCED 2026-11-12 (outside data + runtime):** Pass 6. Live's rule for an anchor exactly on a box face is still
  not found. (1) Pentapod 5plF7YtYpVg re-checked at full resolution (frames 64, 70, 72.6, 73.3, 76 s; crops
  <scratch>\leads6\G\pen\z.png, grid.png) [P]: the 21x11x8 box's floor lies at the bottom of the sunken pit,
  several units below the table's feet; after the Delete TOOL the table stands on a floor slab inside the box, so the
  anchor was inside the box, not on a face: the clip does not decide the tie [I strong]. (2) Captions of all 23
  Pentapod Landmark videos (list <scratch>\leads6\G\penta_list.txt; psubs\*.txt) searched for prop with
  select/delete/cut/copy/paste/box/edge/inside: only the known 5plF7YtYpVg line and wLlieCLUj40 'take a copy of that
  prop'; Building 107 (U3UauKbQcxc, 2015-06-03) places drawer-handle props by ALT-duplicate in tweak mode (1512-1586
  s) without selecting them; Total Beginner's Guide (1zhZ_FJiUGQ, 2015-07-29) places table / chest props (1585-1677 s)
  without Delete or Cut. (3) Sweeter's post-launch building episodes #3-#17 (June-Aug 2016): selection boxes on bare
  floor (#4 5kUdbpS3vI4, 26:04-26:23), walls and roofs (#9, #12, #16), no props in or on a box. Next: Sweeter's
  window/door episodes (#8 6Z9_ja3ROxA, #9 LNKmpXoix2c, 375-377) frame by frame for a selection Delete or Cut next to
  window/door props; 2016 Daybreak / MJ build streams; forum posts on props left behind after a Cut.
- **Server change:** None new. Keep the anchor-in-box rule for the Delete key and Cut, the L263 body-point tie (ours,
  [I]), the Delete tool leaving props, and undo as its own step restoring props at old transforms, charging back the
  refund, per-prop settings reset (live 57064 #199), behind a setting defaulting to live.
- **ADVANCED 2026-11-12 (client code + data):** Client side 2026-11-12 [P]: the client never decides which props are
  in a selection; no client code tests a prop's anchor, pivot or bounds against the box. Copy / Cut / Delete
  FUN_143161530 -> FUN_143165700 builds ClientSelectionAreaRequest from the action, the box (cell / origin / size),
  the claim guid (FUN_143162230), the cell-version list and the client's own voxel copy (FUN_143160530 ->
  FUN_143b922a0 -> FUN_143fb1030); its PropData array stays empty (constructor FUN_14315e0a0). Save design
  FUN_143165440 (action 3) is the same, no PropData (the client-map line 'selected prop data' for FUN_143165440 is
  wrong). The VoxelSelectionCursor code never touches entities (FUN_143794700, FUN_1436ea360, FUN_1436f4960,
  FUN_143794630, vf57-59 -> FUN_143160f40 / FUN_143161100 / FUN_143161140): no prop highlight for a selection. The
  only client box-vs-props query is the PropTintTool FUN_14373b640 (PhysX box overlap, type 0x10, permission
  FUN_14373b020, tint preview FUN_14373a880). FUN_14310f910 collects template-instance GUIDs per cell, not props.
  FUN_1436cd420 turns clipboard PropData for the paste request only. Clipboard props come only from the server's
  ClipboardData 0xF4/6 (FUN_143162750) and the paste sends them back unchanged. So live's face tie rule lived only on
  live's server and nothing the client showed limits it. Next: outside data only (Sweeter window/door episodes #8
  6Z9_ja3ROxA, #9 LNKmpXoix2c frame by frame; a capture of a SelectionArea reply).
- **Server change:** None. Keep the anchor-in-box rule and the L263 body-point tie behind its setting (the client
  echoes whatever PropData the server sends). Docs: correct the client-map description of FUN_143165440 (it sends no
  prop data).
- **ADVANCED 2026-11-12 (outside data):** Pass 7 (2026-11-12). [P] Sweeter #8 6Z9_ja3ROxA (1594 s) and #9 LNKmpXoix2c
  (2353 s) checked start to end at one frame per 4 s (sheets <scratch>\leads8\B\sh\*.jpg; 1080p around #8 305-350
  s; no captions): windows and openings are voxel work (paint passes, yellow shape / paste previews cutting pentagon
  openings); at about 1184-1212 s a grey pentagon voxel slab on bare ground is boxed and copied; in #9 pentagon window
  frames built on bare ground are boxed (floor flush with the ground), copied and pasted into the walls (about
  1200-1900 s). No prop inside or on a face of any selection box; doors never selected; no Delete or Cut of a box
  holding props. Status unchanged: Delete key and Cut take props anchored inside the box (forum 55919 #16; Pentapod
  5plF7YtYpVg); undo restores them with settings reset (57064 #199); the client never decides which props are taken
  (11-12 client pass). Still open: live's rule for an anchor exactly on a face. Next: Feral Crafter 'Landmark 2016 -
  (12) Pt2 The Build' JjBBM-fx-ME (Dec 2016); MJ 'Looking at builds' JXOBNgCNqFQ (Jan 2017); Sweeter 375-377
  (dj3lQGOM740, OVRgCE0S4y8, ji7WQ35S7A8) for a Delete / Cut next to door or window props; a capture of a
  SelectionArea reply.
- **Server change:** None. Keep the anchor-in-box rule, the L263 body-point face tie behind its setting ([I], ours),
  the Delete tool leaving props, and undo restoring props at old transforms, charging back the refund, settings reset
  (live 57064 #199), behind a setting defaulting to live.
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12. [P] the Delete key and Cut take props anchored inside the
  selection box (26 Mar 2015 notes, forum 55919 #16, Pentapod 5plF7YtYpVg), the Delete tool leaves props, undo
  restores the props at their old transforms as its own step with settings reset (57064 #199) and the refund is
  charged back [I strong, live undo / refund symmetry]; the client never decides which props a selection takes (it
  echoes the server's PropData) [P]. Decision for the face tie [I]: our L263 body-point rule (a prop belongs to the
  box when its body point, 2 cm into the prop from its anchor face, lies inside), which agrees with Pentapod widening
  a box past a face to carry wall props. Reopen if footage of a Delete / Cut with a prop exactly on a box face turns
  up.
- **Server change:** Keep the anchor-in-box rule with the L263 body-point tie behind a setting; Delete tool leaves
  props; undo of a selection Delete / Cut restores props at old transforms, charges back the refund (refuse or partial
  if the player lacks it, toggle-able), resets per-prop settings (default live).

### L255. Interaction reach and the held-tool outline (highlight-a-client.md, highlight-b-server.md)
- **Found [P]:** the hover highlight is red out of reach and gold in reach (box gap <= max(entity, player +0x4118)); our
  replies (type 3, range 6, outline 1) are correct; a held tool's slot-1 outline can cover it. The user's "red even up
  close with an axe or pick" went away after a fresh login with the axe target rule (2026-10-31).
- **Need:** live's reach (we send 6 m; the client default is 10 m) and whether a held pick covers the highlight too.
- **Try next:** compare 6 vs 10 m in game; test with a pick held; tool-held trace notes trace/0695/highlight-c/d (if written).
- **ADVANCED 2026-11-05 (client map):** The pick question is answered [P]: - A plain pick (ability type 3 only →
  ActionStateMining) does not outline entities. Mining Begin FUN_143734ae0 only creates the voxel brush preview (0x370
  object at +0x40). SetIndicatorTransform FUN_1437358b0 only moves that brush. Hover vfunc 39 is the shared base
  FUN_1437324a0, which only forwards clicks. - So a held Adventurer's Pick leaves the interaction highlight (slot 3)
  visible. - Only the axe (Logging, highlight helper mode 3 from FUN_143734a80, slot 1), the sickle (Reaping) and the
  dual-tool Pickaxes (ActionStateDualTool vfunc 39 FUN_1437324d0, mode 5) put the fixed slot-1 outline over it. Still
  missing: live's per-entity reach (InteractionInfoReply +0x24). The live ClientGameSettings capture gives the 10 m
  default, but no live 0x6A capture exists. Best next sources: a runtime comparison of 6 m and 10 m with the test
  client (TestPlayer2), or 2016 videos showing how far away a station's highlight turned gold.
- **Server change:** none for the pick. Consider sending range -1 (client default 10 m from ClientGameSettings) or 10
  instead of 6. Between 6 and 10 m the highlight shows red although the station still opens. Decide after the 6-vs-10
  m in-game check.
- **STILL OPEN 2026-11-11 (client map, all waves):** The pick question was already closed on 11-05. Live's per-entity
  reach (InteractionInfoReply +0x24) is server data. The client has no data-table column for it (gameData695 has no
  INTERACT*_RANGE / DIST column). The only client hint is the console variable 'draw_interaction_range_debug_info'. No
  live 0x6A capture exists in re/out. New link [P, craft-a-client.md §2]: the same range sets when the client closes a
  crafting station window by distance. FUN_142f3e640 arms a DistanceChecker with radius = entity range (or
  ClientGameSettings +0x326d0, 10 m) x 1.3 (DAT_1446ccf78). That is 7.8 m if we send 6, and 13 m with 10 / -1. It only
  applies once the server sends the station guid in sub 7. Best next source: 2016 videos via <tools folder> yt-dlp/ffmpeg.
  Look for a player walking up to or away from a crafting station or chest, and estimate (in station widths) the
  distance at which the outline turns red to gold, or at which an open station window closes by itself. ~6 m against
  ~10 m (or 7.8 against 13 m for the close) picks the value.
- **Server change:** none yet. If the footage shows ~10 m, send range -1 (client default) or 10 instead of 6. Pick it
  together with arming sub 7 (station guid), because the window close distance is 1.3 x this range.
- **ADVANCED 2026-11-11 (client map, third pass):** NEW [P video], Sweeter Bn3TXu-prt4 (launch day, 10 Jun 2016),
  23:09.9-23:10.7 (1389.9-1390.7 s; sheet <scratch>\leads3\2\sw\b.jpg). The player runs between a Repair tower and
  a Replicator. At about 3-6 m from either station's base neither station shows any outline, red or gold, although
  both are well inside 10 m. The tower turns gold with the HUD hint '[F] Repair' only when the player passes about 1.5
  m from its base. The Replicator turns gold with '[F] Craft' only at about 0.5-1 m (between 1 and 2.5 m box gap).
  After that it stays gold while the player stands at it. Olgrey mRL8wKF36u4 (24 Mar 2016, hub Replicator, 2568-2640
  s): hovering at about 3-5 m shows red, but standing next to it also shows red. It turned gold only about 1.5 s after
  the crafting window opened, then stayed gold at about 3-4 m while walking away. So in that March build the colour
  followed the reply type, not the distance, and that footage cannot separate 6 m from 10 m. What this proves against
  our server: our replies (SphereRadius -1, range 6; highlight-b-server.md:25) give no proximity outline or hint at
  all, and a red hover outline from 6 to 10 m. Live showed a proximity-triggered gold outline plus the '[F] <verb>'
  hint only within about 1-2 m of the box, and nothing farther out. Two client mechanisms fit (highlight-a-client.md
  §1c/§1d): (a) a small proximity sphere (reply +0x20, roughly 2-3 m from the pivot) with any reach at least that
  large; (b) state bit 44 ('gold only') with a short reach (+0x24, about 2 m). Neither fits '10 m sphere plus 6 or 10
  m reach without bit 44'. Live's exact reach number is not in the footage. Searched: captions plus frames of
  mRL8wKF36u4 (42:20-44:36) and the Bn3TXu-prt4 crafting stretch (23:00-28:00), and probe frames of Tn3pddaLDGw.
  [needs: runtime-test] Test: Dev server, test client TestPlayer2 via re/dlogin.sh tester2 2, next to a placed crafting
  station (Replicator) on a flat build site. No Frida is needed. Restart the dev world gracefully between variants,
  say so, and close the client afterwards. Variants of the station's InteractionInfoReply (InteractionMessages.cs): A
  = the current values (sphere -1, range 6, outline 1); B = sphere 2.5, range 6; C = sphere -1, range 2, plus 0x51
  UpdateCharacterStateDelta set = 1<<44 on the station. For each variant: (1) start TestPlayer2 8 m from the station with
  the cursor off it (the server position log gives the distance) and walk straight in; note the box gap at which an
  outline first appears, its colour, and whether '[F] Craft' shows; (2) hover the station from 3, 5 and 8 m. Read the
  outline colour and hint from the client's own screen state or chatlog, not server logs. The lead closes when one
  variant matches live: no outline at 3-6 m with the cursor off the station, and gold plus '[F] Craft' appearing at
  about 1-1.5 m box gap.
- **Server change:** Do not raise the range to 10 m: the footage shows gold only within about 1-2 m. Add a proximity
  sphere radius (reply +0x20, now -1) of about 2.5 m for crafting stations and other usable props, so the live
  proximity outline and '[F] verb' hint exist. Keep the range at least the sphere radius. Pick B or C after the
  runtime test. The window close distance (1.3 x range, FUN_142f3e640) follows whatever range is chosen.
- **ADVANCED 2026-11-11 (outside data):** New [P video]: Verlin 'Landmark Beginner's Corner - 2 Materials and the
  Replicator' (zLaTC32AlKA, 2016-06-07; frames <scratch>\leads4\C\z r74.jpg, cur.png, r10z.png, r11z.png,
  tongs.png). In Build mode he places a Replicator at 74.25 s and walks from about 1.5-2 m to its base; the cursor
  stays on the ground until 75.5 s (no outline, no prompt); at 75.75 s with the player about 0.5 m away the cursor
  moves onto the base and becomes the TONGS cursor; at 76.0 s a gold outline and '[F] Craft' appear; the window opens
  at 77.25 s. Decoding the client's cursor files (Resources\Cursors; images <scratch>\leads4\C\cur\all.png): the
  on-screen cursor is cursor_interaction_tongs.cur = Cursors.txt id 11 (gameData695/Cursors.txt), not id 10
  cursor_interaction_generic (a gauntlet). The hover cursor uses the same reach test as the outline
  (highlight-a-client.md 1b: type 3 in reach uses entity +0x2188 = CursorInReach), so live's Replicator
  InteractionInfoReply sent CursorInReach = 11 where our server sends 10 (highlight-b-server.md:198). 0.5 m does not
  bound the reach number. Written [P]: notes 10 Sep 2014 (2014-09-09-47931:88) 'The prop will now highlight
  appropriately when you're near it'; 25 May 2016 notes (57170:44-50) one prompt only, gone 'once you're out of
  interact range or moved your mouse off of the prop', only with permission; Emrystone 16 May 2016 (57066:1411)
  constant '[F]' prompts from doors / switches / lights while walking (proximity prompt at walking distance in Play
  mode); Update Notes 03.06.14 (wiki) the crafting cursor does not show when too far away. The launch-day Sweeter clip
  hides the cursor (mouse-look). Still open: live's reach number (reply +0x24) and whether the sphere radius (+0x20)
  or state bit 44 caused the short-range outline. Next: the runtime variants A/B/C; 2016 footage with the cursor held
  on a station while walking in or out (Verlin TIZ7sQbaW1s, YnBmejA5MWE; Eleven06 -A8PI5i4qWo; Pentapod 1zhZ_FJiUGQ).
- **Server change:** Send CursorInReach = 11 (cursor_interaction_tongs) instead of 10 for the Replicator (live
  2016-06-07); likely the same for other crafting stations, confirm per station. Keep the out-of-reach cursor 0. Do
  not raise the reach to 10 m; the sphere/reach choice waits for the runtime test.
- **ADVANCED 2026-11-12 (client code + data):** 2026-11-12 [P data]: no shipped table holds a per-prop or
  per-interaction reach; live's reply +0x24 was server-only data. PropDefs, IgPropRoleProps, Models have no range
  column (Models PATH_BLOCK_RADIUS only for flora / rocks); CraftingStations rows 28-55 (Replicator 53, sifter,
  workshop, forge, salvager, ether shop) PARAM1/2 and FLOAT_PARAM1/2 all 0, repair station / bot 56/57 PARAM1 1579
  FLOAT_PARAM1 0.004 (a repair rate); .adr files hold only Base / Lod / Collision / AnimationNetwork (no 'Interact' in
  .adr/.xml/.txt/.db/.agr). StringHashToValue: only window-close distances: Crafting.CloseWindowDistance 10 (stored by
  FUN_142f34500 at ClientRecipeManager +0xc0, no reader found), Vault 10, Mail 10, Chest.CloseChestWindowDistance 12;
  the PropOutline hover colours are not referenced. [P code] every reader of the entity reach goes through
  FUN_142ea0960 (entity +0x4118, else ClientGameSettings +0x326d0): the gold in-reach test FUN_142ea9b60; crafting
  window close FUN_142f3e640 (x1.3, DAT_1446ccf78 = 1.3f, only above 0.1 m); vault close FUN_142f240d0 (x1.3); chest
  close FUN_142e4cd10 (x1.3); teleport FUN_143172d00 (x1.3); area-NPC debug FUN_1436da7e0. The only network writer is
  the reply FUN_142f85860 (+0x24 >= 0); the sphere +0x20 goes only to +0x4130 for the proximity pick FUN_1433d4070. So
  live's reach is measurable from footage: a station / chest / vault window closes when the player walks beyond 1.3 x
  the reach live sent. [I] a reach of about 7.7 m would make 1.3 x reach equal Crafting.CloseWindowDistance 10. Held
  tool settled 11-05 [P] (a pick leaves the slot-3 red / gold; axe, sickle, dual-tool pickaxes cover it with a fixed
  slot-1 outline). Next: 2016 footage of a player walking away from an open crafting / chest / vault window (distance
  at which it closes / 1.3).
- **Server change:** None from the data. Keep the 11-11 plan (CursorInReach 11 for the Replicator; no 10 m reach;
  sphere about 2.5 m or bit-44 after the runtime test). Window / chest / vault close distance = 1.3 x the reach sent:
  choose the reach with that in mind (10 m close = 7.7 m reach).
- **ADVANCED 2026-11-12 (outside data):** Pass 7 (2026-11-12, outside data). The distance-close of a station window
  was not found on film, so the reach number stays open. (1) [P] Automated scan of 57 local 2015-17 videos at 2 fps
  for an open window (blue panel + gold title bar) and camera motion (Sweeter #1-#17 and 364-377, MJ Tn3pddaLDGw,
  markeedragon rr6Tuv22M6c, Pyra d3EBs-K_ZPI, Yani 64 Onk3gRHqhqw / 65 rjDhaKmxpB0, Feral Crafter 2016, Pentapod
  JbCWpm8RNE8): 702 window closes, 206 with the camera moving in the last 2 s; every 2016 one checked frame by frame
  (<scratch>\leads8\A\rev\*.jpg; scripts \scripts, data \scan): all false hits or windows closed by hand at the
  station; none closed by walking away (the detector misses the smaller 1440p UI). (2) [P] Sweeter #8 6Z9_ja3ROxA
  (June 2016; <scratch>\leads8\B\hd_6z_305.mp4): at 318.7 s the Repair station turns gold and '[F] Repair' appears
  with the player about 1-2 m in front [I estimate]; the Replicator window open 323-335.3 s closes while he stands
  0.5-1 m away (closed by hand), he runs off at 336 s. (3) [P] Feral Crafter uq-zSh3W4Dw (27 Aug 2016; hd_fc_185.mp4):
  window open 197-207.4 s, closed before the camera moves; at 207.5 s the gold outline jumps from the Replicator to
  the workbench beside it while '[F] Craft' stays (candidates sorted by facing, FUN_1433d4070); gold + '[F] Craft'
  while within about 0.3-2 m. (4) [P] Yani 64 Onk3gRHqhqw (10 Jun 2016) 1173-1185 s: 'Repair-o-Matic' window opened /
  closed by clicks next to a placed repair station ('[F] Repair'); right-click: Move / Move (Fine Tuning) / Duplicate
  / Send to Inventory / Recycle. [I strong] on live the gold outline and '[F] verb' were seen only within about 2 m of
  a station's box and players closed windows by hand: footage gives a lower bound (reach >= about 2 m). Still open:
  live's reply +0x24 number and whether a small sphere (+0x20) or bit 44 made the short-range outline. Next: the
  runtime variants A/B/C (11-11 entry); chest / vault windows left open while running off in 2016 build streams; a
  retuned detector for the 1440p UI.
- **Server change:** None new (CursorInReach 11 for the Replicator; no 10 m reach; short proximity sphere about 2.5 m
  or bit 44 after the runtime test; window close = 1.3 x reach). Note [P]: repair stations use '[F] Repair' and open a
  'Repair-o-Matic' window.
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12. [P] no shipped table holds a reach; the client's gold outline
  / '[F]' prompt appears within the reach (entity +0x4118 from the reply +0x24, else the client default) and station /
  chest / vault windows close beyond 1.3 x that reach; repair stations use '[F] Repair' / 'Repair-o-Matic'; Replicator
  CursorInReach 11 (tongs) [P video]; held-tool outline settled 11-05. [P video] on live the outline and prompt were
  seen only within about 2 m of a station's box (Sweeter #8, Feral Crafter, Yani 64, Verlin); no clip shows a window
  closing by distance. Decision [I]: send reach 6 m (as today) with a short proximity sphere of 2.5 m (+0x20) so the
  outline and prompt appear only close to the station as in the footage, windows closing at 7.8 m (1.3 x 6);
  CursorInReach 11 for crafting stations. Reopen if footage of a window closing by distance turns up (reach = close
  distance / 1.3).
- **Server change:** InteractionInfoReply: reach 6 m, proximity sphere 2.5 m, CursorInReach 11 for the Replicator and
  other crafting stations (repair stations their own verb); all toggle-able; verify on the client that the outline
  appears only within about 2.5 m.

### L258. Creature health bar range (healthbar-range.md)
- **Built [I range]:** CreatureLifeRange 100 m (the name fade-out) from 2016 footage; live's own NPC streaming radius and
  whether its full NPC data carried Life are unknown (no capture with per-entity resources). Bosses keep Life at any
  distance until the boss display's use of it is traced (+0x281e0 list). Players' bars (Health.CatchUpLife) have no
  distance cut either; sub 1 would have to re-list RevivePoints. **Try next:** a capture with creature resources; the
  name of setting hash 0x47247cd8 (indicator cap 20); confirm in game that a sub 2 after a sub 1 applies (FUN_14361cd30
  counter).
- **ADVANCED 2026-11-05 (client map):** Boss part answered [P]. ClientEventDataBossHealthBar update FUN_1436e2e00
  looks up the tracked boss GUID in the entity manager (DAT_1454311c8+0x31e60). It reads resource type 1 (Life)
  current value via FUN_143b8c2b0(entity+17000, 1), which returns 0 when the record is missing, and shows 0 when the
  entity is gone. Constructor FUN_1436e2b30. So the boss bar needs Life on the boss entity whenever it is streamed in.
  The current 'bosses always keep Life' rule is correct. Without Life the bar reads empty. Still open: live's NPC
  streaming radius and whether its full NPC data carried Life (needs 2016 footage / capture), and the name of setting
  hash 0x47247cd8 (not in the client-map tables).
- **Server change:** none (keep boss exemption from CreatureLifeRange; cite FUN_1436e2e00 in healthbar-range.md)
- **ADVANCED 2026-11-11 (client map, all waves):** The hash part is answered. Hash 0x47247cd8 is a StringHashToValue
  key. The list at DAT_145431198 +0x26f0 is one bucket of StringHashToValueManager's 2,048-bucket HashList
  (constructor FUN_142c6ace0; loader FUN_143bf81e0 reads Resources/StringHashToValue.txt). The hash is oaat;
  strhash.py reproduces Network.ExtrapolationLimit = 0xCC862F8A. No line in any shipped copy hashes to 0x47247cd8: the
  0.695 install, gameData695, the 0.589 gameData, lp-test or testcopy695. So the client always uses the code default,
  20 indicators per group (DAT_1446b8dc8). The server cannot change it: it is a client resource file and we do not
  modify game files. 65k guessed names gave no match; the name does not matter for the server. The boss part was
  already closed on 11-05 (FUN_1436e2e00). Still open: live's NPC streaming radius and whether live's full NPC data
  carried Life. Best next source: 2016 videos. Look for the farthest distance at which a normal (non-boss) creature
  still shows a health bar with a part-filled value, against our 100 m CreatureLifeRange.
- **Server change:** none (the indicator cap is a fixed client default of 20; keep the boss exemption; cite
  StringHashToValueManager / DAT_1446b8dc8 in healthbar-range.md)
- **ADVANCED 2026-11-11 (client map, third pass):** Tried this pass: (a) 2016 video. The Feral Crafter channel's 2016
  series (channel UCLCUT7fGXbuPaZUlEziSYjQ) was listed. Its '(08) Full PVE Battle' (OQsjg530vik) was already used on
  10-31. I downloaded '(05) Aug 11 a little fighting' (_w2HWHax83I, 2016, 360p only) to <scratch>\leads3\7, made 8
  s contact sheets and looked at frames every 2 s from 150 to 210 s, with crops at 166 s and 196 s. It shows only
  short-to-medium range fights in a ravine. Creatures carry full or part-filled red bars at roughly 15-40 m [I].
  Nothing far enough to say anything about streaming range, and at 360p the bars are a few pixels. Other searches
  ('landmark lost outposts 2016', 'landmark daybreak launch gameplay combat', 'landmark highfall barren creatures',
  'landmark 2016 novatech outpost') found no further suitable launch-era footage. (b) Captures. Resources/PacketDumps
  holds only 145-PropBase, 39 / 41 ReferenceData, 44 CommandBase, 71 AchievementBase, PropTints, SendSelf and
  TerrainCellManifest. NetworkCaptures holds only the combat-loot-probe extract. Neither has any AddLightweightNpc,
  LightweightToFullNpc or ResourcesBase traffic. No pcap anywhere on Z:. (c) design/forum and design/wiki grep for
  creature or NPC distance, render or range lines. Nothing gives a streaming radius; the only related line is a 2016
  patch note about creatures pathing when a player is far away. What is newly argued, from proven code plus 2016
  frames, but still inferred: live's LightweightToFullNpc carried Life in its resource list (+0x2c8, read by
  FUN_142c3cdd0). FUN_143b8aef0 wipes the resource container once per entity on full data. If live had sent an empty
  list, every nearby (full, nearest 50) creature would have lost its bar until hit. Instead, the 2016 frames (hb-* and
  this video) show full-health bars on nearby hostile creatures that were not hit yet. A separate SetCharacterResource
  right after the full data would give the same picture, so this stays [I]. Still not found: live's server-side NPC
  streaming radius. It is a server value, not in the client, and no capture with per-entity data exists in the
  workspace. [needs: outside-data-not-found]
- **Server change:** none. Keep CreatureLifeRange 100 m and the boss exemption (FUN_1436e2e00). Keep the indicator cap
  at the client default of 20 (DAT_1446b8dc8). Optional, with the inferred basis noted: also put Life into the
  LightweightToFullNpc +0x2c8 list for viewers inside CreatureLifeRange, instead of re-sending it after the full data
  (one packet fewer per promotion).
- **ADVANCED 2026-11-11 (outside data):** [P data] gameData695/StringHashToValue.txt has no NPC streaming/interest
  key; related client values: NpcNameplate.CloseProximityRange 25, MaxPromximityRange 100 (used for
  CreatureLifeRange), AnimationSystem.MaxAnimRadius 200, TargetLocking.MaxLockDistance 50,
  Abilities.TargetSearchDistance 30, RadialMenu.MaximumDistance 200 [I: MaxAnimRadius 200 says the client expected
  animated characters out to at least 200 m, not the server radius]. [P] combat-loot-probe/loot-outcomes.tsv cannot
  give a radius (NPC positions misparsed); the session bins are not in any repo history. 2016 footage this pass
  (rr6Tuv22M6c, d3EBs-K_ZPI, tujzufXo3-w; 144p sheets): creature encounters in caves at close range only. Still open:
  live's NPC streaming radius and [P] that LightweightToFullNpc carried Life. Next: the Courage session bins (spawn
  positions vs the player's); a 1080p+ 2016 open-ground combat video (Tn3pddaLDGw, J-YDmIWHMzM) measuring pop-in
  distance and bar fill.
- **Server change:** None. Keep CreatureLifeRange 100 m, the boss exemption (FUN_1436e2e00) and the client's
  20-indicator cap. Optional [I]: Life in the LightweightToFullNpc +0x2c8 list inside CreatureLifeRange.
- **ADVANCED 2026-11-12 (outside data):** Pass 5. Videos: Tn3pddaLDGw (MJ, 10 Jun 2016, 720p max; sheets
  <scratch>\leads5\D\sheetT): caves, dungeons, night jungle, short daylight 26:00-30:30, every creature within
  about 5-30 m [I]; J-YDmIWHMzM (markeedragon, 9 Jun 2016, 1440p; sheetJ): combat only in a cave 2:02-2:19, no
  open-ground creatures in 2:00-11:00 and 55:20; vD_3RTwCD84 (12 Jun 2016, 1080p60): combat only in a cave 7:04-7:28.
  No open-ground creature at a measurable distance. Forum (Wayback CDX, 1,547 threads): read 12 2016
  NPC/creature/combat threads not in design/forum (56721, 57325, 57408, 57419, 57506, 57520, 57544, 57684, 57774,
  57822, 57989, 58100) and 57829. [P] 57829 'Fish eye view' (Galadhlinn, 10 Aug 2016): 'mobs now load almost in front
  of you. Shrooms load beneath you! I have died several times running up to a cavern only to have the mobs load all
  around me. This is not lag!': cavern creatures appearing within a few metres in Aug 2016, called new [I: a short or
  slow creature stream / late full data near caverns, no number, nothing on bars]. 57419 (14 Jun 2016): NPCs not
  hittable at range until closer = aggro, not streaming. Arctic Shift r/Landmark render/distance 2016: nothing (phrase
  queries rate-limited). Still open: live's NPC streaming radius and [P] that full NPC data carried Life. Next: 1080p
  2016 surface-creature footage (outposts / Barren); MoyaHdAyjt4 (MJ farewell, 22 Feb 2017, about 2 h, not scanned);
  the Courage session bins; slow Arctic Shift retries ('mobs load', 'load in').
- **Server change:** None. Keep CreatureLifeRange 100 m, the boss exemption (FUN_1436e2e00) and the 20-indicator cap;
  the Aug 2016 cavern pop-in report is no reason to widen the radius near caves. Optional [I]: Life in the
  LightweightToFullNpc +0x2c8 list inside CreatureLifeRange.
- **ADVANCED 2026-11-12 (outside data):** Pass 6. New [P frames]: sLeu5HpCMeM (markeedragon '1440p Landmark Launch
  Day', 10 Jun 2016; 720p copy <scratch>\leads4\A\l223\sLeu5HpCMeM.mp4) 7:56-8:30, running across open ground at a
  Chaos Cavern outpost with ore-scanner markers showing live node distances (a ruler). 8:06.0-8:07.6 (0.2 s frames):
  the ground behind the red node is empty while its label counts 89 -> 69 m; between 8:07.6 and 8:07.8 a hostile
  creature appears there fully drawn with its health bar already shown and FULL; at 8:07.8 the red node reads 63 m, a
  blue one 52 m; the creature stands with a full bar through 8:15 (nodes 54 / 35 m at 8:12). Crops
  <scratch>\leads6\H\pop_486.jpg, bar_4878.png, bar_492.png, c_492.png. [I distance] two-node ground-plane fit
  (vertical FOV about 102.4 deg at 16:9, camera 2-11 m behind) puts it about 80-90 m away at 8:12; the player closed
  9-17 m since the pop-in, so pop-in at about 85-100 m: fits a creature streaming radius of about 100 m in this cavern
  outpost (ours about 301 m surface, 150-200 m caverns), and Life sent with the first full data (full bar before any
  hit) [caveat: a fresh respawn would look the same]. Also checked: sLeu 11:30-11:53 and 12:20-18:50 (nothing
  measurable); Arctic Shift ('mobs': only 2016 claims surface mobs were removed; 'pop in', 'mobs load', 'draw
  distance': nothing); MoyaHdAyjt4 (1080p, sheets mo_sheetA/B.jpg) a build tour with no creatures. Still open: [P] for
  the radius (a second measurable pop-in) and live's packet contents. Next: other launch-week outpost streams with
  scanner labels; the Courage session bins.
- **Server change:** None required. Keep CreatureLifeRange 100 m (equals the measured pop-in, so every streamed
  creature gets Life, as on live), the boss exemption and the 20-indicator cap. Optional [I]: a setting
  CreatureStreamRangeCavern (about 100 m) for Chaos Cavern outposts to save bandwidth, default unchanged until a
  second pop-in is measured. Life in the LightweightToFullNpc +0x2c8 list is better supported [I strong].
- **ADVANCED 2026-11-12 (outside data):** Pass 7. (1) Yani 65 rjDhaKmxpB0 (15 Jun 2016, 720p;
  <scratch>\leads7\B\rjDhaKmxpB0.f136.mp4): open Chaos Cavern plain 15:40-17:00 with ore-scanner labels 23-99 m but
  no nameplate while they show; the first creature at 16:59.9 appears mid-frame with a FULL bar [P], 0.1 s after a
  frame without it; scanner off by then; its name was dim (red excess about 0.4 of close nameplates); the client fades
  the name linearly from full at 25 m to 0 at 100 m with a fixed-alpha bar (FUN_143727270 / FUN_143725870) [P code],
  so about 65-70 m [I weak]. (2) MJ head start k0ynlxkudK4 (8 Jun 2016; 720p 3690-4380 s, k0_hd.mp4): new ruler [P] -
  group nameplates show distance to 0.01 m (113.47 / 110.60 / 120.27 m at 1:03:30, f\k0_120.png); at 1:03:36.5 a
  hostile Ebonguard nameplate with a full bar appears at 37.3-40.0 m among the group, absent 0.25 s earlier, just
  after passing a wall corner (the client hides nameplates without line of sight, FUN_14344a820 [P code]): occlusion,
  not the streaming radius [I]; outpost-gate creatures at 1:03:38-40 and 1:06:38 have full bars when the camera turns
  to them (12-60 m). Result: bars are full on first sight in both [P]; nothing contradicts pop-in at about 85-100 m
  (sLeu5HpCMeM), no second [P] distance yet. Scripts: scripts\npbar.py, npalpha.py. Next: k0ynlxkudK4 1:00:00-1:13:00
  frame by frame for an open-ground nameplate appearance with line of sight, ranged by the group labels; calibrate
  npalpha.py on group fights.
- **Server change:** None (keep CreatureLifeRange 100 m, boss exemption, 20-indicator cap). [P] full bars on first
  sight support sending Life with the first full data (LightweightToFullNpc +0x2c8) [I strong].
- **ADVANCED 2026-11-12 (outside data):** Pass 8, MJ k0ynlxkudK4 1:00:00-1:13:00 (missing 1:00:00-1:01:40 fetched at
  720p, <scratch>\leads9\A\dl\k0_3600.mp4; npalpha.py at 5 fps npa_k0.txt; scripts\tracks.py; 1 / 0.5 / 0.1 s
  frames at every candidate). Timeline [P]: dungeon interior to 1:00:20, loading 1:00:24-1:01:08, open-ground runs
  1:01:12-1:03:36 and (after a death re-zone 1:04:50-1:05:02) 1:05:05-1:06:36, then close combat in the outpost
  (nameplates 5-25 m). No hostile nameplate appears in open ground with line of sight in the span [P]; the two first
  sightings are occlusion (1:03:36.5 Ebonguard at 37-40 m rounding a wall corner) and a camera swing (1:06:36.5 gate
  creatures, full-alpha names, about 40 m or less [I]); both with FULL bars on first sight [P]. During the runs the
  camera saw out to 110-195 m (group labels 175-195 m at 1:03:21-23) and no bar appeared anywhere, not even a nameless
  one beyond 100 m (bar alpha fixed while the actor renders, FUN_14344a820) [P]: fits a radius of about 100 m or empty
  plains, no number [I]. The name-alpha ruler failed at 720p in dark footage (ratio 0.65-2.07 frame to frame). No
  second [P] pop-in; sLeu5HpCMeM (about 85-100 m) stays the only one.
- **Server change:** None (keep CreatureLifeRange 100 m, boss exemption, 20-indicator cap; Life with the first full
  data [I strong]).
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12. [P] one live pop-in measured at about 85-100 m with a full bar
  (sLeu5HpCMeM, ore-scanner ruler); full bars on first sight in every launch clip (L258 passes 6-8); no bar seen
  anywhere beyond 100 m while the camera saw 110-195 m (k0ynlxkudK4) [P]. Decision [I]: live's creature streaming
  radius about 100 m (equal to the client's NpcNameplate.MaxPromximityRange), Life sent with the first full data.
  Reopen if a capture or a second measurable pop-in disagrees.
- **Server change:** Keep CreatureLifeRange 100 m, the boss exemption and the 20-indicator cap; send Life in the
  LightweightToFullNpc +0x2c8 list; add setting CreatureStreamRange (default about 100-120 m for live, today's 301 m
  surface / 150-200 m caverns as the other option) to cut creature traffic.

### L266. Trees toward the horizon: live's tree range, the client-cull filter (horizon.md, local/horizon, 2026-11-01)
- **Built [P client side, I the number]:** trees / plants now stream within TreeStreamRange (default 400 m, drop 480 m,
  160 m at once, the rest nearest first at most 32 regions / 200 nodes a tick); before, a fixed 160 m (our choice) was
  the visible tree line, since the client draws each tree to its .adr's last empty <Lod> (440-2,500 m for ours;
  FUN_143e0d9a0 / FUN_143d0b3d0 / FUN_143cffe20). Grass: the client's fixed 64 m FloraManager radius (FUN_14373d210,
  admin-only /flora Radius), same as live, no server lever.
- **Open:**
  - live's server tree range: not known yet (no capture, no developer post; 2016 footage suggests at least 300-450 m);
  - the view factor (+0x1f8 × 0.5 = tan(hfov/2), about 1.1 third person / 0.65 first person) is matched by structure
    only; the in-game vertical FOV for the footage distances;
  - a "send only what the client would draw" filter (−13 % on 406, −26 % in the placement-on jungle at 400 m with
    factor 1.0): needs a server-side .adr <Lods> reader (pack index) and the camera factor range, else it cuts trees a
    first-person player sees;
  - whether the nearest-50 full promotion (FUN_142ee8540) covers props (far trees then add no full requests);
  - GraphicsQuality's ActorManager +0x6ce680 reader; SetFloraQuality's voxel-mode vfunc 0x90 target; the flora fade
    shape (shader);
  - client frame-rate cost of 800-2,200 tree actors at 400 m.
- **Try next:** Verlin / other 2016 videos with a known distance (285 m site buffer, 90 m Spire area) and the FOV;
  pack index reader (re/tools pk695.py) for the tree adrs; an in-game check of the far plain with `treestream 400` /
  `160` side by side.
- **ADVANCED 2026-11-05 (client map):** One sub-question is now closed [P]: the nearest-50 full-data promotion covers
  props and trees. - SpawnProxiedProp FUN_142f8a800 links every prop into the entity list +0x28118 (the same list
  FUN_142f83590 uses). - The lightweight-prop handler FUN_142cde1c0 and the featherweight handler FUN_142cdd710 set
  +0xcb4 = 1. - FUN_142f87230 sorts the list (FUN_142f7f430 / FUN_142f7f830). For the first +0x282d8 (50) entries it
  calls FUN_142ebdc90, at most +0x282dc (10) per pass. FUN_142ebdc90 sends FullCharacterDataRequest 0x26/0x5E once per
  entity (latch +0xcb6), only while +0xcb4 is set. - So far trees cause no full-data requests of their own beyond the
  nearest 50. This fits the opcode_stats numbers (14,514 AddLightweightProp vs 7,487 requests). Still open: live's
  tree range (footage), the FOV / view factor, the .adr LOD-based cull filter, the GraphicsQuality +0x6ce680 reader,
  the SetFloraQuality vfunc 0x90 target, and the frame-rate cost. Try next: Verlin and other 2016 videos with a known
  distance, pk695.py for the tree .adr LODs, and the in-game treestream 400/160 comparison.
- **Server change:** No behaviour change. Upgrade the comment at Gathering.Stream.cs:70 from [I] to [P] and cite
  FUN_142f8a800 / FUN_142f87230 / FUN_142ebdc90 (the client caps prop full-data requests at its nearest 50, at most 10
  a pass). Same for horizon.md §6.
- **ADVANCED 2026-11-11 (client map, all waves):** Closed now [P]: the target of SetFloraQuality's vfunc 0x90 in voxel
  mode. - FUN_142cb3860 fills the six-slot holder at BaseClient +0x32b08 (FUN_143d70250). Mode 5 gets FUN_143152cc0,
  which is VoxelClient +0x2e8 (VoxelClientImpl, FUN_14314bda0) +0x148. - That is the VoxelZoneLoader (ctor
  FUN_1436b7120 at param_1+0x29). Its vfunc 18, FUN_1436b7300, is an empty stub. - So FUN_143d70840 does nothing in
  Landmark. The only effect of FloraQuality is the density +0x23bc (FUN_14349af30). GraphicsQuality +0x6ce680 [P,
  narrowed]: the getter is ActorManager vfunc 22, FUN_1430eca40 (+0xb0); the setter is vfunc 23, FUN_1430f5df0. These
  are the only two hits in decomp_all_695. No call through the ActorManager globals (DAT_1454311d8 / DAT_145431080 /
  BaseClient+0x34098) reaches +0xb0. The one look-alike, in FUN_143214770, is on another object. The reader must be a
  virtual call through another pointer copy; next step is a runtime caller trace of FUN_1430eca40 in a test copy.
  Still open, outside data: live's tree range, the in-game FOV and view factor, frame cost. Next: Verlin / 2016 videos
  with known distances, and the in-game treestream 400 / 160 comparison.
- **Server change:** No behaviour change. As in the first pass, upgrade the comment at Gathering.Stream.cs:70 to [P]
  (FUN_142f8a800 / FUN_142f87230 / FUN_142ebdc90). In horizon.md, record that run-time SetFloraQuality is a no-op in
  voxel mode (VoxelZoneLoader vf18 FUN_1436b7300 is empty) and the getter/setter slots for +0x6ce680. A future .adr
  <Lods> reader for a cull filter stays an optional server task (pk695.py).
- **ADVANCED 2026-11-11 (client map, third pass):** New this pass: the FOV setting chain on the controller side [P].
  Lua Controller.SetFOV FUN_1436074b0 calls FUN_142d6a3f0, which stores the FOV, clamped between DAT_144692de8 and
  DAT_1446ba928, at controller +0x164. Controller.GetFOV and the activate path FUN_142d69330 load CONTROLLER_%d_FOV
  into +0x164, and the default in a constructor is 0x42700000 = 60.0f (engine-input-and-camera.c:3640). The getter is
  the vfunc FUN_142d68b70 (returns +0x164). FUN_142d6b9c0 publishes it as 'FOVCurrent'. The test copy's
  UserOptions.ini has CONTROLLER_2_FOV = 103.2 (third person) and CONTROLLER_3_FOV = 73.1 (first person). The link
  from controller +0x164 to the view object +0x1f8 goes only through that vfunc, so the view factor is still matched
  by structure, not by a traced call. The nearest-50 promotion (FUN_142f87230 / FUN_142ebdc90) and the empty
  SetFloraQuality vfunc 0x90 (FUN_1436b7300) stay closed from the earlier passes. A client-side prop range does not
  exist: no lightweight / featherweight / proxied-prop function in decomp_annotated_695 culls or removes by distance;
  the only distance logic is the ProxiedProp placement min/max check at part_0083:30243. So the live server range
  cannot be read from the client. Still open: (a) live's server tree range. Outside data: grep of design/forum,
  design/wiki and re/out/forum_raw from the earlier passes; this pass's YouTube searches only reached 2016 streams
  with no measurable distance beyond Verlin YnBmejA5MWE, which was already used. (b) the FOV-to-view-factor link, the
  GraphicsQuality +0x6ce680 reader behind ActorManager vfunc 22 FUN_1430eca40, and the frame cost of 800-2,200 tree
  actors. These three are settled only by a run of the test client. [needs: runtime-test] Test: Test client TestPlayer2
  only: a fresh patched copy of <0.695 install>, logged in with re/dlogin.sh tester2 2 on the dev server.
  Read-only Frida hooks on the TEST COPY process only; rebase every address to the module base. 1) GraphicsQuality
  reader: Interceptor.attach on FUN_142d0eca40's neighbour FUN_1430eca40 (ActorManager vfunc 22, returns +0xb0 =
  GraphicsQuality +0x6ce680). In onEnter, log this.returnAddress once per unique caller, as a module offset. Close the
  runner after 2 minutes in the world and one change of Graphics Quality in the options menu. A unique caller address,
  opened with fn.py, closes 'who reads +0x6ce680'. 2) FOV to view factor: Interceptor.attach on FUN_142d68b70
  (controller vfunc: returns controller +0x164). Log unique this.returnAddress values and the returned float. Also
  attach to FUN_142d214a0 (the projection builder, horizon.md row 28) and log, once per second, the float at its view
  object +0x1f8 (args[0].add(0x1f8).readFloat()). Toggle first / third person with the client's own camera key while
  TestPlayer2 stands still. It closes the lead if +0x1f8 x 0.5 equals tan(hfov/2) for FOV 103.2 (third person) and 73.1
  (first person) at the window's aspect, and if a FUN_142d68b70 caller sits on the path to FUN_142d214a0. 3)
  Frame-cost proxy: count calls per second of FUN_142f87230 (the entity-list sort and full-data pass that runs each
  client update) over 60 s, standing on the far plain near 464. Run it with the server's `treestream 160`, then with
  `treestream 400`. Changing treestream restarts nothing, but say so if the dev world restarts. Log the
  AddLightweightProp count from the server log at the same time. 4) Shut down cleanly: Interceptor.detachAll() and
  detach before closing the runner. Never time out or kill the runner with hooks attached. Close the test client,
  delete the test copy and clean frida temp files. Closes: 1 and 2 directly. For 3, a drop of more than 10 % in update
  rate at 400 means the tree count needs the .adr-LOD cull filter (pk695.py reader); no drop means 400 m stays. Live's
  own range stays an outside-data item (2016 footage with a known distance).
- **Server change:** No behaviour change. As before: upgrade the comment at Gathering.Stream.cs:70 to [P]
  (FUN_142f8a800 / FUN_142f87230 / FUN_142ebdc90). In horizon.md, add the FOV store chain (Controller.SetFOV
  FUN_1436074b0 -> FUN_142d6a3f0 -> controller +0x164, clamp DAT_144692de8..DAT_1446ba928, default 60.0f, getter vfunc
  FUN_142d68b70) and the finding that the client has no distance cull for lightweight / featherweight props. The tree
  range stays a server choice (TreeStreamRange 400 m, [I]).
- **ADVANCED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L266.js; logs re/hooks/leadtests/logs/L266_run1.jsonl and L266_startup.jsonl). (1)
  GraphicsQuality +0x6ce680: the getter FUN_1430eca40 (ActorManager vf22) was never called, neither while changing
  Graphics Quality in the options (the client says 'Settings will take effect once the client has been restarted') nor
  in a second run attached about 3 s after process start through login, loading and 2 min in the world. So nothing
  reads it at run time in a normal session [P, runtime]: the lead's reader question is closed as 'no reader'. (2) FOV:
  the options window's Field Of View slider (Camera tab, 103.22 = CONTROLLER_2_FOV) writes controller +0x164;
  FUN_142d68b50 is called once per client update by Actor::RecomputesFirstPersonCameraFOV (caller 0x143336e24), on
  change also by Actor::SetsApplicationForegroundWScaleRenderParameter (0x143337c1a / 0x143337c46, the
  weapon/foreground W-scale), and by Lua Controller.GetFOV (0x14360747e) when the options open. The main view's
  projection is NOT built through FUN_142d214a0: only three orthographic passes and one square 90-degree perspective
  (near 0.2, far 6000, m0 = m5 = 1, a shadow / cube pass) go through it, so whether the ini FOV is horizontal or
  vertical is still not measured. The first-person controller keys (Alt+1 / Alt+3, InputProfile_Default.xml ActionSet
  'Admin') did nothing on this client, and the full wheel zoom-in stays third person: an ordinary player is always on
  the third-person FOV (103.2) except for weapon ironsight zoom, so the 'first person draws further' worry for a cull
  filter is limited to admins and ironsights [P keys, I reach]. (3) Frame cost: on 464's far plain 87 trees (160 m) vs
  251 (400 m) gave 202 vs 207 client updates/s (max 17 / 13 ms); on 406 120 vs 239 gave 202 vs 203 (max 17 / 17 ms):
  no drop. FUN_142f87230 runs as a fixed-rate loop (about 5 ms a call, about 1,000 ms per second), so it is a weak
  load signal; the dense placement-on jungle (2,242 trees at 400 m) was not tried. Still open: live's server tree
  range (outside data), the FOV axis (needs the main view's projection or a D3D capture), and the frame cost at 2,000+
  trees.
- **Server change:** None. Keep TreeStreamRange 400 m. A future .adr <Lods> cull filter can use the third-person
  factor for ordinary players (first person is admin-only), still behind a setting.
- **ADVANCED 2026-11-11 (outside data):** (1) FOV clamp [P]: Controller.SetFOV FUN_142d6a3f0 clamps to DAT_144692de8 =
  10.0f ... DAT_1446ba928 = 110.0f (read from the exe); defaults 103.2 (third person) / 73.1 (first person). (2)
  Same-engine outside data [P outside, I for Landmark]: PlanetSide 2 (Forgelight) FOV sets vertical FOV (r/Planetside
  11 Feb 2014 FOV table; WSGF on PS2 'Wide View Mode' Hor+); the client also has a wideScreen="%s" setting
  (part_0160.c:533/22211/22341); but 103.2 vertical would be extremely wide at 16:9, so Landmark's value is more
  likely horizontal or another type: the axis stays open. (3) Actor::RecomputesFirstPersonCameraFOV (FUN_143336c80,
  caller 0x143336e24) only blends ironsight/zoom FOV and the depth-of-field transition, no tan() or aspect. (4) Live's
  tree range: web searches (Landmark 2016 trees draw distance / pop in; reddit r/Landmark render distance), a YouTube
  search and the design/forum grep found only the 27 Aug 2014 note 'The Portal Spire should now have a near infinite
  view distance'; no developer statement, no footage with a known distance. (5) No source on frame cost; the runtime
  160 vs 400 m result (no drop) stands, the 2,000+ tree jungle was not run. Still open: live's tree range; the FOV
  axis; frame cost at 2,000+ trees. Next: Wayback CDX of forums.daybreakgames.com/landmark/threads/ for 2016
  performance / FPS / trees threads; 2016 footage showing the Spire area (90 m) or site buffer (285 m) with the tree
  line; a RenderDoc / D3D capture on the test copy for the main projection (m11 vs m00 vs FOV 103.2 / 73.1 at the
  window aspect), which also closes the axis; the placement-on jungle at treestream 400.
- **Server change:** None. Keep TreeStreamRange 400 m; any .adr-LOD cull filter stays behind a setting until the FOV
  axis is measured. Note the 10-110 FOV clamp in horizon.md.
- **ADVANCED 2026-11-12 (outside data):** Pass 5. Wayback CDX of the Landmark forum threads (1,547; list
  <scratch>\leads5\D\threads_num.txt): 40 titles match fps / frame / performance / tree / draw / render / distance
  / LOD / fog / view, none in design/forum; read 15 (57380, 57382, 57394, 57395, 57509, 57536, 57537, 57571, 57617,
  57764, 57770, 57829, 57849, 58063, 58102): no tree range or tree pop-in distance from anyone. New [P]: 57394 (Jun
  2016) with a block tool or paste volume active the voxel LOD centres on the cursor, confirmed by Domino (dev)
  (terrain LOD); 57536 (22 Jun 2016) 'game loads in chunks now'; 57829 (10 Aug 2016) Field of View is a manual Camera
  option that 'sometimes changes itself' when changing camera type (matches per-controller CONTROLLER_%d_FOV; axis not
  stated); 58102 (Juji, 12 Dec 2016, screenshot i.imgur.com/NQvjs06.png) a live UserOptions.ini with
  RenderDistance=-1.000000, DrawFlora=On, FloraQuality=0, TerrainQuality=1. Frame cost: players report 20-40 fps on
  mid-range PCs with drops tied to combat, crafting or memory growth, never trees; r/Landmark d48xo93 (14 Jun 2016):
  Daybreak's target 30 fps recommended / 20 fps minimum specs. Footage (J-YDmIWHMzM 2:40, vD_3RTwCD84 6:46,
  E1a9Od92SJk 3:55): no frame with the 90 m Spire area or 285 m buffer and a measurable last tree. Still open: live's
  tree range, the FOV axis, frame cost at 2,000+ trees. Next: a D3D / RenderDoc capture of the main projection on the
  test copy (closes the axis); the placement-on jungle at treestream 400 against the 30/20 fps target; 2016 footage
  from a height with a Spire in view (MoyaHdAyjt4).
- **Server change:** None. Keep TreeStreamRange 400 m; any .adr-LOD cull filter stays behind a setting until the FOV
  axis is measured. Optionally note in horizon.md live's UserOptions defaults (thread 58102) and the 30/20 fps target
  as the yardstick for the 2,000+ tree test.
- **ADVANCED 2026-11-12 (runtime test):** Runtime 2026-11-12 (test copy, TestPlayer2; read-only Frida
  re/hooks/leadtests/L266b.js and L266c.js; logs L266b.jsonl, L266c_base.jsonl, L266c_464pp.jsonl). Two of the three
  open parts are now closed [P]. (1) FOV axis = VERTICAL. FUN_142e536e0 (main scene, called by the projection builder
  FUN_142e5c380) computes the camera's vertical FOV into scene+0x29c from the configured FOV scene+0x294 and mode
  scene+0x2a0, with scene+0x28 = width (1920) and +0x2c = height (1017) read live: mode 1 = vertical FOV equals the
  configured value; mode 0 picks 3 (aspect >= 1) / 2; mode 3 = tan(v/2) = tan(cfg/2) * w / sqrt(w^2 + h^2) (a
  diagonal-type default); mode 2 = tan(v/2) = tan(cfg/2) * w / h; a narrow-near cap applies when near < 0.35
  (constants 0.0174533, 0.5, 1.0, 57.2958, 2.0, 0.35, 2.857). FUN_142e5c380 then passes tan(v/2) and tan(v/2) x (+0x2c / +0x28) to the projection setter FUN_142d213b0. Live values: at login the scene runs mode 0 with cfg 110,
  giving vfov 103.2155 at 1920x1017, exactly the saved CONTROLLER_2_FOV; moving the options Field Of View slider to
  84.75 made the controller's smoothing FUN_142d6ba80 call FUN_142e5bf90(scene, fov, mode = 1): cfg and vfov stepped
  together 102.96 ... 84.75 over about 0.7 s (vfov = cfg). So the slider / CONTROLLER_%d_FOV is the vertical FOV; the
  default 103.2 vertical is about 132 deg horizontal at 16:9 (tan(v/2) 1.262, tan(h/2) 2.38), not the 'about 1.1' view
  factor assumed in horizon.md. (2) Frame cost [P]: real frame rate from BaseClientPerformanceMonitor's per-frame tick
  FUN_14321dca0 (frame time *(i64)(this+0x34b00) x 0.001 ms): baseline 154 fps (406 cliff, placement off); landscape
  464 with ProceduralPlacement on (world setting switched on for the test and back off, two restarts): treestream 160
  m (518 standing trees) 113.2 fps mean (min 108, 8.84 ms, max frame 24 ms) vs 400 m (1,435 trees) 106.3 fps (min 101,
  9.41 ms, max 27 ms): -6 %, under the 10 % bar and far above Daybreak's 30 / 20 fps target, so 400 m stays. (The
  earlier FUN_142f87230 count was a fixed-rate loop, not frames.) Still open: live's server tree range only (outside
  data; none found in forum, wiki or footage so far).
- **Server change:** None. Keep TreeStreamRange 400 m. For a future .adr-LOD cull filter use the vertical FOV and the
  window aspect (tan(h/2) = tan(v/2) * w/h): at the default 103.2 vertical a third-person player sees about 132 deg
  horizontally, so the cull factor in horizon.md must be recomputed from that (behind a setting). Note the FOV modes
  and the default-110 diagonal start in horizon.md.
- **ADVANCED 2026-11-12 (outside data):** Pass 6. New [P geometry]: Verlin YnBmejA5MWE (7 Jun 2016, 720p;
  <scratch>\leads6\H\verlin.mp4) frame 2:44 (164 s), build-site placement view over a tundra forest: a 7-corner
  perspective (PnP) fit of the gold site box (scripts\pnp.py) as the launch site 210 x 180 x 210 m gives rms 1.9 px
  (the old 70 x 100 x 70 m box 19.5 px), f = 864-887 px at 720 lines, so the placement camera has its own vertical FOV
  of about 44-45 deg; camera about 505 m above the box base, 575-590 m from the box centre, pitched 45-46 deg down.
  Trees with visible trunks and dense forest fill the frame to its top edge with no tree line (v164_tr.png,
  v_176.png). Ray hits on the box-base plane: (900,150) is 845 m from the camera horizontally and 490 m from the box
  centre; the frame top 1,170-1,250 m and 770-890 m. [I] At 2:28-2:32 the player stood on a snowy peak then opened
  placement with the camera fixed, so the player was roughly below the view: live streamed trees out to at least about
  500 m, plausibly 700 m or more (caveat: far terrain 150 m higher would put the top at about 840 m from the camera);
  the client's own cull allows this (tundra firs X 950-1651). horizon.md's earlier Verlin estimate (250-430 m at 60-74
  deg) scales by about 1.4-1.8x if those frames were placement view, about 0.46-0.6x if third person. Also checked:
  sLeu5HpCMeM 1:56:20-1:56:38 (Spire in a valley, no measurable distance); MoyaHdAyjt4 1:39:20 (desert dead trees end
  in a band, camera height and adr cull unknown). Next: a ground-level 2016 frame with a site box and the third-person
  FOV; the dead-tree adr's LOD.
- **Server change:** No forced change. [I] evidence says live's tree range was beyond our 400 m. Run the dense-tree
  frame test at treestream 600 and 800 against the 30/20 fps target; if it holds, raise the TreeStreamRange default to
  600-800 m (still a setting, 64-1000). Note in horizon.md that the placement view has its own FOV of about 45 deg
  vertical (it draws far).
- **ADVANCED 2026-11-12 (outside data + runtime):** Runtime 2026-11-12 (frame cost beyond 400 m; test copy, TestPlayer2,
  read-only Frida re/hooks/leadtests/L266c.js, log L266c_464pp_600_800.jsonl; ProceduralPlacement switched on for the
  test and back off, two dev-world restarts; landscape 464 at (500, 500)). Real frame rate
  (BaseClientPerformanceMonitor FUN_14321dca0), last 60 s of each 90 s window: treestream 400 m with 1,608 standing
  trees 79.8 fps (min 78, 12.5 ms, max frame 24 ms); 600 m with 3,795 trees 78.5 fps (min 74, 12.8 ms, max 23 ms); 800
  m with 6,220 trees 54.6 fps (min 51, 18.3 ms, max 43 ms); back to 400 m 85.5 fps [P on this PC]. So 600 m costs
  about 2 % and 800 m about 32 %, both above Daybreak's 30 / 20 fps targets. With the pass-6 placement-view geometry
  (live drew trees out to at least about 500 m, plausibly 700 m+ [I]), 600 m matches live better than 400 m at almost
  no frame cost; bandwidth is the other cost (horizon.md section 5: about 2.3x the 400 m trees). Still open: live's
  exact tree range (outside data).
- **Server change:** Raise the TreeStreamRange default from 400 to 600 m (setting stays 64-1000, drop range +80 m), on
  the [I] live evidence and the measured 2 % frame cost; note the bandwidth (about 2.3x the 400 m tree count) in
  horizon.md; 800 m stays available as a setting (about 32 % frame cost).
- **ADVANCED 2026-11-12 (outside data):** Pass 7. No second measurement with a usable ruler. (1) NOELonPC EjU1FQAmkvc
  (11 Jul 2016, 1080p): claim outline and corner post in third person at night; dense tundra forest blocks the view,
  no last-tree line [P]. (2) 6 finger wizard Farewell Tour 1 Vt-LludLBoM (10 Jan 2017, 1080p; f\vt_10.png,
  vt_244.png): at 0:10 the gold build-site box top corner (540,355 at 720 lines) and the next corner (1268,322) with
  sparse trees on far hills; a vanishing-point fit (two top edges, sea horizon y 410-426) gives f = 670-885 px,
  vertical FOV about 44-56 deg, pitch about 4 deg up, corners about 220-310 m away, box top about 22 m above the
  camera [I weak]; build mode open, so the narrow build/placement FOV (Verlin 44-45 deg), not 103.2 [I]; the hill
  trees cannot be ranged without terrain heights. (3) Wide views in donbaby58 aAlBOZwk2os (free camera),
  EnsignEdwards, 6 finger wizard tours 2-5, MJ JXOBNgCNqFQ era tours, illumANark: night, interiors or no box. (4)
  Searches 'landmark game spire', 'portal spire', 'build site 2016', 'claim flag' and the multi-language set: no other
  usable frame. Live's range stays at least about 500 m (Verlin, pass 6) [I]. Next: Vt-LludLBoM 0:00-0:40 (camera
  almost still) tracked over many frames for a stable fit and whether the hill trees lie beyond the box's far edge (>=
  about 300 m); a ground-level third-person frame with a site box and an open plain.
- **Server change:** None beyond pass 6 (TreeStreamRange default 600 m). Note in horizon.md: build/placement mode uses
  a narrow FOV of about 45-55 deg vertical [I], which draws further.
- **ADVANCED 2026-11-12 (outside data):** Pass 8, 6 finger wizard Vt-LludLBoM 0:00-0:40 (fixed camera): per-second
  line fits stable to 1 px (vt\lines.txt); a 7-parameter fit of the 210 m box (edges, both posts, horizon;
  scripts\vtfit.py) gives rms 0.39 px, f = 1128 px at 1920x1020: vertical FOV 48.6 deg (46.6-50.9), the third-person
  camera with build tools open [P geometry]; camera 21.5 m below the box top, 232 m from the far wall plane, corner C1
  at 274 m (264-284), C2 at 241 m (233-248) [P]. Box lines are depth-tested [P] (the C1 post is cut by the near
  platform and at 1:05 by roofs); the C2 post is drawn over the right-hand hill from its ridge to the shore, so that
  hill is more than 241 m away [P], and the yellow trees on the same slope are beyond the far wall [I strong].
  Ground-level frame at 1:05 (vt\g65c.png, rms 0.6-0.7 px; scripts\vtfit65.py): crowns and sea behind the C2 post's
  line: trees drawn at least 245-320 m away [P depth order]; size check 25-32 px trees of 10-15 m = about 350-550 m [I
  weak]. Agrees with Verlin (at least about 500 m [I]).
- **Server change:** None beyond pass 6 (TreeStreamRange default 600 m). Note in horizon.md: 2017 footage shows trees
  beyond a 210 m site box corner (> about 245 m, [P] depth order); box lines are depth-tested; with build tools open
  the vertical FOV was about 49 deg.
- **CLOSED 2026-11-12 (decision):** DECIDED 2026-11-12. [P] FOV is vertical (103.2 default = about 132 deg horizontal
  at 16:9); frame cost on this PC 400 m 79.8 fps, 600 m 78.5 fps, 800 m 54.6 fps (dense 464 with placement on); live
  drew trees beyond a 210 m site corner (> about 245 m, depth order, Vt-LludLBoM) and to at least about 500 m (Verlin
  placement view) [I]. Decision: TreeStreamRange default 600 m (live-like, about 2 % frame cost), 800 m available.
  Reopen if footage or a capture gives live's exact range.
- **Server change:** TreeStreamRange default 600 m (setting 64-1000, drop +80 m); horizon.md notes (vertical FOV,
  build-view FOV about 45-49 deg, tree-range measurements); any .adr-LOD cull filter uses the vertical FOV and stays
  behind a setting.

### L275. Fiery Fungus health bar hidden on live (user report 2026-11-12; healthbar-c-npc.md)
- **Seen (user):** the exploding mushrooms' health bar was not normally visible on live. Ours shows it: Creatures.cs
  spawns Fiery Fungus with Faction enemy (hostile) and PlayerUpdateAddLightweightNpc writes its 3 flag bytes as 0.
- **Client rule [P, healthbar-c-npc.md]:** the bar (FUN_1434471e0) shows only when entity +0x1454 bit 0x80 is clear
  (spawn struct +0x599 bit 1 = health bar hidden, bit 2 = name hidden, FUN_142f8a0b0 / FUN_142ec28c0), Life max >= 1,
  and the creature is hostile or injured (neutral / ally: bar only while hurt).
- **Need:** which AddLightweightNpc wire byte is spawn +0x599; whether live hid the fungus bar by that flag or by a
  non-hostile disposition (bar only once hurt); live footage of a fungus at full health and after a hit.
- **Server change:** pending the answer (send the bar-hidden flag for Fiery Fungus, or its live disposition).
- **CLOSED 2026-11-12 (client code + footage):** Client [P]: AddLightweightNpc reader FUN_142c26790 (0.589
  FUN_142b8cfc0) reads the 3 'flag bytes' right after the bool at packet +0x1a4 into packet +0x298 / +0x299 / +0x29a;
  HandlePlayerUpdateAddLightweightNpc FUN_142cddaa0 builds the spawn struct (+0x598 = local_70, +0x599 = local_6f):
  flag byte 0 (+0x298) bit 5 (0x20) sets spawn +0x599 bit 1 = health bar hidden, bit 4 (0x10) sets +0x599 bit 2 = name
  hidden (FUN_142ec28c0); byte 0 bits 3/4/5 also feed +0x598 0x20 / +0x599 0x04 / 0x02 and byte 2 bits 1,3,4,5 feed
  +0x599 bits 4-7. FUN_142f8a0b0 applies +0x599 bit 1 to entity +0x1454 bit 0x80; SetupLightweightNpc FUN_142d54040
  applies the same bits again from the wire. Only these two functions (of 236k) write +0x1454 bit 0x80;
  LightweightToFullNpc FUN_142d532f0 and later updates never touch it; its only reader is the HUD indicator
  FUN_143449e00, so the flag hides only the overhead bar (target frame and combat unaffected). Client data [P absent]:
  no NPC / disposition / faction row for the fungus in gameData695 (Models 699 FieryFungi.adr; PropDefs 869 / 1950 no
  flags; HUDIndicatorSettings no per-creature rows); disposition is server-only. Footage [P frames]: wabsol 'landmark
  gameplay from the past' cNpNJFdSft8 (uploaded 2016-11-10, 720p; clip <scratch>\leads9\C\cN_120.mp4, sheets
  sheet_cn3/cn4): 2:29.0-2:29.8 a Fiery Fungus a few metres ahead [I about 10-15 m, inside the 25 m full-alpha name
  range] shows no red name and no health bar at full health, swells at 2:30.2 and explodes at 2:31 without a hit;
  other 2016 videos show red names and full bars on hostile creatures (L258); markeedragon sLeu5HpCMeM 17:50-18:10 too
  dark. With the user's report: on live both name and bar were absent; a neutral disposition alone would still show a
  white name, so live used the spawn flags [I strong].
- **Server change:** PlayerUpdateAddLightweightNpc: make flag byte 0 (wire +0x298, the byte after the bool) settable
  and send 0x30 for Fiery Fungus (0x20 health bar hidden -> entity +0x1454 bit 0x80; 0x10 name hidden [I for the
  name]); other two bytes 0; keep the disposition hostile. Server-owner toggle, default on (live). Verify: a fresh
  fungus shows no bar or name, its target frame still shows health.

### L248. Client feels laggy (user, 2026-10-31; parked by the user)
- **Measured:** server side clean (gateway ackPing 8 ms, no resends or drops; world CPU ~11 %; no slow ticks logged).
  Client: ~2 cores, 4.4 GB private; slow frames only at load (60 / 12 / 6 / 6 s; ClientConfig DirectThreadCount=10 in the
  user's 0.695 copy, LaunchPad would set 2). PC: a wsrust (WildStar project) Rust build plus a restarting wsrust world
  container in the same Docker VM (~2 cores), 5 GB RAM free, pagefile 34 GB.
- **Try next:** ask what the lag looks like (frame rate, input delay, entity jumps, area streaming); retest with
  DirectThreadCount 2 and the wsrust stack stopped.
- **ADVANCED 2026-11-05 (client map):** [P] DirectThreadCount is read in the asset-delivery init FUN_142caff80 as
  [AssetDelivery] DirectThreadCount, with a default of 4 when missing (next to DirectEnabled and
  IndirectServerAddress). It sets the number of direct asset-loader threads, so the user's value of 10 affects asset
  loading (the slow frames at load), not the in-world frame rate or networking. Still missing: what the lag looks like
  to the user, and a retest with DirectThreadCount 4 or 2 and the wsrust stack stopped. Only the user or a runtime
  test can give these.
- **Server change:** none (server side measured clean)
- **STILL OPEN 2026-11-11 (client map, all waves):** Nothing in the client explains it [P]. The in-world frame pacing
  is only the MaximumFPS cap: the Frame Smoothing sleep FUN_1434b99c0 uses the limiter FUN_143d93290, and the user's
  UserOptions.ini has MaximumFPS=250 and VSync=0. Slow frames are logged as SlowFrameMs by FUN_142b24a90, and the
  existing logs show them only at load. DirectThreadCount (FUN_142caff80, default 4) affects only asset loading. The
  user has parked this lead. Best next source: the user's own description (frame rate, input delay, entities jumping,
  streaming), then a runtime test with the TestPlayer2 client on the dev server: watch the SlowFrameMs lines and the frame
  rate in the world, with DirectThreadCount set to 4 and the wsrust stack stopped.
- **Server change:** none (server side measured clean)
- **ADVANCED 2026-11-11 (client map, third pass):** New this pass [P]. The earlier claim that slow frames appear 'only
  at load' rests on a log threshold. The client logs SlowFrameMs only for frames longer than [Settings]
  SlowFrameLogMilliseconds: FUN_142b24a90 compares against BaseApp +0x34b0, the ini reader in
  re/decomp_annotated_695/by-system/engine-networking.c:1690 reads it, and the BaseApp defaults block in the same file
  (line 1261: param_1[0x696] = 5000) sets the default to 5000 ms. The user's ClientConfig.ini has no override, so any
  hitch under 5 s is never logged. The existing logs (<0.695 install>\logs, last written 2026-11-01) do
  show in-world freezes, though. At 2026-10-31 23:24:44 and 23:24:55, with run state cClientRunStateRunning (zone-in
  finished at 23:21:52, next zone change at 23:25:15), there were SlowFrameMs=5660 and 10955. They match
  ClientSceneProcessing.log 'Begin SCENE: Request Pending: 1. Process Pending: 612' -> 'Finish SCENE: Total Process
  Time: 9900 ms' and 'Process Pending: 1226', while the FS_BOOT_GRASS_JUMP_*.fsb sounds loaded in DirectAssets.log.
  Many more in-world scene passes take 1-10 s with Request Pending 0 and request time 0-4 ms. So the cells were
  already cached and the time is local processing, not network: for example 17:47:23 (4898 cells, 7.6 s) and 17:49:00
  (4131 cells, 6.3 s), each straight after 'GameStateManager::ChangeState called. StateType=6' (17:47:14, 17:48:35).
  Other examples: 18:12:54 (6186 cells, 7.1 s), 06:52:35 (9.3 s), 06:57:24 (9.8 s), 07:25:34 (9.6 s). In 0.695,
  'SCENE' is VoxelFarm::Internal::VoxelCellBlockCacheImpl: Begin FUN_1440222c0 sorts the requested terrain cells into
  cached and to-request lists, and Finish FUN_1440219f0 logs the time. So the likely in-world lag is client terrain
  cell-block processing (thousands of cells re-processed after game-state changes or movement), not the server or
  network (server measured clean earlier). It is consistent with the contour-thread / allocator-slot stall in memory
  note slow-load-allocator-slots [I that it is what the user feels]. DirectThreadCount is now 2 in the user's
  ClientConfig.ini. Still missing: the user's own description (frame rate, input delay, entity jumps), and a run with
  a low SlowFrameLogMilliseconds to show whether sub-5 s hitches line up with the SCENE passes. The video path was
  skipped: it cannot show the user's client. [needs: runtime-test] Test: Dev server only. Copy the 0.695 install
  to a fresh test copy and patch it as usual. In the copy's ClientConfig.ini [Settings], add
  SlowFrameLogMilliseconds=50 (read by the BaseApp ini reader, default 5000), and keep [AssetDelivery]
  DirectThreadCount=2 (also try 4). Only if the user agrees, stop the wsrust stack first; do not change it yourself.
  Log in TestPlayer2 with re/dlogin.sh tester2 2 and do, with a written timestamp for each step: 1) stand still 2 min; 2)
  walk / run 2 min in a straight line; 3) open and close build mode / claim management (the GameStateManager StateType
  6 / 7 changes) three times; 4) one landscape travel (re-zone). Log out normally and close the client (no Frida).
  Then compare, by timestamp, the test copy's logs: 'Landmark PlayClient (Test) (x64).log' (SlowFrameMs,
  GameStateManager::ChangeState), ClientSceneProcessing.log (Begin / Finish SCENE, Process Pending, Total Process
  Time), DirectAssets.log and NetInfo.log. Closing result: if most slow frames of 50 ms or more fall inside SCENE
  passes with large Process Pending and Request Time near 0, the lag is client terrain cell processing (lead closed as
  client-side; next step: why a state change re-processes 4-6k cached cells). If slow frames happen outside SCENE
  passes, the cause is elsewhere and the matching log names it. Delete the test copy afterwards.
- **Server change:** none (server side measured clean; the hitches seen are client-side VoxelFarm scene processing of
  cached cells)
- **ADVANCED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (TestPlayer2 on the dev server, landscape 464 then 406;
  wsrust was not running; timeline in <scratch>/l248-timeline.txt; client logs testcopy695/Logs).
  ClientSceneProcessing.log: standing still for 2 min ran no scene pass at all after the login pass; walking for 2 min
  ran a scene pass about every second (about 100 passes), each with Process Pending of 324 or more cells and Request
  Pending about 0, taking 250-2,400 ms (most 300-400 ms); the re-zone ran one pass of 6,249 pending cells for 11.7 s.
  So while moving, the client keeps re-processing terrain cells it already has (not waiting on the server), which fits
  a stutter tied to movement. Frame stalls of 5-18 s were logged only at login / re-zone. The 50 ms slow-frame log
  could not be switched on: SlowFrameLogMilliseconds in [Settings] of ClientConfig.ini and of UserOptions.ini was both
  ignored (every logged frame is >= 5,000 ms, the default) although FUN in part_0054 reads it from 'Settings'. Still
  missing: frame times while walking (next: a read-only Frida timer on the frame tick that logs SlowFrameMs itself,
  part_0054 ~line 398) and why the same ~324 cells are re-processed every second while moving.
- **Server change:** none yet (the cell re-processing is client-side; check whether the server's terrain or tree
  streaming re-sends cells or entities every second while a player moves, which would trigger it)
- **CLOSED 2026-11-12 (runtime test):** Closed 2026-11-12 (runtime; test copy, TestPlayer2 on 464 at (500, 500), read-only
  Frida re/hooks/leadtests/L266c.js = real per-frame time from BaseClientPerformanceMonitor FUN_14321dca0, log
  re/hooks/leadtests/logs/L248fps.jsonl; ClientSceneProcessing.log; server console.log 14:45-14:49 UTC). [P] Standing
  40 s: 104 fps, worst frame 38.6 ms, no scene pass. Walking 40 s into fresh terrain: 94 fps, 7 seconds with a hitch
  over 50 ms (62, 67, 85, 90, 99, 137 ms) - the felt lag - and a client scene pass about every 1.3 s (27 passes, each
  'Process Pending: 324' (also 376 / 484), Request Pending 0-3, Total Process Time mean 474 ms, up to 1,045 ms); the
  hitch seconds fall during those passes. Walking back over the same path (cells already processed): 89 fps, only 2
  hitch seconds, 18 passes of the same 324 cells at mean 55 ms. While standing the server sends nothing but
  Synchronization / GameTimeSync; while walking it sends the tree stream (AddLightweightProp / RemovePlayer /
  LightweightToFullProp), a few cell answers (TerrainHandler 'request for 2-6 cell(s)') and, when the player nears an
  ungenerated 256 m ore-vein region, a burst of ModifiedCellManifestUpdate notes (14:46:40: OreVeins generated 3
  regions, 234 + 260 + 223 = 717 cells -> 692 notes in that window), which the client then fetches and processes.
  Three of the 7 hitches came before that burst, so the hitches are not caused by the server: the lag is the client's
  own VoxelFarm scene processing of newly visible cells as the view moves (first-visit contouring and mesh hand-off),
  the same engine work live had; the 50-100 % load stalls are the separate allocator-slot issue (memory
  slow-load-allocator-slots). Our server adds work live did not: live processed material veins on its environment
  server (ProcessMaterialVeins=1, 'veins are dependent on both caves and the surface cache', architecture-leads.md) so
  vein cells came with the zone-in manifest, while ours generates them lazily per region and floods notes mid-walk.
  The 50 ms SlowFrameLogMilliseconds switch is not needed any more (the Frida frame timer replaces it).
- **Server change:** Generate ore-vein regions ahead of time instead of on approach: at landscape load (or a
  background pass over the whole landscape, persisted by seed as today), so vein cells go out in the zone-in manifest
  like live and no ModifiedCellManifestUpdate burst (about 700 notes per 3 regions) arrives while a player walks; if a
  full pass is too costly, generate regions within a wider ring (e.g. 2 regions ahead) on a background thread and send
  their notes only to players who are not moving, or batch them. Keep the tree stream budget as is. No client-side fix
  possible (engine behaviour).

### L207. Turned pastes and designs: in-game check (phaseE2-building.md NL-3, from L199)
- **Need:** an in-game check that a 90° / 270° turned asymmetric paste (and a placed design turned 90°) lands turned
  the way the preview showed.
- **Searched:** none (new code).
- **Try next:** the TESTING-NEEDED entry "Placement vs preview", which the coordinator should extend with "asymmetric
  shape turned 90°". This file could not be edited here (rule 5).
- **2026-10-26 (phaseE3-stale §3):** the code under test is now the org's #12 (b3fccd0), not a9f8d95; see L219.
- **STILL OPEN 2026-11-05 (client map):** This is a runtime check; client code cannot settle it. New support from
  L206: the preview (FUN_1436cc520) and the commit (FUN_1436d00b0) pass the same P and the same rotation (+0x270,
  FUN_1436cdec0) to FUN_1436cd920. So the client's request already matches its preview, and any mismatch would be in
  the server's turned paste (org #12 b3fccd0, L219). Best source: runtime test with the test client (TestPlayer2) on a
  copied 0.695 client. Turn an asymmetric paste and a placed design by 90/270 degrees and compare with the preview,
  per the TESTING-NEEDED 'Placement vs preview' entry.
- **Server change:** none until the in-game test; add 'asymmetric shape turned 90/270' to the TESTING-NEEDED
  'Placement vs preview' entry
- **ADVANCED 2026-11-11 (client map, all waves):** New [P]: the client's box mapping and the server's turned paste use
  the same convention. VoxelPasteCursor FUN_1436cd920 maps the clipboard's far corner (sx-1, sy-1, sz-1, 1) through
  the float 4x4 at +0x270 as out_i = sum_j s_j*M[j][i] (the size vector times the rows), and the commit FUN_1436d00b0
  builds the request matrix from that same +0x270 (FUN_143b93040, flips per axis). The server does the same:
  BuildingClipboard.cs Paste() and Dot() (line 968: m[axis]*v0 + m[4+axis]*v1 + m[8+axis]*v2), also sum_j
  v_j*M[j][axis]. So a quarter turn cannot come out as the opposite quarter turn (the transpose) in the box or voxel
  mapping. Still missing: the in-game check itself. Best source: a runtime test with the TestPlayer2 test client on a
  copied 0.695 client. Paste an asymmetric L-shape turned 90 and 270 degrees, and place a design turned 90 degrees.
  Compare each with the preview and send the 'pasted ... first voxel at' log line. TESTING-NEEDED line 1995 covers
  90/180 and a design, but not 270 or an asymmetric shape.
- **Server change:** none in code; extend the TESTING-NEEDED 'Placement vs preview' entry (line 1995) with 'asymmetric
  (L-shaped) copy turned 90 and 270 degrees, and a design turned 90 degrees'
- **STILL OPEN 2026-11-11 (client map, third pass):** This pass found no new runtime evidence. Searched: - every dev
  console log (server-data/worlds/dev/console*.log) and the archived <scratch>\veinlump\console_4x.log for the
  BuildingClipboard.cs:627 line 'pasted ... turned [...]'. The only pastes logged are three unturned ones (TestPlayer,
  'turned [1 0 0; 0 1 0; 0 0 1]', area-copy 0,0,0), so no turned paste has ever reached the server log; - MODLOG /
  STATUS / TESTING-NEEDED / TEST-LIST-2026-10-21: no reported result. Correction to the 11-11 note:
  TESTING-NEEDED.md:151 already asks for 'an L-shaped copy turned 90 deg and mirrored'. Line 1995 covers 90/180 and a
  design. Only 270 deg and a design turned 90 deg are missing. Offline support already in the repo:
  LandmarkEmulator.Tests/Rules/BuildPlacementTests.cs Paste_Turned_SurfaceTurnsWithIt (yaw90 / yaw180 / mirrorX on an
  asymmetric wedge) and OffGridPaste_MatchesTheOnGridPaste check the server against its own convention (p -> base +
  M*p). The 11-11 pass showed that convention equals the client's FUN_1436cd920 / FUN_1436d00b0 row mapping. 2016
  videos were not used: they could only show the live server's paste, not ours, so they cannot settle whether our
  server's paste lands on the 0.695 client's preview. Only an in-game paste can. [needs: runtime-test] Test: Needs
  in-game mouse and keyboard, so it runs only when the user allows input or plays it themselves (test-harness rule).
  No Frida needed. 1) Copy <0.695 install> to a fresh test folder, patch the copy for re/dlogin.sh, and log
  in as TestPlayer2 with: re/dlogin.sh tester2 2, on the dev server. It writes a few voxels to the dev world (data loss is
  fine). 2) On flat ground inside TestPlayer2's build permission, away from pick holes, run '@TestPlayer2 regendelay 0'. 3)
  With Add, build an L of 3 voxels: (0,0,0), (1,0,0), (0,0,1), plus one voxel on top of (1,0,0) so the shape has no
  symmetry. Copy it. 4) Paste it four times: (a) turned 90 deg (one rotate press), (b) turned 270 deg (three presses),
  (c) turned 90 deg and mirrored, (d) a placed design (e.g. Modular Castle) turned 90 deg. Before each commit, take a
  screenshot of the preview from a fixed camera; after it, take one from the same camera. 5) Grep the world log for
  each 'pasted N voxels ... (client area ..., copy ..., area-copy ..., first voxel at X,Y,Z) turned [m0 m1 m2; m4 m5
  m6; m8 m9 m10]' line. 6) Close the client normally and delete the test copy. What closes the lead: in every case the
  committed voxels lie exactly on the preview voxels, with the same turn and no one-voxel shift on a flipped axis, and
  the logged matrix is the quarter turn the preview showed. Any mismatch: record the case, the logged line and both
  screenshots.
- **Server change:** none in code. Extend TESTING-NEEDED.md:151 / 1995 'Placement vs preview' with: 'asymmetric
  (L-shaped) copy turned 270 deg, and a design turned 90 deg' (90 deg and mirrored are already at :151).
- **ADVANCED 2026-11-11 (runtime test):** Runtime attempt 2026-11-11 (test copy, TestPlayer2, own site 82 on 464,
  regendelay 0 then back to 1200): build mode, the tools (1 Add, 2 Remove, 3 Select, 7 Heal, wheel = brush size) and
  stamps all work with automated input, but the dense flora on that plain hides voxel-scale shapes (the placed torus
  and rock stamps were not visible under the grass), so a one-voxel preview-vs-result comparison could not be read
  from screenshots and the four paste cases were not run. Not a failure of the feature, only of the test spot. Next:
  run it on a cleared surface (a placed floor or a high platform built first, or Flora Quality Low in the test copy's
  options with a client restart), camera fixed, the four cases a-d as in re/hooks/leadtests/L207.md, reading 'pasted N
  voxels ... turned [...]' after each.
- **Server change:** None until the test runs.
- **ADVANCED 2026-11-11 (runtime test):** Second attempt 2026-11-11 (test copy with DrawFlora=Off in UserOptions.ini,
  which removes the grass so voxel shapes are visible; world clock set to noon with the dev command timeofday 12;
  TestPlayer2's site 82 on 464). Built a test shape with Add (Lava, 3-voxel brush): an L of three 3-voxel slabs plus a
  3-voxel-tall block on one arm. Learned for the procedure [P]: Ctrl+V = VoxelClipboard.Paste (Generic set), Ctrl+C =
  Copy, E / Q / R = rotate / translate / scale edit modes and V = mirror (Tool set), Delete = VoxelClipboard.Delete
  (SelectionTool set); the selection box takes its corners from the voxels under the cursor at press and release, so a
  box only gets height when one corner is on top of the tall part (a ground-to-ground drag copied 9x1x11, the server
  logs 'TestPlayer2 copied WxHxD (props, materials)'); the paste tool shows as PasteVoxel (9) on the server. Not finished:
  automated input has no right-mouse drag, so the camera cannot be orbited (in 0.695 A/D turn the character), the chat
  window opens under the cursor in the left-middle of the screen and takes typed keys, and placing the selection
  corners by screen position needed many retries; the four turned-paste cases were not run. Next: either the user runs
  cases a-d (about 5 minutes, re/hooks/leadtests/L207.md, with DrawFlora=Off and timeofday 12), or a read-only Frida
  check that needs no visuals: hook the paste cursor's commit (the clipboard paste path into FUN_143165f30 place,
  which logs pos and the turned matrix m, as L262.js does for stamps) and compare pos/m with the server's 'pasted N
  voxels ... first voxel at X,Y,Z turned [m]' line for each case. A flat L-tetromino (3 in a row plus one at the side)
  has no mirror symmetry, so a 1-layer selection is enough for cases a-c.
- **Server change:** None until the test runs.
- **CLOSED 2026-11-12 (runtime test):** Closed 2026-11-12 (runtime, test copy, TestPlayer2, own site 82 on 464,
  DrawFlora=Off, timeofday 12). What was left after the 2026-10-26 server fix (local/pe2-building a9f8d95: the server
  now applies the paste matrix like the client's own clipboard turn FUN_143b93690 -> FUN_143c6e7a0 -> FUN_143c6eb20 /
  FUN_143c6fb50 / FUN_143c6fc60, so all 48 quarter turns and mirrors land at the one constant offset of the unturned
  paste, test Paste_TurnedLikeThePreview [P]) was that constant: 0 (exact) or (1, 1, 1) (the preview drawn on the
  lattice, the server one voxel high and +1 on x and z). [P runtime] (1) The client does not apply a paste locally:
  with the CellBlocks re-stamp hook (re/hooks/leadtests/L262b.js, log L207b.jsonl) no geometry-job re-stamp of the
  target cell followed the paste, so the cell the player sees is exactly the server's resend and the server's
  placement is what is shown. (2) Height: a 5x2x12 copy of a lava slab that sits on flat ground at grid y 13-14 (the
  2x2x7 Delete box at 30,13,15 and its pre-content, L262), pasted with the preview resting on the same flat ground,
  was placed by the server at y 13 ('TestPlayer2 pasted 68 voxels into 1 cell(s) at 32,13,12 (client area 5×2×12, copy
  5×2×12, area−copy 0,0,0, first voxel at 6396551,7572,6391211) turned [1 0 0; 0 1 0; 0 0 1]', console.log 14:40:35
  UTC; earlier 8x2x9 pastes at 28,13,15 13:43:30 the same): the copies sit flush on the ground with the copied ground
  layer level with the surrounding ground and no raised one-voxel step (zoom of the pasted copies). The lattice
  hypothesis predicts +1 on y as on x and z, so the constant is 0 on all axes: pastes land where the preview showed.
  With (1)-(2) and the proven turn consistency, turned pastes and designs also land on their previews. [I, minor]
  Designs (templates) go through the same PasteBase path with the same matrix handling. No visual one-voxel test of a
  turned case was possible with automated input (no right-mouse camera orbit; the paste gizmo stays at the cursor),
  but none is needed: a turned paste differs from the unturned one only by the matrix, whose mapping is proven equal
  to the client's own.
- **Server change:** None. Keep Building.PasteBase as fixed in a9f8d95 (origin as sent, no -1).

### L262. Mesh Shapes half-voxel shift (client, same on live) / live's Delete-key erase (short like the client's?) (selection-offset.md)
- **Mesh Shapes:** the half-voxel offset between a Mesh Shape's preview and its voxels is the client's own: the edit is
  stored exactly as sent (BuildPlacementTests) and live would have done the same; the server changes nothing. The brush
  log's "min−aim" (Building.cs) now gives min − (aim cell · 40 + aim), so a constant there is measurable. **Need:** where
  the client's voxeliser puts the shape relative to its preview (the Mesh Shapes brush's own transform), to confirm it
  is a client trait and not a stale aim field.
- **Live's Delete-key erase:** the 0.695 client's own local erase is one layer short on the + faces (L249). Did live's
  server erase the visible box (as ours does, the resend correcting the client) or the client's short box (leaving the
  top / +x / +z layer, as the client drew it)? No live capture of a selection Delete is on disk.
- **Try next:** 2015-16 videos / forum posts showing a selection Delete or Cut (does the top layer stay?); Frida on the
  Mesh Shapes brush's aim (re/hooks) in a test copy; the Debug lines of BuildingDelete.LogClientCopies after a Delete.
- **ADVANCED 2026-11-05 (client map):** Mesh Shapes path traced [P]. Stamp / mesh placement FUN_143165f30 is called
  from FUN_14378fb20 / FUN_1437982e0. It calls FUN_143f9bfe0, which converts the cursor position as local ·
  DAT_1446b8db8 + core world origin (+0x5a30/38/40) with no half-voxel term. It then starts the VoxelFarm PasteThread
  stamp FUN_143f9be50 with a StampMaterialSource. The dirty bounds are only padded symmetrically by scale × constants.
  The voxels are sampled at grid points, and each grid point's block is drawn over ±½v (selection-offset.md §1). So
  the half-voxel shift between the mesh preview (VoxelStampGenerator FUN_14378c8c0, cursor FUN_14378bc70) and the
  voxels comes from the client [I strong]. Still open: live's server Delete-key erase (visible box or the client's
  short box). That needs footage of a 2015-16 selection Delete/Cut showing whether the top/+x/+z layer stays.
- **ADVANCED 2026-11-11 (client map, all waves):** Mesh Shapes shift: unchanged from the first pass [I strong]; the
  client's voxelizer causes it. Live Delete-key erase, new written evidence [I]: - 29 Aug 2016 update
  (design/forum/patches/2016-08-29-57902-game-update-august-29-2016.md): the Delete tool was changed to touch
  neighbours less, while 'the Delete key acts differently and will still affect neighbouring voxels as before'. - 9
  Dec 2015 holiday notes (design/forum/patches/2015-12-08-55919-holiday-update-notes-12-09-2015.md) and the Landmark
  Live workaround quoted in the forum: to reset a misaligned grid, select the area, fill or heal it, then press the
  Delete KEY. That only works if the key clears the whole selected volume. - None of the 43 forum threads on
  selection, Delete key and cut reports a top / +x / +z layer left behind. Together these favour live erasing the
  visible box, as ours does. For [P], the next source is a 2015-16 video of a selection Delete or Cut (<tools folder>
  yt-dlp/ffmpeg frames): check whether the top / +x / +z layer stays.
- **Server change:** none (keep erasing the visible box; the resend corrects the client's short local erase)
- **ADVANCED 2026-11-11 (client map, third pass):** The live Delete question now has video evidence. Video
  7MIP295YYtg, 'Selection Tool Tutorial for New Users' (Eleven06), uploaded 2016-06-05, so a launch-week client and
  server. At 0:36-0:52 he selects a 1-unit-wide, 13-unit-tall column on the face of a block ('1 Unit' / '13 Units'
  labels), with the box flush to the block's top. At about 0:52 the column is erased. From 0:53 to 0:58 the camera
  circles: the slot runs the full 13-unit height, is open at the top (two separate prongs), and goes through the whole
  depth of the block. Seen from the top at 0:58 it is a clean 1-unit slot right across. It is still there after the
  camera moves, so this is the server's result, not only a local preview. The client's short local box (one layer
  short on the + faces, L249) would erase nothing on a 1-wide selection along that axis and would leave the top layer.
  Live erased the full visible box, as our server does [P video, frames in <scratch>\leads3\6\sel2 and sel3].
  Caveat: I could not tell whether he pressed the Delete key or used Cut. YouTube auto-captions returned HTTP 429
  twice, and the frames show no key prompt. The 29 Aug 2016 patch notes say both affect the same volume of voxels.
  Mesh Shapes half: unchanged [I strong, static]. FUN_143165f30 -> FUN_143f9bfe0 converts the cursor to voxels with no
  half-voxel term, and the VoxelFarm stamp samples at grid points, so the shift between preview and voxels comes from
  the client. Nothing new on disk proves it at runtime. [needs: runtime-test] Test: Dev server, test client TestPlayer2
  (re/dlogin.sh tester2 2), on a fresh copy of <0.695 install>, patched as usual and deleted afterwards.
  Never on the user's client. Run the Frida runner without a timeout and detach cleanly, never kill it. (1) Mesh
  Shapes: a read-only Frida hook at the entry of FUN_143f9bfe0 logs the incoming local cursor vector and the computed
  world origin (core +0x5a30/+0x5a38/+0x5a40 plus local * DAT_1446b8db8). A second read-only hook on FUN_143f9be50
  logs the stamp origin passed to PasteThread. Place one Mesh Shape on TestPlayer2's claim. Compare the stamp origin with
  the preview cursor position (FUN_14378bc70's output) and with the server brush log's 'min-aim' line for the same
  edit (Building.cs Debug). A constant 0.5 voxel offset between preview and stamp origin, with the server's stored
  edit equal to what was sent, closes the Mesh Shapes half as a client trait. (2) Optional: select a 1x13x1 column and
  press the Delete key (not Ctrl+X). Read BuildingDelete.LogClientCopies Debug lines. Check from the side and from the
  top that the server-side slot is the full visible box, matching video 7MIP295YYtg 0:52-0:58. Close the client and
  delete the test copy afterwards.
- **Server change:** none (keep erasing the visible box: the 2016-06-05 video shows live did the same; the resend
  corrects the client's short local erase)
- **ADVANCED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L262.js, log re/hooks/leadtests/logs/L262.jsonl; TestPlayer2's site 82 on 464). Mesh Shapes half
  CLOSED as a client trait [P, runtime]: two shapes from the build palette's Shapes tab (a torus, and an irregular
  rock from 'Other') both committed through the stamp cursor (VoxelStampCursor commit FUN_14378fb20; the palette
  shapes use it, not FUN_1437982e0) -> FUN_143165f30 place (pos = the preview position, m = 4 x identity, no turn) ->
  FUN_143f9bfe0 origin: local equals place.pos exactly ([324, 1027.2, -60.4] and [316.4, 1027.2, -60.4]), world =
  local x 10 + core origin (25584000, 20000, 25564500) -> PasteThread stamp FUN_143f9be50 origin = world within float
  rounding (0.0004-0.0005 dm, not a half voxel). No 0.5-voxel term anywhere between the preview and the stamp. The
  server stored both edits as sent: Building.cs 'min-aim 1,1,2' for both (constant, kind 1). So the half-voxel look is
  the VoxelFarm stamp's own grid-point sampling (selection-offset.md section 1), the same on live, and the server
  changes nothing. Still open: live's Delete-key erase (did live's server erase the visible box or the client's
  one-layer-short box); the optional Delete-key part was not run, and it cannot answer live's behaviour anyway (needs
  a 2015-16 video or post).
- **Server change:** None (Mesh Shapes). Keep the full visible box for Delete/Cut until live evidence says otherwise.
- **ADVANCED 2026-11-11 (outside data):** Delete-key half. CORRECTION [P]: 7MIP295YYtg 0:52-0:58 does not show the
  Delete key: from 0:42 to 0:50 the palette's second tool (Delete/Subtract) is highlighted, the selection takes the
  tool's blue colour and a delete-brush cursor sits on the column; the selection is still there at 0:53 (the Delete
  key clears it), and local speech recognition of the narration says the subtract tool was used on the selected
  blocks. So 0:52 is a Delete-TOOL brush clipped to the selection (a client-computed ApplyDiff, stored as sent): it
  proves only that the 2016 client's Delete brush in a selection erased the full visible 1 x 13 column. New [P, 2015
  build]: in 5plF7YtYpVg (v0.498) a 10-unit box erased with the Delete tool (about 30 s) and the same box moved
  sideways erased with the Delete key (42 s) leave a level cap at 55.5 s / 60 s, so in that build key and tool cut to
  the same top plane (whether that was the visible box top cannot be judged; 0.498 is not 0.695). Written evidence
  stays [I]: 29 Aug 2016 notes (57902:52) and the 27 Jul 2016 Landmark Live workaround (57751:493/767) say select,
  fill or heal, then press Delete for a clean area; no 2015-16 post reports a leftover top / +x / +z layer. Point [P,
  voxdel-a-client-delete.md section 5]: on ok the 0.695 client commits its own locally erased cell under its own
  version (FUN_144016840), so if live's server erased more, live had to resend those cells as ours does; the client's
  'one layer short' erase is itself only a static model (selection-offset.md finding 3). Remaining: did live's Delete
  key erase the visible box or the client's short box. Next: a runtime check on a test copy of the 0.695 client's own
  Delete-key erase (1 x 13 x 1 column, read the client's local cell with read-only Frida before our resend); 2016
  footage of the Delete key on a flush or 1-thick selection (none in Eleven06 7MIP295YYtg / 2rVLAtCAa2E, Verlin
  FDmu4yW_EQs, Pentapod 5plF7YtYpVg).
- **Server change:** None for now: keep erasing the full visible box and resending; this now rests on [I] until the
  client-erase runtime check.
- **ADVANCED 2026-11-11 (runtime test):** Runtime check 2026-11-11 (test copy, TestPlayer2, own site 82 on 464, dev
  'cellcompare on'; console.log 12:17:19-12:18:10 UTC): a flat 1-layer selection (client labels 15 x 14 units) over a
  Lava slab, then the Delete KEY, twice (with an undo between). The server erased its full visible box 14 x 2 x 15 at
  10,13,19 (420 voxels in cell 20270AA0BD027024) and BuildingDelete.LogClientCopies compared the client's own
  post-erase layer-1 version with the server's content: 'client layer 1 F6979E13 -> 886B7382: not the server's
  content' and on the repeat '886B7382 -> A7CA7086: not the server's content' (0 of 1 cells matched, both times). The
  same CRC comparison accepts the client's versions for ordinary edits (L261), so [P] the 0.695 client's own
  Delete-key erase is NOT the visible box the server erases; this supports the static model (client one layer short on
  the + faces) without yet proving which face. A strip of the slab stayed visible at one edge of the selection after
  each Delete (orientation not determined). [I] Since the client commits its own erased cell under its own version
  (FUN_144016840), a live server running the same VoxelFarm erase would have matched the client without resends; a
  live server erasing the visible box would have had to resend every Delete (as ours does). Still open: which faces
  differ (direction), and live's choice. Next: decode the client's after-content (read-only Frida read of the
  CellBlocks layer at the Delete commit, or compute the CRC of 'server box minus the +x / +y / +z layer' variants from
  the pre-delete cell with ClientLayerCodec and match 886B7382).
- **Server change:** None yet. Prepare a setting SelectionDeleteBox = Visible | Client (the client's + faces one layer
  short) once the direction is proven; default to whichever the evidence shows live used (by the [I] above, Client).
- **ADVANCED 2026-11-11 (offline):** Offline CRC test of the client's own Delete-key erase (read-only; scripts and
  layer dumps in <scratch>\leads5\F\). The CRC search cannot settle the direction. (1) Codec exact [P]: classic
  zlib 1.3.1 level 6 + A1B2C3D4 big-endian length header + CRC32 0/0x7FFFFFFF rule reproduces all five
  LandmarkEmulator.Tests\Data\ClientLayerVersions vectors. (2) Pre-delete content rebuilt exactly from the console.log
  TRACE TerrainCellCellsUpdate packets (extract.py): server versions F6979E11-E14 are server counters, not CRCs; the
  12:17:59 undo content gives client version F6979E10 (= the brush log's new), the second undo gives 1328831E (the
  base before the 12:11:23 brush), so pre-delete = the E13 packet (81 lava voxels at x7-12 y12-14 z21-26 plus
  vertex-only voxels); DeleteMasks (box x10-23 y13-14 z19-33, 420 voxels) on it reproduces the server's F6979E14
  packet byte for byte (client version 62A45790). (3) None of about 19,600 variants (each face -1/0/+1, five
  erase-write styles, centred vertex-only neighbour writes, flat ground at y<=11/12/13, a model copied from the
  client's add-box, each also applied twice) matched 886B7382 or A7CA7086. (4) Why [P from the log]: the second
  request with the same box changed the content again (886B7382 -> A7CA7086), so the client's erase is not idempotent:
  it rewrites float-computed values. (5) The client's own add-box (12:11:23 brush, aim 7,15,21, size 4, stored as
  sent) writes grid points aim-1..aim+2 but makes only aim..aim+2 solid (27 lava = log 'Client materials: 327=27'),
  gives the aim-1 layer only the vertex bit, and rewrites vertex offsets (127/128) like float rounding at ~2.56e7 dm:
  the client's FUN_142a88de0 CSG (box SDF FUN_1440891d0 via FUN_1440084e0, origin minus half a voxel) depends on float
  code and the client's own generated ground, so the CRC cannot be rebuilt without an exact port. (6) Supported [P
  brush; I for Delete, same FUN_143f97df0 -> VoxelFarm editor path]: a box of S points from G gives material on
  G..G+S-2 (one short on the + side, the -1 layer vertex-only), matching selection-offset.md finding 3. In this cell
  the only visible difference could be the y=14 layer staying, consistent with the strip seen. Remaining: (a) the
  direction from the client's actual bytes: read-only Frida dump of the cell's CellBlocks layer 1 right after
  FUN_1431608c0 returns (before ack/resend), on a 1x13x1 column or a box flush with a block's +x/+y/+z faces; (b)
  live's choice ([I] either way: client commits its own erase under its own version, FUN_144016840; the 2016 notes'
  'select, fill or heal, Delete for a clean area' suggests the whole selection cleared).
- **ADVANCED 2026-11-12 (outside data):** Pass 6, Delete-key half. Nothing new decides it. YouTube (10 queries, 132
  hits deduplicated): 2Yomy4dvjhA, fGPWuOSPPzA, 8tapj4F02VU, 3vT8tBFTbkM, zrg2Diw2poE, _L3QOWeU4v0, FoYco3Q4jUw,
  6QDGNyglGNE, GHnfM4D3xDU, wme0F2NyK1k, OvlwzGtUlYQ are 2014-15; 2016: 50QGb8_5-20 (28 Mar 2016, DM tools, not
  scanned), LnZMWqCCew8 (9 Sep 2016, 77 min, 360p; sheets lz_A/B.jpg; 11:46-11:56 a selection then a paste preview =
  Copy/Paste, not Delete), hNw9Fg1-6jI (castle tour), TSKW_TGhYEA age-gated (not used). Transcripts: sLeu5HpCMeM
  1:04:08 'How do I delete this' is Ctrl+Z of a template; MoyaHdAyjt4 none. Arctic Shift r/Landmark 2015-06..2017-03
  comments 'delete' (84), 'selection' (16), 'layer' (8): only patch-note quotes, no report of a leftover top / +x / +y
  / +z layer. Next: the read-only Frida read of CellBlocks layer 1 right after FUN_1431608c0 returns on a 1x13x1
  column or a box flush with +x/+y/+z faces; LnZMWqCCew8 at 2 s steps for a selection that disappears without a paste;
  50QGb8_5-20.
- **Server change:** None. Keep erasing the full visible box and resending; keep the SelectionDeleteBox = Visible |
  Client setting idea for after the direction is proven.
- **CLOSED 2026-11-12 (runtime test):** Delete-key half CLOSED 2026-11-12 (runtime; the Mesh Shapes half was closed
  11-11). Direction [P, runtime byte dump]: test copy, TestPlayer2, own site 82 on 464, read-only Frida
  re/hooks/leadtests/L262b.js (L261's hooks plus a dump of the compressed CellBlocks stream slot just written by
  FUN_144049a00 at cb + (slot*3+5)*8, record {vtable, ptr, count}), log L262b.jsonl; comparison script
  <scratch>\leads5\F\l262cmp.py. A 2x2x7 selection cutting into a pasted lava slab in cell 20270A90BD027024, then
  the Delete KEY. The client's own erase (re-stamp inside the geometry job right after the Delete, version 705A4283,
  208-byte A1B2C3D4 + zlib stream) against the pre-delete content (server layer version 2, console_60.log 14:12:58)
  and the server's result (version 3, console.log 14:34:45; server box 'selection delete 2×2×7 at 30,13,15', 28 grid
  points x30-31 y13-14 z15-21): the client changed ONLY x = 30, y = 13 and z = 15..20 inside the box (lava 1/327 ->
  3/0 at (30,13,15..17); x = 31, y = 14 and z = 21 untouched: (31,13,15..17), (30,14,15..16), (31,14,15..16) stay
  lava) and wrote vertex-only data (flag 2) on the -1 layer x = 29, y = 12, z = 14. So the 0.695 client erases G ..
  G+S-2 on every axis (one grid point short on the +x, +y and +z faces) with a vertex-only shell on the -1 layer,
  exactly the static model (selection-offset.md finding 3); the server erased the full box (flags 1 / material 0) and
  so differs (cellcompare: 'not the server's content', 0 of 1). Live's choice [I strong, from the protocol and shared
  code]: (1) each Delete/Cut request carries the client's own after-version of every cell (CellIdAndPermanentVersion,
  FUN_143161b30 / FUN_143161530) and, on ok, the client commits its locally erased cell under that version
  (VoxelCellBlockCacheImpl::HandleCellUpdateResponse FUN_144016840); (2) live's layer versions are content hashes
  (L264, live manifest); (3) the erase/CSG code sits in AppCommon VoxelFarmWrapper
  ('C:\Dev\EQNext\Test\Code\Application\AppCommon\VoxelFarmWrapper\BlockDataUtil.cpp'), code shared by client and
  server applications. A protocol in which the client sends its resulting content hash and keeps its own cell on ok
  only works if the server computes the same erase; a live server erasing one more layer would have had to resend
  after every Delete and the versions would never agree. Hence live's Delete key erased the client's box (grid points
  G .. G+S-2, i.e. the visible cubes if the box is drawn around grid-point blocks), not the full point box our server
  erases. No footage contradicts it (no report of leftover or over-deleted layers in 2015-17 forums / reddit).
- **Server change:** Add setting SelectionDeleteBox = Client | Visible, default Client (live):
  BuildingDelete.DeleteMasks erases grid points origin .. origin+size-2 on each axis and writes the vertex-only shell
  like the client (or accepts the client's own result when its after-version matches), so no resend is needed when the
  client's version matches; Visible keeps today's full box + resend. Same for Cut. Keep cellcompare for checking;
  re-run the 2x2x7 test after the change and expect 'the server's content'.

### L209. Archived Player Studio FAQ (L185 counts) (phaseE2-social.md N2)
- **Need:** live's approval / rejection counts, if the FAQ states them.
- **Searched:** everything in L185; Wayback CDX lists landmarkthegame.com/player-studio-faq 20150610094924 and
  /player-studio 20140706212019, but page fetches (id_ and normal, curl) returned the bot block page all session;
  Common Crawl 2014-2016 indexes: no captures where they answered (several 502 / 504).
- **Try next:** fetch those two snapshots once Wayback answers again (one page, slow, as forumscrape.py --slow);
  help.daybreakgames.com Player Studio articles in the CDX index.
- **STILL OPEN 2026-11-05 (client map):** Not in the client: approval and rejection counts would only be in the
  archived FAQ page. The wiki dump only links it (design/wiki/pages/Designs.wiki:171, profit split, no counts). Next:
  fetch Wayback snapshots landmarkthegame.com/player-studio-faq 20150610094924 and /player-studio 20140706212019
  slowly (forumscrape.py --slow), then look for help.daybreakgames.com Player Studio articles in the CDX index.
- **STILL OPEN 2026-11-11 (client map, all waves):** Second pass found nothing new on disk. The client has no Player
  Studio review code (first pass). The forum dump was searched again for review, approval, rejection and vote counts
  with numbers: 77 threads mention Player Studio or Showcase, including the 21 Apr 2016 'Showcase updates' dev thread
  (design/forum/all/2016-04-21-56960-showcase-updates.md). They only give the 100 SC review fee and the 40% share,
  never the number of votes needed. No Player Studio FAQ thread is in design/forum. Only the archived FAQ page is
  likely to have live's numbers. The best next source is the Wayback snapshot landmarkthegame.com/player-studio-faq
  20150610094924, then /player-studio 20140706212019, fetched by the user through the browser path (not by agents).
  Look for the number of peer approvals or rejections ('votes', 'reviewers', 'approved by N players') and any
  staff-review rule.
- **Server change:** none (PLAYER_STUDIO_APPROVALS / _REJECTIONS stay 3 / 3 until the FAQ gives live's numbers)
- **ADVANCED 2026-11-11 (client map, third pass):** New this pass: both archived pages the earlier passes could not
  fetch came back from Wayback this time (curl with id_). Neither one has the numbers. (1)
  landmarkthegame.com/player-studio-faq 20150610094924 is Daybreak's general Player Studio FAQ for EQ, EQ2, Landmark
  and PS2. It covers the 40% share, the age rules and the art tools. It has no review, vote or approval wording. (2)
  landmarkthegame.com/player-studio 20140706212019 is a three-paragraph marketing blurb with no review rules. I also
  fetched player-studio.soe.com/terms 20140706005910 (the Item Submission Agreement: 'reviewed and considered by SOE',
  no peer counts) and player-studio.daybreakgames.com/how-to-submit 20150923232015 (the external-art viewer workflow,
  no Landmark peer review). The Wayback CDX for help.daybreakgames.com has only three Landmark articles (Founder's
  Packs, Naming Privilege, Rules of Conduct) and no Player Studio article. Checked again on disk:
  design/wiki/pages/Player Studio.wiki has the full rule text. Reviewers are random players who spent at least 1000
  DC, the item is listed 'after simple thumbs up from enough players' (no number given), a rejected item goes to
  Daybreak staff, and reviewers whose rejections staff overrule stop getting items. The live source is
  design/forum/patches/2014-06-18-41434-update-notes-06-18-2014.md lines 172-190 ('How Does an Item Get Accepted?').
  It says reviewers are online players who bought at least 1000 SC, they get an in-game prompt and approve or
  disapprove, disapprovals are only for offensive content or copyright (name, object, description), there are at most
  two review chances per player per day, a rejected item goes to a Customer Service queue that upholds or overrides
  it, and an item is delisted after 30 days without a sale. The client side is traced (as3 PlayerStudioItemReview;
  0x45/0x41 ReviewProductResponse FUN_143252e90; Lua ReviewProduct FUN_1435e9f30; trace/0695/agent-leadsC.md:360). The
  vote threshold was decided on live's commerce server and never reached the client. Searched with no count found: the
  77 design/forum threads that mention Player Studio (regex for reviewer / approv / reject / vote / thumbs with
  numbers), the whole wiki dump, both Wayback snapshots, the terms and how-to-submit captures, the help-site CDX, the
  YouTube 'SOE Live 2014 Player Studio Keynote' ZngrdmbuCHU (full auto captions: no Landmark peer-review numbers) and
  the 18 Jun 2014 patch video Xqrut7jVdGk (captions). Sources not tried yet: a Landmark Live stream from about 18-26
  Jun 2014 that demoed the review prompt (none found by the yt-dlp searches), and forum threads from before 2014-06
  that are not in design/forum. [needs: outside-data-not-found]
- **Server change:** none. Every live rule we found is already built (LandmarkEmu/docs/commerce.md 'Live's review
  rules'; ProductService.cs: who may review, PLAYER_STUDIO_REVIEWS_PER_DAY = 2, staff queue after rejection, anonymous
  creator, overruled reviewers). PLAYER_STUDIO_APPROVALS / _REJECTIONS stay 3 / 3 as our own setting.
- **ADVANCED 2026-11-11 (outside data):** No count found this pass either; every source gives the review rules but not
  how many approvals/rejections were needed. New [P]: Dexella's 'Player Studio: Submitting your template' (forum
  thread 41452, 18 Jun 2014, edited 18 May 2015; Wayback 20170208003010; copy
  <scratch>\leads4\A\l209\player-studio-help-file-updated-may-18-2015.41452.html): same acceptance text as the 18
  Jun 2014 notes, plus listing fee 10% of price (minimum 100 SC), a review opt-out promised for MyStore, planned
  Creator/Patron Achievements, 60/40 split; no reviewer/vote numbers. Landmark Live episode 18 (18 Jun 2014, Terry
  Michaels and Dave Georgeson) walked through the approval procedure (babagra.pl write-up 21 Jun 2014, no numbers);
  the video is not on YouTube (all 484 soevideos uploads, Ziggy's Funhouse mirrors only 11-14, about 15 searches).
  babagra.pl summaries of the launch rules and of Georgeson's producer letter: no counts. r/Landmark via the Arctic
  Shift API 2014-2017: no count (one comment: approval '99% assured' unless offensive). Captions of 'SOE Live 2014 -
  Player Studio Panel' ACqiM1n7qSE and Kodi GF6-hRpYWhk: no numbers. Wayback CDX: 18 forum threads with
  studio/review/approv/reject in the URL not in design/forum; read 41452, 46484, 57498 (18 Jun 2016, players asking
  DBG to restate the rules, no numbers), 48708, 54289, 29168: no counts; the separate Player Studio forum has no
  Landmark sub-forum; Daybreak's Landmark Jira (32 archived issues) has nothing. The count lived on live's commerce
  server, never in the client. Next: a recording of Landmark Live 18 (Twitch mirror or fan re-upload); forum recap
  threads for LL18 (re-run the CDX filter, Wayback was briefly offline); old-forum threads 18-30 Jun 2014 around
  numbers 41400-42500.
- **Server change:** None. Optional docs/commerce.md additions [P, thread 41452]: listing fee 10% of price, minimum
  100 SC; review opt-out planned for MyStore. PLAYER_STUDIO_APPROVALS / _REJECTIONS stay 3 / 3 as our setting.
- **CLOSED 2026-11-12 (outside data):** Live never published the vote counts. [P] EQHammer's same-night recap of
  Landmark Live #18 (K. Hertzberg, 18 Jun 2014 11:06 PM; Wayback 20140701095435; copy
  <scratch>\leads5\D\l209\eqhammer_ll18.html), linked as the official recap in LL18 thread 41311: 'A certain number
  of player votes are required to approve the item' and 'A certain number of negative votes will enter the item into
  the CS queue'. The recap writes down every other number from the show (8 countries, 18+, $10 tax fee, up to a week
  for tax approval, 60/40, quarterly pay), so the devs did not give these numbers on air [I strong]. New [P] rules
  from the recap: reporting an item CS deems fine lowers your review rating, 'Ditto if you approve something that
  should not be approved'; agreeing with CS raises it (perks planned); only two grounds to reject: IP violation and
  lewd content. Found via the Wayback CDX of forums.daybreakgames.com/landmark/index.php?threads/ (1,547 archived
  threads); read 41311, 41841, 41855, 42213, 42075 (Massively stream 23 Jun; page 20140625030521 embeds a dead Twitch
  archive), 42507. LL18 replays (YouTube -IfrbFAXYaA, 7XGI03dzaDI) and wrap-ups 0GiM5Ttufw4 / Z4NTOCABBLY are private;
  no archive.org copy; no YouTube mirror (LL18, Workshop Show 3, Stream Team searches, Tenma_FN's 184 uploads).
  Unchecked: EverCast Ep 23 (archive.org EverCastEp23WeCantWeJustPvP, fan audio podcast). The only further check is
  the private LL18 replays if ever re-published.
- **Server change:** None to the counts: PLAYER_STUDIO_APPROVALS / _REJECTIONS stay 3 / 3 as our setting. Optional [P,
  LL18 recap]: count a reviewer's approvals on products staff later reject toward PLAYER_STUDIO_REVIEWER_OVERRULES
  (today only overruled rejections count). Note in docs/commerce.md that live raised a reviewer's rating for agreeing
  with CS (perks planned, never seen shipped).

### L223. Did live announce the combat tiers? (phaseE3-text.md E3-T1, F2)
- **Need:** proof that live sent GlobalAnnounce with 576045-576058.
- **Searched:** design/forum (no "has become a Monster Slayer / Barren Banisher..." quote); the client tables (no
  reference).
- **Try next:** forum_raw and wiki talk pages for "has become a"; Reddit / YouTube transcripts of 2016 combat goal
  grinds.
- **STILL OPEN 2026-11-05 (client map):** The client code cannot prove it. GlobalAnnounce 0x0F
  (AchievementGlobalAnnouncePacket; reader FUN_142d8a7b0, class FUN_142e2cf10) carries the text id on the wire, and no
  client table links achievements or titles to 576045-576058 (phaseE3-text.md F2). Searched with no hit for an
  announcement line: the client map, design/forum, and the wiki pages "Murderer of Monsters" / "Skeleton Scourge",
  which give only the titles. The server already announces all 14, mapped 3908-3922 to 576045-576058 (Achievements.cs
  AnnouncedTitles); that live did this is [I]. Best next sources: 2016 YouTube videos of combat-goal grinds (yt-dlp +
  ffmpeg in <tools folder>; look for a System-channel line "has become a ..."), Reddit r/Landmark posts from 2016, and
  archived forum threads not yet in design/forum.
- **Server change:** none (already sent; keep it behind the announcement setting if one exists)
- **STILL OPEN 2026-11-11 (client map, all waves):** Nothing new in the client: - 576045-576058 are '[*player*] has
  become a ...!' lines (576047 reads 'Scalewind Sourge'). - They sit between store-category and theme texts with no
  reference from any table or code, and no client function substitutes [*player*] by name. - GlobalAnnounce 0x0F
  carries the text id, so only the live server chose to send them. - design/ (forum, patch notes, wiki) has no
  matching quote; its 5 'has become a' hits are unrelated. Best next source: 2016 YouTube videos of combat-goal grinds
  (yt-dlp + ffmpeg, <tools folder>). Look at frames right after a combat title or tier completes for a System or
  announcement line '<name> has become a Monster Slayer!' (or another of the 14).
- **Server change:** none (already announced via Achievements.cs AnnouncedTitles; keep behind the announcement
  setting)
- **ADVANCED 2026-11-11 (client map, third pass):** NEW [P video]: live did broadcast the 'has become a ...!' family
  of lines in chat, in the orange announcement colour. (1) Olgrey mRL8wKF36u4 (24 Mar 2016), about 42:48-42:50
  (2568-2570 s; frames <scratch>\leads3\2\olg\f\t_05.jpg, t_08.jpg): the chat shows the timestamped line
  '[2016-03-24 10:52:23] Veneficiara has become a Luminary!' in orange. (2) R3KT xiVgmSjDMTw (11 Jun 2016, launch):
  Windows OCR of chat frame c_0158 (about 5:16) reads '(08:04) Shidosha has become a Lumi...'. 'Luminary' is
  gameData695/en_us_data.dat hash 2389411142 '[*player*] has become a Luminary!', from the same capstone family as the
  14 combat lines (hashes 1086501939 Monster Slayer, 4164591933 Barren Banisher, 763997381 Scalewind Scourge, and so
  on). No client table or code references any line in that family. So the live server chose these GlobalAnnounce
  (0x0F) text ids itself, and it did send this family. A combat-tier line itself has still not been seen. Searched
  this pass with no combat hit: OCR (Windows.Media.Ocr, script <scratch>\leads3\2\ocr.ps1) of all 950 chat crops of
  xiVgmSjDMTw (31 min, one every 2 s); OCR of 258 earlier-extracted 2016 frames (RAUbrp1aZNg, rr6Tuv22M6c,
  YnBmejA5MWE, mRL8wKF36u4); auto-captions of L6y-W_XsU1w, OQsjg530vik, Tn3pddaLDGw, UTSh9zXjOJk, cNpNJFdSft8 and
  gKuAkZ-pUjI; design/forum and design/wiki greps for the 14 title names and for 'announc' (only the wiki goal pages
  turn up). Hit rates are low because Monster Slayer needs 500 monster kills (design/wiki/pages/Murderer of
  Monsters.wiki). Remaining path: OCR the chat of the long launch-week streams Tn3pddaLDGw (Massively OP launch, 88
  min, chat visible at the left, party combat in caves) and J-YDmIWHMzM (markeedragon, 2.3 h). Each needs about 1.5 GB
  at 720p, more than this pass's short-download limit. rr6Tuv22M6c has a webcam over the chat. [needs:
  outside-data-not-found]
- **Server change:** none (Achievements.cs AnnouncedTitles already sends 576045-576058; the live Luminary broadcasts
  support keeping it on by default behind the announcement setting)
- **CLOSED 2026-11-11 (outside data):** Proven [P video] that live announced the combat tiers; every open point
  answered. 2016 streams (<scratch>\leads4\A\l223\, scanned once per second for orange top-centre text, scripts in
  <scratch>\leads4\A\scripts, hits checked by eye): Massively OP 'Landmark with MJ: Launch!!' Tn3pddaLDGw (10 Jun
  2016): 'Jormund has become an Iceguard!' 13:56-13:59 (frame l223 n_or _00837.jpg), 'Parfy has become a Highfall
  Horror!' 41:16, 'Josikaea has become a Tempest!' 44:38, 'Drayko has become a Destroyer!' 48:40, 'Kaeldorn has become
  a Destroyer!' 48:51, 'Shekinah has become an Iceguard!' 68:47 (plus about 35 Luminary, two Fashion Mogul, two
  Blockhead lines). MJ bXFv8Rn7oEI (18 Jul 2016): 'Newb has become a Barren Banisher!' 4:15, 'Mythose has become a
  Darkener!' 5:32, 'Broc has become an Assassin!' 69:41, 'Thrift has become a Collector!' 60:45. So 576046, 576048,
  576053, 576054, 576056, 576057, 576058 seen word for word; the 'Darkener' wording for Darkwalker (3918 -> 576054)
  confirmed; the text matches the client table (en_us_data.dat 2394627823 '[*player*] has become an Iceguard!'). Which
  tiers [P]: only goals awarding a title (the final 500-kill goal of each family plus capstones); the client has no
  announcement text for other tiers. Colour [P]: orange (Achievements.GlobalAnnounce.Chat / Notification.ColorId =
  40). Channel [P]: handler FUN_142e30190 (0.589 FUN_142d921c0) writes to chat channel 7 = System (default Chat tab,
  timestamped, seen in mRL8wKF36u4 and xiVgmSjDMTw) and shows a top-centre notification (font 18, about 3 s, Delay
  3000, Location 1), stacking newest on top (Tn3pddaLDGw 68:47-68:50). Who [P]: non-earners outside the viewer's party
  and range (names not in MJ's party, while she is alone); whole world server [I] (no range check in the handler).
  Side: 10 Jun 2016 'Jainara has become a Blockhead!' is the 0.589 wording of id 575529 (0.695 reads 'has completed
  "You Blockhead"!'): the client renders by text id. 'Mysstie has become a Luminary!' twice 4 s apart (85:48, 85:52),
  cause unknown. None in FaPU3V5Kxwo (20 Feb 2017); R3KT 1PaVH2o4A6s only Luminary / Fashion Mogul. sLeu5HpCMeM
  downloaded, not scanned.
- **Server change:** None (Achievements.cs AnnouncedTitles already sends 576045-576058 as GlobalAnnounce 0x0F to every
  session, matching live; keep default on behind the setting). Comments: Achievements.cs:1183-1186 and phaseE3-text.md
  F2 [I] -> [P] (Tn3pddaLDGw, bXFv8Rn7oEI); mark 3918 -> 576054 'Darkener' and 3917 / 3911 / 3922 / 3921 / 3909 / 3920
  as seen on live.

### L274. Cross-landscape cavern arrival before the cave assets are installed (from L273, 2026-11-11)
- **Seen:** gy38 on 406 (arrival -4.8 -603.8 -1400.4, client class 1) fell on 10-18 in a real Underground Adventure trip
  by the user's client, and stood on 11-11 in a dev tp from 406's own Spire. The class grid is static, so it cannot
  differ; what differs is the trip (arriving from another landscape).
- **Candidate [I]:** the classifier installs a continent's _Surface / _Underground .cpa only once both have loaded
  (FUN_143ff1310 loads async via FUN_144000110; FUN_143fe9370 / FUN_143fe9ad0 install, +0x180 / +0x184). Until then
  +0x178 = 0, FUN_143fe98f0 returns 0 and, with surface class 2 deep down, the floor cells are not generated.
- **Test (runtime):** test copy, TestPlayer2 on 464, a real Underground Adventure trip to gy38 on 406 (or a dev tp across
  landscapes), read-only Frida on FUN_143fe9370 / FUN_143fe9ad0 (install time), the first FUN_143fe98f0 call for the
  floor cell (value, classifier +0x178) and FUN_143324910 (physics release). Closes if the floor cell is first judged
  with 0 assets installed and never re-judged.
- **Server change:** none until tested (if confirmed: hold the arrival / physics until the client has the assets, e.g.
  arrive on the surface first or keep CavernArrivalRescue).
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L274.js, log re/hooks/leadtests/logs/L274.jsonl): three real Underground Adventure trips from
  landscape 464 to 406 (dev 'cave 406' = Caves.TravelRandom, the Travel menu path; god on), arriving at cavern
  graveyards 4 (y 372.2), 9 (y 74.6) and 13 (y 369.0). On every landscape change the client built a new classifier,
  FUN_143fe9370 added the first cave asset (count 1, pending 1), then within 0.2-0.3 s the second, FUN_143fe9ad0
  installed both (count 2, +0x184 set) - all BEFORE the first FUN_143fe98f0 cave-class call of that classifier and
  before physics was released (FUN_143324910 0 -> 1 about 1-7 s later). Not one cave-class call ran with 0 assets
  installed (per-second counters: zero = 0 throughout) [P]. All three arrivals stood (pos unchanged 15 s apart,
  console.log 12:26-12:30 UTC). So the L273 candidate (floor cells judged before the continent's cave assets are
  installed on a cross-landscape arrival) is refuted: the client installs the cave data first. The gy38 fall of 10-18
  cannot come from the cave classification (its arrival is class 1, L273) nor from asset timing; it predates the later
  arrival / physics-hold fixes and has not reproduced in any logged deep arrival since (gy24, gy38, c640 explained in
  L273, graveyards 4 / 9 / 13 here).
- **Server change:** None. CavernArrivalRescue can stay as a safety net (default on) but is not needed for the cave
  classification.

### L273. What makes a cavern floor cell's cave class 2 (no terrain generated, the player falls) (runtime test 2026-11-11)
- **Seen [P]:** In the L195 / L205 run, FUN_143fe6d60 gave the c640 floor cells class 2, so generation was never
  asked and no floor was built (an 86 m fall). gy24 and gy38 got class 1 and stood. Earlier runs had c640 standing
  and gy38 falling, so the class changes between runs.
- **Try next:** hook FUN_143fe6d60's inputs (the cave tile lookup, CaveManager / CavePlacementAsset state) plus the
  .cpa / cave tile load events on one falling and one standing arrival, to see whether class 2 means "tile data not
  loaded yet".
- **CLOSED 2026-11-11 (client data):** Class 2 is static data, not timing: the cell lies wholly inside carved cave
  air. The 11-11 c640 arrival was a point in mid-air of a 150 m tall cavern; the player dropped 86 m onto that
  cavern's real floor and stood there (console_54.log 10:10:00 / 10:10:30 'pos TestPlayer2: 1089.1 -725.9 -2954.1'). (1)
  CavePlacementAsset layout [P] (FUN_143fa2e20, version 14; both 406 files v14; reader <scratch>\leads4\F\cpa.py
  parses both to EOF): u32 version; u32 nTiles x 39-byte TileInstance (FUN_143fa3c50: u32 tile, f64 x/y/z global dm,
  u32 rot, u8 flag, v>=2 u32 propertyGroup, v>=12 u8 +0x2c, u8 +0x2d = 3 on graveyards); v>=3 u64 +0x80 (v3-12 also
  cell-id lists, grids rebuilt by FUN_143fa67b0); v>=5 records {i32 x4, v>=9 +2} at +0x100 (FUN_143fa3930, not the
  classification); v>=6 u32 +0x11c; v>=7 Caverns (FUN_143fa37e0: u32 x4, Box f64[4] min/max, m Gaps); v>=8
  RoomObjectGaps (FUN_143fa3720); Gap (FUN_143fa3590): ver<10 one byte else u32 k + k x 3 u32, then a Box; v>=11
  Layers stride 0x68 (FUN_143fa4190 -> FUN_143fa3b70); v>=13 the CellClassification LOD array at +0xe8 (FUN_143fa40b0
  -> FUN_143fa3a50): per LOD i32 min[4], max[4] (FUN_143fa3fe0), u32 count1/2/3 (class-1/2/3 cell counts, checked
  243242/212440/320256 at level 2 on 406), bitset u32 bitCount + bytes (FUN_143fa3ee0); dims = max - min + 1; LOD
  index = level - 2. 406 Underground covers levels 2-6, Surface 2-5. Runtime [P]: the classifier list +0x170 holds one
  RefPointer<CavePlacementAsset> per .cpa file; FUN_143ff1310 loads _Surface and _Underground async (FUN_144000110);
  FUN_143fe9370 / FUN_143fe9ad0 install them only when all loaded (+0x180 expected, +0x184 set). All 752 FUN_143fe98f0
  results in L195.jsonl equal the offline decode (752/0). Override set (FUN_143f961a0) can only force class 1. Meaning
  [P from data, piece #2490 vs grid over 735 level-2 cells]: 1 = cell crosses the air/rock boundary (120/120; also 10
  nearly-boundary air cells), 2 = wholly air (409), 3 = wholly rock inside the cave volume (98), 0 = no cave piece
  (98). Levels 0-1 have no grid and always pass the gate. (2) Columns (level 2): gy24 151-152 = 1 (arrival in 152),
  153 = 2, 154-155 = 1; gy38 86-87 = 1 (arrival in 87), 88 = 2, 89-90 = 1; c640 78 = 3, 79 = 1, 80-87 = 2, 88-89 = 1,
  90 = 3. The arrival -639.6 is in cell 85 (class 2); the client's only floor at c640 is cell 79 (-736..-720 m).
  Server carve (piece #2490, tile 104 CavernMiddle01, rot 2, origin y -649.6): air -725.4 to -575.4, so the server
  floor -725.4 (Caves.FloorOf -724.4) is inside the client's class-1 cell 79. All 520 tile-104 caverns on 406: origin
  + 10 m (Caves.ArrivalOffset) is class 2 in 520/520 (85.0 m drop); FloorOf (used by real trips, Caves.cs 243 / 595)
  is class 1 in 520/520. Graveyards (origin + (-11.2, -21.4, +9.6)): 65/81 in class-1 cells; 16 (file order 2, 6, 12,
  13, 18, 22, 37, 39, 42, 47, 48, 55, 56, 61, 76, 80) sit 0.5-1 m above a cell boundary in a class-2 cell over a
  class-1 cell [effect untested, I]. (3) The runs did not differ: 11-11 trip 2 was 'tp 1088.0 -639.6 -2952.4 nosnap' =
  origin + 10 m; the 10-14 '-640 worked' runs used another piece (#2479) and their pass only needed a creature log
  line; MODLOG's 'landed on the floor' is the same 85 m drop; 0.589 and 0.695 .cpa / .cav files are byte-identical.
  gy38's 10-18 fall (real Underground Adventure trip by the user's client) vs 11-11 stand (dev tp from 406's own
  Spire) used the same class-1 arrival, so the class cannot explain it; the remaining candidate is the continent's
  assets not yet installed on a cross-landscape arrival (classifier count 0 gives class 0) - new lead L274.
- **Server change:** None for real trips (FloorOf lands on class-1 cells for all 520 caverns). (a) Tests/docs: stop
  using origin + 10 m (Caves.ArrivalOffset) as a tp target, use Caves.FloorOf; correct the ArrivalOffset comment in
  Caves.cs (it is an 85 m drop through a 150 m cavern). (b) Port cpa.py's grid into
  LandmarkEmulator.EnvServer.Core/Terrain/CavePieces.cs as CavePieces.CaveClass(level, cx, cy, cz, zone) (v13/v14 LOD
  array after the layer records, FUN_143fa63a0 index, Underground + Surface combined as FUN_143fe98f0). (c)
  Graveyards.TripProblem / CheckArrivals ('cavecheck') report the client class of the arrival cell and the cell below,
  flagging arrivals not in / over a class-1 cell (16 on 406); exclude only if a runtime trip to one falls. Keep
  CavernArrivalRescue and the depth filter until L274 is tested.

### L264. Coarse LOD copies: what the updateBlockLOD port leaves open, and the cylinder's triangle texture (lod-qef.md, local/lod-qef, 2026-11-01)
- **Built [P rule, I bit-exact]:** Mesh Shapes went blocky at a distance because the server's coarse copies gave no
  vertex to any coarse cube whose low corner was air: 55 % of the level-3 surface cubes on TestPlayer2's shapes, so 0.8 m
  stairs from the level 2 → 3 switch at about 100 m. The client never builds coarse blocks (VoxelFarm::updateBlockLOD
  FUN_142aadbb0 has no caller). TerrainLod now ports it line for line, with its SVD (VoxelFarmQef, FUN_142aa2900 …
  FUN_142aa5700). Level-3 surface cubes without a vertex drop from 55 % to 2 %. Profiles match level 2 within 0.02 m at
  level 3 and about 0.1 m at level 4. Neighbour-aware refresh: an unchanged copy keeps its version.
- **Review fixes (2026-11-01, local/lod-qef):** versions now come from the content (0x40000000 | CRC-32 of the compact
  form & 0x1FFFFFFF, TerrainLod.ContentVersion). The children's sum could come back after a restart for different
  content (a copy reads its neighbours since the port), and sum | 0x40000000 equalled the corner rule's sum | 0x20000000
  for about a quarter of CRC-versioned build cells (bits 29 and 30 both set). Content versions have bit 29 clear, so
  every corner-rule copy is refetched once. Empty copies read as missing one level up, as after a restart. The 2-row
  QEF (one quad) reads U[2][2] unwritten (FUN_142aa3140); the port now keeps the client's two buffers (first solve,
  corner re-solve) and zeroes them at each parent, so a copy no longer depends on the worker split.
- **Open:**
  - **Bit-exactness against the client's code** is argued (the decompile read line by line, the asm checked at every
    sum / product order, no FMA) and tested (the exact SVD, hand-worked parent cases), not executed. The function never
    runs in the client, so Frida cannot capture it.
  - **Live's predicate and box:** a full rebuild (pred = true, whole cell) is assumed. Live probably updated
    incrementally after edits (dirty predicate, the "written" mask local_fae8, the old parent contents kept outside the
    box), which can differ from a full rebuild.
  - **Which store live passed:** one layer [I], and whether unedited neighbour cells came back missing or as empty
    blocks. The port's result at the edges of edited areas depends on it: a quad needs all three cubes' blocks.
  - **The neighbour writes on thin features** (the cubes next to a 1-voxel plate get vertices on their far face,
    (170, 98, 170) / (170, 149, 170) in the test): this is the decompile's rule, not yet seen in game.
  - **The triangle texture on a freshly placed cylinder** (seen up close, gone after one Smooth pass): the trace puts any
    view nearer than 80 m at level 2, where client and server data are identical. So it is not the coarse copies; it is
    the client's level-2 mesher or the paste path (CCopyPasteMesh FUN_142a7ca80) on that data. One hint: Mesh Shapes
    cells carry big centred fills, for example 20270A90BD02701B has 28,160 centred vertex-only voxels, which Smooth
    rewrites.
  - **Start-up cost:** about 23 s per landscape of ~24,000 stamped cells on 3 threads (the corner rule took 14 s on
    one). The copies could be kept on disk to skip rebuilding unchanged ones.
- **Try next:**
  - Run FUN_142aadbb0 from the exe in an x86 emulator (unicorn; needs the user's OK to install it) on the 464 cells and
    compare bytes with TerrainLod.UpdateBlockLod.
  - The client's normals and texture blend for block cells (getBlockContourData FUN_142aa8830's QEF blend, the
    triplanar texturing), on the cylinder cell before and after Smooth: offset histogram, centred count.
  - An in-game look at Mesh Shapes and a 1-voxel wall from 100-300 m once the branch is deployed (not tested in game
    yet).
- **STILL OPEN 2026-11-05 (client map):** The client map adds nothing. VoxelFarm::updateBlockLOD FUN_142aadbb0 (and
  updateBlockLODDeprecated FUN_142aac2b0) have no direct callers and appear in no vtable in rtti_695.tsv. So the
  client never runs them and bit-exactness can only be shown by emulating them. Live's predicate and box, and which
  store live passed, are server-side behaviour. The cylinder triangle texture lives in the client's level-2 mesher /
  paste path (CCopyPasteMesh FUN_142a7ca80; getBlockContourData FUN_142aa8830). Neither has a hand summary yet. Best
  sources: a unicorn run of FUN_142aadbb0 on the 464 cells (needs the user's OK to install it); an in-game look from
  100-300 m with the test client; 2016 videos of Mesh Shapes at distance (<tools folder> yt-dlp / ffmpeg) to compare live's
  coarse look.
- **ADVANCED 2026-11-11 (client map, all waves):** Cylinder triangle texture, explained [P]: - Mesh Shapes voxels are
  made by the builder's own client. The mesh voxeliser is FUN_142a80940 / FUN_142aed1b0 (the CCopyPasteMesh wrapper,
  vtable 144c40380) and the cell goes out as an ordinary ApplyDiffRequest. The server stores those voxels as sent and
  sends the builder nothing back (docs/terrain.md 'Where brush edits land', BuildPlacementTests), so the 28,160
  centred vertex-only voxels came from the client. - Live's patch note on the Fill tool's 'Smoothing Enabled' option
  (29 Aug 2016, design/forum/patches) says shapes placed in 'dirty' air 'will be affected by what has been done to the
  air previously', and Heal cleans it up. Mixed-up faces in dirty air were therefore live behaviour, and Smooth / Heal
  is the cure, as seen. - Correction: FUN_142a7ca80 is not the paste path. Its summary is a ray cast through level-2
  cells into a 2D grid. The paste / stamp path is FUN_142a7eeb0 / FUN_142aed380, with the commit in FUN_142ab36d0.
  Still open: - Bit-exactness: updateBlockLOD FUN_142aadbb0 never runs in the client. Needs the unicorn emulation run,
  which needs the user's OK to install. - Live's predicate and box, and which store live passed: live server
  behaviour. - Neighbour writes on thin plates and the start-up cost. Next source: an in-game look with the test
  client at a Mesh Shape and a 1-voxel wall from 100-300 m, plus the unicorn run of FUN_142aadbb0 on the 464 cells.
- **Server change:** Check whether the server marks pristine air as dirty: it should store no vertex-only voxels in
  air cells live would have left untouched (for example from dig SurfaceVertices or server stamps), since that changes
  how a later shape looks. No change to TerrainLod until the emulation run.
- **ADVANCED 2026-11-11 (client map, third pass):** Newly known this pass: (1) How live's coarse LOD looked, from
  forum threads already on disk. design/forum/patches/2016-06-15-57451-update-notes-june-16-2016.md lines 186, 461,
  546 and 560: after the June 2016 engine update, distant builds looked like a 'blob of melted crayons' and 'bubbles'
  (smooth merged blobs, not stair-steps), and 'the LOD [moved] on the cursor' instead of the avatar.
  design/forum/all/2016-08-29-57902-game-update-august-29-2016.md: the 'melted crayon' coarse look stayed until the
  fine cells arrived (seconds normally, minutes when broken, and stuck after teleporting between build sites). Smooth
  blobs fit a QEF-based coarse vertex (our TerrainLod.UpdateBlockLod port of FUN_142aadbb0) and do not fit the old
  corner rule's blocky 0.8 m stairs. This is qualitative support only, not a bit-exact check. (2) Videos: I searched
  for 2016 Mesh Shapes and long-distance footage ('landmark game mesh shapes 2016', 'fill tool shapes smoothing 2016',
  'build tour september 2016'). I downloaded Z99Ap6H7dZU (26 Sep 2016 'Game Update', 81 s: launcher and desktop only)
  and -gdG1RyyxtM (24 Sep 2016 'Landmark development compilation', 287 s). Its frames every 8 s show only close-up
  play, no Mesh Shape or 1-voxel wall at 100-300 m, so nothing could be measured. Mesh Shapes date from the 28 Jul
  2016 notes (design/forum/patches/2016-07-27-57751-game-update-july-28-2016.md:30-36, 'best used at fairly large
  scale'). Still open: bit-exactness, because updateBlockLOD FUN_142aadbb0 has no caller and no vtable entry, so it
  never runs in the client. Live's predicate, box and store are live server behaviour. The thin-plate neighbour writes
  and the start-up cost remain. What to install, with the user's OK: the Python package unicorn (pip install unicorn;
  capstone optional for tracing). Then map the 0.695 Landmark64.exe .text/.rdata read-only, stub the allocator
  (FUN_142c04c50/FUN_142c05ef0) and the store vtable reads, run FUN_142aadbb0 on the 464 test cells, and compare the
  bytes with TerrainLod.UpdateBlockLod. An in-game look with TestPlayer2 at a Mesh Shape and a 1-voxel wall from 100-300 m
  would be a second, weaker check once local/lod-qef is deployed. [needs: install-permission]
- **Server change:** No change to TerrainLod. The earlier check still stands: the server should not create vertex-only
  voxels in pristine air. Note from L249: the client's own erase leaves material-0 voxels that still have a vertex
  wherever a box face crosses an edge (FUN_142a88de0). Vertex-only voxels in air are therefore normal live client
  output; the server should keep them as sent and should not scrub them.
- **ADVANCED 2026-11-11 (emulation):** Bit-exactness CLOSED 2026-11-11 by emulation (trace/0695/lod-emulation.md;
  harness <scratch>/lodemu): the client's own FUN_142aadbb0, run from Landmark64.exe in Unicorn 2.1.4, writes
  byte-identical parent blocks to TerrainLod.UpdateBlockLod on 158 parents / 1,436,442 voxels (cylinder cells, every
  level-3 parent of 464, level 4 of 464, samples of 391 / 415 / 460, 24 synthetic stress parents incl. 1-voxel plates
  on cell borders): flags 0, materials 0, offsets 0 differing. The harness detects a planted difference (0xFFFC
  interior air, read as air by the server on purpose). Coverage 286 of 308 branch sides; only exactly-rounded SSE/SSE2
  maths. Neighbour writes on thin plates are the client's own behaviour. Still open, both about live's server not the
  exe: which predicate and box live called it with (we use a full rebuild, always true), and whether live's store
  returned unedited neighbour cells as missing or empty.
- **Server change:** none (port proven exact)
- **CLOSED 2026-11-11 (emulation):** The three points left after the 11-11 emulation entry are answered (Unicorn on
  Landmark64.exe 0.695 with the lodemu harness; scratch <scratch>\leads4\E: incr.py, emptytest.py, footmag.py,
  manifest*.py, ver.py, cdis.py, lod.asm, run_*.log). (1) Predicate and box. [P asm 0x142aae0a1-0x142aae0ae] the
  predicate is called as pred->vtbl[0](pred, (u16)(z*40+x)*40+y) once per parent voxel: a per-voxel dirty set. [P
  decompile] a pred-false voxel is still computed when a lower neighbour was written this call (local_fae8 mask), only
  doing neighbour writes into written voxels; hasVertex is still filled. [P test, incr.py] incremental(S1, old parent,
  pred, box) vs full(S1) byte for byte: real cells (cylinder 13, landscape 464 25 edits): pred = 'reach' (parent
  voxels whose children or any child read at -3..+4 changed) 0/38 differ; reach+1 0/38; foot+1 0/25; reach with a
  whole-cell box 0/38; synthetic stress parents: reach 2/21, reach+1 and reach+2 0/21; the control (pred false)
  differs in every changed edit. Footprint-only pred differs in 15/25 (464) and 7/13 (cylinder) edits (vertex offsets
  1-2 parent voxels outside, mostly the -axis side, up to about 0.78 m at level 3); pred = true with a limited box
  2-4/25 real, 12/21 synthetic (upper box faces lose neighbour writes). So any predicate covering the change plus the
  read reach plus one parent voxel gives byte-identical copies; the box then does not matter [P]. Live's caller:
  changed-voxel sets as per-cell {i32 min[3], max[3], BoxPartialBitSet<40,40,40>} (TerrainCell MaterialChangeInfo
  reader FUN_1431468f0) [P]; LOD as queued Environment Server jobs ('Cell Poi/Permanent/Timed Persistent/Transient
  Lod', 'Cell Composite Update Lod', FUN_143c74ef0) [P]; the captured live manifest
  (WorldServer/Resources/PacketDumps/TerrainCellManifest.bin) has level-2 cells without a coarse parent (53 / 89 /
  1,931 in layers 0/1/2) [P], i.e. LOD lagging behind edits [I]. The caller itself is server-only code (FUN_142aadbb0
  / 0.589 FUN_142a15480 have no caller); the steady state equals ours either way. (2) Store: missing or empty. [P]
  IBlockData get(id, create) vtbl+0x18 = CBlockData FUN_142ab21d0: map lookup, fallback source, null when create = 0
  (only create = 1 allocates a zeroed 384,000-byte block); the client's IBlockIO is a stub (FUN_143f9d770): a
  never-written cell is missing, an emptied cell stays an empty block while held. [P capture] every listed live coarse
  copy has a listed child (layers 0/1 all; layer 2 40,201 of 40,202 at level 3, 21,338 of 21,338 at level 4); no
  version-0 entries; no shared 'empty' coarse version; versions are content hashes (0xd921d4e2 on 6,825 layer-0 and
  247 layer-1 level-2 cells; every level-3 parent of eight 0xd921d4e2 children is 0xa121c4de, 334/334 and 12/12). So
  live built copies only over existing children and listed no empty copies, as the server does. Sensitivity
  (emptytest.py): neighbour ring as empty blocks 0/38 real parents differ; absent children as empty blocks only the
  cylinder (4/6 parents, 61 offset voxels). (3) Start-up cost: a server engineering choice (TerrainLod.BuildAll about
  23 s per stamped landscape on 3 threads); live kept versioned coarse copies built by queued jobs [P names /
  versions, I persistence]; point (1) proves a reach+1 incremental rebuild is exact.
- **Server change:** None for correctness (TerrainLod / VoxelFarmQef match the client and live's store). Optional
  start-up optimisation (TerrainLod.cs BuildAll ~204, BuildCopy ~441): persist each copy's Saved bytes and Version per
  landscape with a hash of its 4x4x4 input-grid versions; at start rebuild only parents whose input hash changed,
  level by level; a per-edit incremental update is exact with pred = parent voxels within the read reach (child
  -3..+4) dilated by one parent voxel, on the old parent block. Never use a footprint-only predicate or pred = true
  with a limited box.

### L265. Pioneer ore veins: the exact Pioneer ground, and what else uses the estimate (pioneer-veins.md, local/pioneer-veins, 2026-11-01)
- **Built [P rule, I closest-to-live default]:** ore stood as blocks on the Pioneer grass (report 2026-11-01): the
  server's Pioneer ground is the surface cache's estimate (1029.0 m; the client draws 1027.4-1029.5 m) and ore it sends
  is solid on the client, while the client's own vein code repaints only solid generated voxels (FUN_143fdb110). Now ore
  goes only under the cache's floor (3 × 3 lowest cell bottom − 1.2 m; held on 31 baked landscapes) where the grid is
  coarser than 2 m; PioneerSurfaceVeins buried (default: veins start at that floor) | off; PioneerSurfaceIron false
  (26 Apr 2016 "(non-Pioneer)"); Pioneer vein cells get new versions so cached meshes are redrawn. Classic islands
  identical (digest over 132 regions of 406).
- **Open:**
  - the exact Pioneer ground (live's flush patches need it): the VeinProvider+0x38 height query (virtual +0x58) or the
    procedural generator FUN_1440230d0, or Continent_Shape_440 + the Museum world settings' biome heights; a 2 m bake
    makes 464-468 classic again (TerrainHeights.StepOf 2);
  - the other users of TerrainHeights464-468 carry the same ~1-2 m error (not checked): the Pioneer slab's fill / cut,
    dig shells, tree / plant heights, claim height checks (Claims.HeightRefusal);
  - whether live's server left surface iron (vein 247) off the Pioneer lands by rule (the note says so; the vdt lists it);
  - VeinProvider+0x48 bit 0x80 (about 10 % of ore voxels get material 0 in FUN_143fdb110): who sets it, did live?
- **Try next:** Frida on the +0x58 height query in a patched test copy (user's go-ahead); 2016 Pioneer videos (Olgrey
  mRL8wKF36u4, Verlin Lj7o-3o93Kg) for ore patches on the plateau; read FUN_1440230d0's height path in the decompile.
- **ADVANCED 2026-11-05 (client map):** The map names the object pioneer-veins.md called the procedural generator.
  FUN_1440230d0 is the ctor of VoxelFarm::ContinentMapHeightmap (it sets that vftable; called from FUN_143ff9e30 with
  core +0xa43 / +0xa1d / +0xa05). It holds VoxelLayerPropertyGroup arrays. So the Pioneer ground at VeinProvider +0x30
  comes from the continent heightmap plus layer property groups, not a free noise generator [P class, I path]. Its
  methods (FUN_143f8a080, FUN_143f9e290, FUN_143f905b0 BiomePoller helper, ContinentMapHeightmapTerrain
  FUN_143f9ed10..ef20) have only auto summaries. Still missing: the exact heights, the other TerrainHeights464-468
  users, the surface-iron rule, and VeinProvider +0x48 bit 0x80.
- **Server change:** none yet; next: decode ContinentMapHeightmap's height query (FUN_143f8a080 / the
  ContinentMapHeightmapTerrain virtuals) against Continent_Shape_440 offline, or a Frida read on a patched test copy
  with the user's OK; 2016 Pioneer videos (Olgrey mRL8wKF36u4, Verlin Lj7o-3o93Kg) for surface ore.
- **ADVANCED 2026-11-11 (client map, all waves):** Newly known: 1) Surface iron [P, closed sub-question]: the 26 Apr
  2016 hotfix notes (design/forum/patches/2016-04-26-56999..., line 248) say iron is 'available on the surface of
  (non-Pioneer) Landscapes'. Live kept surface iron off the Pioneer lands by rule, so our PioneerSurfaceIron=false is
  the live default. 2) Terrain branches [P]: VoxelFarmCore::Init FUN_143ff9e30 picks one of three terrain types: -
  core[0xa6e]==2: TerrainMeshLayer FUN_144088210 + TerrainMeshSurfaceCache%d.csc, no veins or ocean; - byte
  core[0xa54]==0: plain CHeightmap/CHeightmapTerrain FUN_142b07fb0; - otherwise: ContinentMapHeightmap FUN_1440230d0 +
  core vt+0x50. Only this branch gives the VeinProvider +0x30/+0x38 (FUN_143fdce70). Pioneer uses
  ContinentSurfaceCache440-444, so it is not mode 2. The bake's 'zone origin everywhere' suggests [I] that Pioneer
  takes the plain CHeightmapTerrain branch, or a different sampler than the one the bake hooks. 3) Height formula [P
  class]: ContinentMapHeightmap vf4 FUN_144027fb0 gives the float height as a biome-weighted blend of per-biome
  heights. Each one is a base heightmap sample × scale plus clamped fractal noise (FUN_142b06340), with noise tables
  seeded by FUN_143f89720. 4) VeinProvider +0x48 [P]: the ctor FUN_143fd89c0 clears the byte. No client code sets bit
  0x80, and the vein writer FUN_143fd8f50 has no client caller. So the 10 % material-0 thinning was server-only state
  on live. Still missing: the exact Pioneer heights, and an audit of the server users of TerrainHeights464-468
  (OreVeins, TerrainEdits 982/1124/1165/1263/1472, TerrainMaterials 117/146, Abilities 568/630/764, BuildingDelete
  279, Caves 601, Claims 628/1501/1517/1872). Best next source: a runtime test with the test client on a patched 0.695
  copy (user's OK). On Pioneer 464, read core[0xa54]/[0xa6e] and core[0x9cb]'s vtable, then re-run tools/terrain's 2 m
  bake against that object's height virtual (or FUN_144027fb0 if it is the ContinentMapHeightmap branch).
- **Server change:** Keep PioneerSurfaceIron=false and cite the 26 Apr 2016 note in its comment. Add an option for the
  VeinProvider 0x80 thinning (10 % of ore voxels left as material 0), default off: no client code sets it, so treat it
  as live server state. Once the 2 m Pioneer bake exists, set TerrainHeights.StepOf 464-468 to 2 so ore veins sit
  flush with the ground. Then re-check the TerrainHeights users listed above on Pioneer (slab fill/cut, dig shells,
  trees/plants, Claims.HeightRefusal / SiteHeightAt).
- **ADVANCED 2026-11-11 (client map, third pass):** New this pass [P]. 1) The terrain branch for our Pioneer lands is
  settled offline. In VoxelFarmCore::Init FUN_143ff9e30, param_1 is a longlong*, so 'core[0xa54]' is byte +0x52a0 and
  'core[0xa6e]' is int +0x5370. The core holds a copy of the ContinentDefinition at +0x5218: FUN_143f8bcf0
  copy-assigns the ~0x198-byte record to core+0x5218
  (re/decomp_annotated_695/by-system/engine-terrain-voxelfarm.c:147623, 151203, 151215; accessor at 146068). So
  +0x52a0 = def+0x88 UseContinentMap and +0x5370 = def+0x158 ProceduralLayerType. Both offsets fit, and they come from
  the INI / row loaders FUN_143cdf940 / FUN_143ce07c0 (engine-terrain-voxelfarm.c:135591-135596). The server builds
  Pioneer ZoneDetails from the captured 406 record
  (LandmarkEmu/LandmarkEmulator.WorldServer/Game/Landscapes.cs:396-414, which changes only IDs, offsets and maps), and
  that record has UseContinentMap=true and ProceduralLayerType=1 (ContinentDefinition.cs:54, 114). So the client takes
  the ContinentMapHeightmap branch (FUN_1440230d0) on Pioneer. The 2026-11-11 [I] guess of the plain CHeightmapTerrain
  branch is wrong for this server. 2) The height formula and all its inputs are offline. FUN_144027fb0 returns base +
  Σw·h / Σw. The base comes from FUN_144025650, the shape / height-layer cell lookup on Continent_Shape_440.bmp and
  Continent_HeightLayerIds_440.bmp at ContinentDefinition +0xE4 / +0xE8 m per texel. The weights w come from the four
  biome samples of FUN_1440263a0 (BiomeIds blue channel = VoxelBiomes ID, as TerrainMaterials.cs:17 already decodes).
  Each biome height h is FUN_142b06340 = tile sample × scale + clamped noise × NoiseAmplitude. Every live height layer
  in gameData695/VoxelHeightLayers.txt has NOISE_AMPLITUDE 0 (only id 48 'Test' has noise), so the noise term drops
  out. The Pioneer biomes give these layers: TropicalSurface Plain / Path (71 / 74) -> layer 46 Tropical_LowRepeat
  (tile set 20, period 35, amplitude 0.05); OldGrowth 72 / 75 -> 55; Deciduous 73 / 76 -> 50; Tundra 80 / 81 -> 57;
  Ocean 54 -> 17 (VoxelBiomes.txt). The tile sets (VoxelPeriodicTileSets.txt) are on disk at
  CommonData/Voxel/materials/Voxel_HeightMaps_<name>.set. These are u16 samples, 2,359,296 bytes = 1024² × 1.125 × 2
  (Field001 512² × 1.125 × 2); the exact tiling / mip layout is still to be decoded. 3) VeinProvider 0x80 and surface
  iron were already closed on 2026-11-11 (no client setter; 26 Apr 2016 note). Searched without result: packgrep of
  all 0.695 packs for UseContinentMap / ProceduralLayerType / NoiseOctaves, and gameData695 for per-continent flag
  columns. Live's own Pioneer ContinentDefinition is not in any local file; only the 406 capture exists. 2016 videos
  were not used: a 1-2 m ground offset cannot be measured from video frames. Still missing: an offline port of
  FUN_144025650 (shape / height-layer base), FUN_1440263a0 (biome weights), the periodic-tile sampler (CHeightmap
  virtual +8) and the .set layout. Then check the port against the surface cache (re/tools/csc_heights.py: the client
  draws 1027.4-1029.5 m) and bake TerrainHeights464-468 at 2 m. The server-side audit of the other TerrainHeights
  users is repo work, not client data.
- **Server change:** No change to the sent ContinentDefinition: Pioneer uses the ContinentMapHeightmap branch because
  the 406 template sends UseContinentMap=1 and ProceduralLayerType=1. Next, write an offline tool (re/tools/terrain)
  that ports FUN_144027fb0 with no noise (all live layers have NOISE_AMPLITUDE 0): the shape / height-layer base plus
  a biome-weighted tile sample × TILE_AMPLITUDE from Voxel_HeightMaps_*.set via VoxelBiomes -> VoxelHeightLayers ->
  VoxelPeriodicTileSets. Check it against ContinentSurfaceCache440-444, then write 2 m TerrainHeights464-468.bin and
  set TerrainHeights.StepOf 464-468 to 2. After that, re-check the TerrainHeights users on Pioneer (OreVeins,
  TerrainEdits, TerrainMaterials, Abilities, BuildingDelete, Caves, Claims.HeightRefusal / SiteHeightAt). Keep
  PioneerSurfaceIron=false, and add the VeinProvider 0x80 thinning as an option that is off by default.
- **CLOSED 2026-11-11 (outside data):** Every open point answered. (1) The exact Pioneer ground, rebuilt offline and
  checked against the client [P] (<scratch>\leads4\D\port.py, ground.py). Branch UseHeightLayerMap=1 (from the 406
  template); ground = (a) base height: FUN_144025650 / FUN_144022dc0 read Continent_Shape_<c>.bmp bilinearly, rows
  top-down, texel lo = G<<8|B, hi = A<<8|R, base dm = lo/65535 x ExtentsY x 10, map origin (offset - extents/2) x 10
  (FUN_144024350 +0x1c0/+0x1d0), 6.4 m per texel (def+0xE4); (b) height layer: FUN_144024790 -> FUN_142b06340 ->
  CPeriodicTileSet vf1 FUN_142b02b10 (capstone; Ghidra shows it empty) samples the tile set wrapped and bilinear at
  x/period, scaled by hi/65535 (not TILE_AMPLITUDE); for Pioneer HeightLayerIds_440 is all layer 56 -> tile set 28 =
  Voxel_HeightMaps_Tundra_Small001.set, period 20; .set = u16 size^2 grid + two size^2/8-byte grids (loader
  FUN_142b02810); (c) material displacement in FUN_144085670: per biome material disp = byte map(x*DISPLACEMENT_FREQ,
  z*freq) x DISPLACEMENT_SIZE + SHIFT in dm (byte sampler FUN_142b061e0), map = VoxelProceduralMaterials DISPLACEMENT
  textures/<name>.bmp channel 0, rows not flipped, weighted by angle band and HEIGHT_MIN/MAX (global dm), largest
  weighted value wins; the instance mask is unused (VoxelFarmCore::Init passes 0 for terrain +0x20); displacement
  evaluated on a 10 m grid aligned to global dm multiples of 100, bilinear in between [P measured; code not traced].
  Checks: vs 2 m client bakes on flat ground |model - bake| p50/p90: 417 0.03/0.12 m, 418 0.04/0.15, 419 0.12/0.34,
  420 0.10/0.28, 421 0.08/0.21, mean about 0; vs in-game points on 464 (2026-11-01): model 1027.89/1027.92/1027.84 vs
  TestPlayer2's feet 1027.90 and picks 1027.82-1027.95, model 1027.42-1027.45 vs 1027.42, model 1029.16 at the Spire
  centre vs 1029.3-1029.5 measured; vs the client surface cache: in 464-468 100% of 16 M samples per land inside their
  own ContinentSurfaceCache44x texel band, none below the 3x3 floor. Plain biomes 71/72/73/80 and Path biomes
  74/75/76/81 covered. Limits: steep slopes / coasts p99 about 1 m; desert placement noise (plfreq 0.01) not ported.
  Finished 2 m grids in pack_heights format: <scratch>\leads4\D\bake\TerrainHeights464.bin ... 468.bin (ground
  739.7-1042 m, plateau p5-p95 about 1027-1036 m); the old 16 m estimate was off by p10 -4.1 m to p90 +1.6 m (465
  tundra about 3 m low, SHIFT 14-17 dm). (2) What else uses the estimate [P, repo grep]: everything reads the one grid
  through TerrainHeights.HeightAt / Slope / DepthBelowGround / OnGround / Has: OreVeins (GeneratedSolid, starts;
  CoarseGround and SurfaceCache.FloorAt switch off at StepOf 2), TerrainEdits 982-1476, TerrainMaterials 117/146/172,
  Pioneer.Slab.cs, Spire.cs platform, Claims 628/1501/1517, Gathering and Gathering.Stream, Creatures (12 uses),
  Graveyards.Arrivals / Landscape, Landscapes.ArrivalPoint, Pets, Pathing, WorldNpcs, LandmarksOfLandmark,
  ProceduralPlacement, Abilities 568/630/764, BuildingDelete 279, Caves 601, InstancedGames.Finder, Store, MiscHandler
  257, AdminCommands.Monitor, DevCommands; Spire and slab stamps already in the dev world were made against the old
  estimate. Optional refinement: trace the 10 m grid (FUN_144092f50 / cell evaluation); one in-game spot check on
  465-468.
- **Server change:** Copy <scratch>\leads4\D\bake\TerrainHeights464-468.bin into gameData695 replacing the 16 m csc
  grids (TerrainHeights.StepOf becomes 2; OreVeins.CoarseGround and SurfaceCache.FloorAt turn off, surface veins start
  on the real ground as flush patches). New bit in OreVeins.VersionBaseOf for the new Pioneer vein layout. Restamp /
  recheck the Spire platforms and Pioneer slabs on 464-468 (account reset fine). PioneerSurfaceVeins buried/off stays
  an option, default the live flush behaviour; PioneerSurfaceIron=false; the 0x80 thinning an option, default off.
  Commit port.py / ground.py / bake_pioneer.py as re/tools/terrain/pioneer_bake.py with the formula and function
  addresses; update docs/terrain.md, pioneer-veins.md section 7 and re/tools/csc_heights.py's note.

### L211. A voice service for self-hosted servers (L181) (phaseE2-social.md N4)
- **Need:** a Vivox-compatible endpoint the 2016 SDK (vivoxsdk_x64.dll, "%s/api2/", SIP) can log into, and the
  server-side account / channel-URI scheme to hand out with VoiceLogin / VoiceJoinChannel.
- **Searched:** the client (protocol decoded; no URI parsing; only "enlp.vivox.com" debug host); no open-source Vivox
  server is known.
- **Try next:** whether a current Vivox (Unity) developer account accepts the 2016 SDK's connector / login requests;
  then a VOICE_* setting set (off by default, as there is no service) that sends VoiceLogin + Proximity / Guild /
  Group channels as live did.
- **ADVANCED 2026-11-05 (client map):** New [P]: the voice host is an ini setting, not hard-coded. FUN_1430cfec0 reads
  [Voice] BaseURI, default 'enlp.vivox.com', and FUN_1430ce900 connects to '<BaseURI>/api2/'. So a self-hosted service
  could be reached by setting Voice.BaseURI in the client's ini (for example from the LaunchPad replacement), with no
  change to the exe. VoiceLogin / VoiceJoinChannel (0xB9 subs 0 / 1, FUN_1430cfad0 / reader FUN_1430cb780) carry only
  length-prefixed strings. Joins strip a 'user.' prefix for custom channels (FUN_1430d0a70), and a join refused with
  403 / 404 prints 'Failed to join channel' (FUN_1430d5890). Still missing: a Vivox-compatible endpoint the 2016 SDK
  can log into. That cannot come from the client. Try the current Vivox developer service against the 2016 connector
  and login calls, or an open SIP / api2 shim.
- **Server change:** Optional VOICE_* settings (off by default): base URI, plus sending VoiceLogin and Proximity /
  Guild / Group joins as live did. Document that the client must have Voice.BaseURI set in its ini.
- **ADVANCED 2026-11-11 (client map, all waves):** New [P] (from the shipped SDK and client): - vivoxsdk_x64.dll is
  SDK version 4.6.0016.21430. It refuses an acct_mgmt_server that does not start with http or https, so a plain-http
  local shim is allowed. - The account side is SOAP: urn:SOAP_Account_Server, /ws/server.php, viv_acct_search.php,
  auth_token, signedDoc. Media goes over SIP and RTP (ortp_x64.dll), with STUN on UDP 3478. - FUN_143691370 (connector
  create, server URL plus port range) can start an out-of-process voice service through FUN_1436a9360 ('%s -lf logs
  -lp vvs -ls .log'). The install has only the DLLs (vivoxsdk_x64, vivoxoal_x64, vivoxplatform, ortp_x64), so the
  in-process path is used. - FUN_1430d4720 logs in through FUN_143691770 with the VoiceLogin strings +0x48 (name) and
  +0x60 (password) once connector state is 3. Still missing: the exact HTTP/SOAP and SIP exchange a compatible service
  must answer. Next source: a runtime test with the test client. Set Voice.BaseURI to a local HTTP logger and send a
  VoiceLogin. Record the first request (path and SOAP body), then the SIP REGISTER target. That defines the shim.
- **Server change:** Optional VOICE_* settings, off by default: base URI, VoiceLogin, and Proximity / Guild / Group
  joins as live did. Document that the client needs Voice.BaseURI in its ini, and that a service must answer Vivox SDK
  4.6 SOAP account calls (urn:SOAP_Account_Server) plus SIP/RTP. A future shim is a server-side project.
- **ADVANCED 2026-11-11 (client map, third pass):** New this pass [P, from the shipped SDK vivoxsdk_x64.dll
  4.6.0016.21430, read-only: string dump plus a capstone/pefile xref scan, scratch in <scratch>\leads3\1\xref.py
  and vivox_strings.txt]. The HTTP API a compatible service must answer is named by the SDK itself. It is not SOAP for
  login: SOAP (urn:SOAP_Account_Server, /ws/server.php, AddAccount / DeactivateAccount / ReactivateAccount with a
  signedDoc) is only the admin account-provisioning path (fn 0x1802b520c). Login goes to
  <acct_mgmt_server>/<viv_*.php> as an HTTP POST with Content-Type application/x-www-form-urlencoded (strings
  '&%s=%s', 'Failed sending HTTP POST request'), sent with User-Agent 'Vivox-SDK-4.6.0016.21430W'. 1) Prelogin is
  VivoxWeb::WebClient::BeginPrelogin -> 'viv_get_prelogin.php' (fn 0x1802c6ee0). Its reply is XML read with XPaths
  //VCConfiguration/DefaultRealm, DefaultSIPProxy, DefaultSTUNServer, DefaultAttemptUseSTUN, DefaultSTUNTimeout,
  DefaultWellKnownIP, DefaultEchoServer / DefaultEchoPort, DefaultTimeout, SubscribeRetry, ServerPresenceEnabled,
  ReportConfig, DefaultWatson. 2) Signin is BeginLogin -> 'viv_signin.php' (fn 0x1802c2178). Its form fields are
  userid, pwd, displayname, send_sip_creds, user_app, user_puid, app_token, auth_token. EndLogin (fn 0x1802c83a0)
  reads //response/level0/body with account_id, displayname, sip_uri, sip_password or sip_ha1, sip_proxy/level3,
  buddylist_uri, sip_qval, enableSRTP / enableDeflate / enableCompactHeaders, enableAGC / enableAEC, DefaultCodec,
  JitterCompensation, MediaProbesServer, and the optional KeyCodes / TriggerActivation / Crash / MediaProbe transfer
  rules. Every web reply has its status in //status, //code and //msg (fn 0x1802b474c). 3) Media goes through
  eXosip/amsip: SIP REGISTER to the sip_proxy with Digest auth (realm from prelogin), then a SIP INVITE to the channel
  URI from VoiceJoinChannel (the client's console uses 'sip:confctl-2@%s'). Other endpoints a full shim may get:
  viv_signout.php, viv_chan_cmd.php, viv_multi_chan_cmd.php, viv_chan_users.php, viv_call_stats.php,
  viv_report_config.php, viv_buddy*.php, viv_watcher.php. A correction to the 2026-11-05 note: the account-server URL
  normally comes from the server, not the ini. FUN_1430cf6b0 calls FUN_1430ce900(this, login+0x18, ...), which formats
  '%s/api2/' from the VoiceLogin string at +0x18 (trace/0695/agent-leadsC.md:211-218). So a server can point the
  client at its own shim with no ini change, and Voice.BaseURI (FUN_1430cfec0, default enlp.vivox.com) is only the
  default. A risk [I]: the SDK holds an RSA public key (0x180675a90, used at 0x1802b4cd3 right after the //auth_token
  parse), so token-based login may need a Vivox-signed token. The name / password login that Landmark uses
  (FUN_143691770 -> vx_req_account_login) goes through the pwd field and should not need it. Still missing: the exact
  form body, the reply the SDK accepts as success (for example the status text 'OK'), and the SIP REGISTER exchange.
  Only one capture from the real SDK can show these. No open-source Vivox server exists locally, and nothing in
  design/wiki or design/forum describes the protocol (both searched in earlier passes). [needs: runtime-test] Test:
  Dev server only, test client TestPlayer2 (re/dlogin.sh tester2 2) on a fresh copy of <0.695 install> (the
  patched test copy; delete it afterwards). No Frida is needed. 1) In the test copy's UserOptions.ini, set voice
  enabled ([VoiceChat]/[Voice] enable flag, the settings byte at +0x14e0 read by FUN_1430cfec0). 2) On the dev host,
  start a plain HTTP request logger (Python standard library only) on a free port, e.g. 8089. It writes the method,
  path, headers and body of each request to a file, and answers each one with HTTP 200 and the body
  <response><level0><status>ERR</status><code>0</code><msg>test</msg></level0></response>. Also start a UDP listener
  on 5060 that only logs datagrams. 3) Behind a dev-only setting that is off by default (e.g. VOICE_TEST_URI), have
  the world server send TestPlayer2 one VoiceLogin (0xB9 sub 0) after zone-in with: account name 'TestPlayer2', password
  'test', URI string (login+0x18) 'http://<dev host LAN IP>:8089'. 4) Log in TestPlayer2 and wait 60 s. Then log out
  normally and turn the setting off. 5) Collect: the HTTP log (expected: POST /api2/viv_get_prelogin.php, then
  possibly /api2/viv_signin.php with userid / pwd / displayname / send_sip_creds), the test copy's
  logs/VivoxWrapper.log (req_connector_create / resp_connector_create result codes, 'Sending Login request'), and any
  UDP 5060 datagram. Closing result: the first request's exact path and form body plus the SDK's reaction to the ERR
  reply. Run 2 answers prelogin with a VCConfiguration that has DefaultRealm / DefaultSIPProxy = the dev host, answers
  signin with status OK and a body holding account_id, sip_uri and sip_password, then records the SIP REGISTER.
  Together these define the shim.
- **Server change:** Optional VOICE_* settings, off by default: an account-server URI that the server sends in
  VoiceLogin's third string (login+0x18, so the client ini needs no change), plus the name / password and Proximity /
  Guild / Group joins as live did. A future shim must answer form-POST /api2/viv_get_prelogin.php (VCConfiguration
  XML) and /api2/viv_signin.php (response/level0 with status / code / msg and a body holding account_id, sip_uri,
  sip_password or sip_ha1, sip_proxy), then SIP REGISTER / INVITE with Digest auth, and RTP. The SOAP account calls
  are not needed.
- **ADVANCED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy with [Voice] Enable=1 in UserOptions.ini,
  TestPlayer2, VoiceLogin 0xB9/0 sent with the dev 'send' command pointing at a local logger
  re/hooks/leadtests/L211_voiceshim.py; logs saved as <scratch>/L211_*). The Vivox SDK 4.6.0016.21430 does, in
  order [P]: (1) POST {url}/api2/viv_get_prelogin.php with an empty body, User-Agent 'Vivox-SDK-4.6.0016.21430W'; (2)
  POST {url}/api2/viv_signin.php with body pwd=<password>&send_sip_creds=1&user_app=EQN&user_puid=<12
  hex>&userid=<account>; after an ERR reply it retries about every 100 ms. (3) With an OK prelogin (VCConfiguration,
  DefaultRealm 127.0.0.1) and an OK signin (account_id, displayname, sip uri / password / proxy) it accepts both and
  sends classic STUN (RFC 3489) Binding Requests to UDP 3478. (4) Even with STUN answered, no SIP arrives on UDP 5060
  and req_account_login ends with status 1 / code 408 (timeout), then logged_out and a new attempt. VivoxWrapper.log
  shows connector_create OK, 'Sending Login request <account>', resp_account_login 408. Still missing: the SIP leg
  (likely TCP 5060 or TLS 443 to the configured proxy) - next: listen on TCP 5060 / 443 too and read the first bytes.
- **Server change:** none (a self-hosted voice service, L211's goal, needs the prelogin / signin HTTP API above, a
  STUN responder on 3478 and the SIP leg still to identify)
- **CLOSED 2026-11-11 (runtime test):** Runtime tests 2026-11-11, runs 3-6 (test copy with [Voice] Enable=1, TestPlayer2,
  VoiceLogin 0xB9/0 and VoiceJoinChannel 0xB9/1 sent with the dev 'send' command; local logger/responder
  re/hooks/leadtests/L211_voiceshim.py; logs re/hooks/leadtests/logs/L211_http_run3..run6_success.jsonl and
  testcopy695/Logs/VivoxWrapper.log). The whole chain a self-hosted Vivox-compatible voice service must answer is now
  proven end to end [P, runtime]. (1) HTTP POST {url}/api2/viv_get_prelogin.php (empty body): the SDK accepts a BARE
  <VCConfiguration> document (no <response><level0> wrapper) with DefaultRealm, DefaultSIPProxy as plain 'host:port'
  text (127.0.0.1:5060), DefaultAttemptUseSTUN false, DefaultEchoServer/Port, DefaultWellKnownIP, DefaultTimeout
  (reply kept as re/hooks/leadtests/L211_prelogin.xml). The earlier wrapped reply with the proxy as 'sip:' URI made
  the SDK STUN and then fail every login at once with 408 and no SIP at all: that was the 'missing SIP leg'. (2) HTTP
  POST {url}/api2/viv_signin.php (pwd, send_sip_creds=1, user_app=EQN, user_puid, userid): the SDK accepts
  <response><level0><status>OK</status><body><code>200</code> cookie_name, cookie, auth_token, primary, account_id,
  displayname, msg</body></level0></response> without any sip_* fields (re/hooks/leadtests/L211_signin.xml; the format
  OpenSimulator's FreeSwitchVoiceModule serves to the same Vivox SDK family, read from github.com/opensim/opensim,
  OptionalModules/Avatar/Voice/FreeSwitchVoice/FreeSwitchVoiceModule.cs). (3) SIP over UDP to DefaultSIPProxy:
  REGISTER sip:127.0.0.1:5060, From/To sip:<account>@<realm>, Expires 1200, User-Agent Vivox-SDK-4.6.0016.21430W,
  VxApplication EQN; on 401 with Digest realm it re-sends with Authorization Digest username=<account>, realm,
  qop=auth, response = standard RFC 2617 MD5 over HA1 = MD5(account:realm:password) (verified: our computed response
  equals the SDK's). On 200 OK the wrapper logs AccountLoginResp 200 OK, logged_in, and creates its session group.
  Small binary keep-alives ('jaK\0') follow on the same socket. (4) VoiceJoinChannel (0xB9 sub 1 {u8 type, str uri,
  str password, str name}; type 1 Proximity, uri sip:confctl-1@127.0.0.1) makes the SDK send INVITE <uri> with SDP
  offering VIVOXVANI/32000, SIREN14-3D/32000, PCMU/8000 and telephone-event/8000; answering 200 OK with a PCMU SDP
  gives ACK, MediaStreamUpdated 200 OK and SessionUpdated transmit_enabled:true. A 200 OK without SDP leaves a dead
  call ('Maximum number of active calls exceeded' 1060 on the next join). Proximity 3D updates
  (resp_session_set_3d_position) are refused with 1004 on a plain conference URI: positional channels need Vivox's
  positional URI form, to be checked against a positional-capable server. STUN (UDP 3478) is only used when the
  prelogin names a STUN server.
- **Server change:** Optional, default off (setting VoiceService): the world server sends VoiceLogin {account =
  character name (or account id), password = a per-session token, url = the voice HTTP base} at login and
  VoiceJoinChannel per proximity / group / guild channel. Voice itself is a separate service: a small HTTP endpoint
  serving the two replies above (bare VCConfiguration with DefaultSIPProxy host:port; signin OK with account_id /
  displayname / auth_token) plus a SIP registrar / conference server answering PCMU (FreeSWITCH, as OpenSimulator
  does), checking the digest against the session token. Document it in docs/ as the self-hosted voice option; no code
  until the gate.

### L261. Stale layer versions after server writes (stale-terrain.md)
- **Built [P cause]:** TerrainEdits.HoldsClientCopy accepts a base that names the server's content (empty layer = 0, else
  the client's CRC of the classic-zlib layer). **Open:** what re-stamped 13 of the 42 cells (no overlapping stroke
  logged); whether heal re-sends are installed (0 of 11 matched); layer-2 cells keep a 0 layer-1 version (FUN_144020fa0
  skips the re-stamp) — base 0 on a non-empty layer is still refused; Windows hosts without zlib1.dll (LandmarkLocal) get
  only the empty rule (ship zlib1.dll?); one Response per ApplyDiffRequest (mixed heal + edit sends two). **Try next:**
  Frida on FUN_143fd4580 / FUN_144016150 in a test copy; a stored version = the client's CRC for non-empty layers.
- **STILL OPEN 2026-11-05 (client map):** The client map adds only auto labels. FUN_143fd4580 is CellBlocks vtable
  slot 23. The CompressBlockData re-stamp FUN_144049a00 has two callers, FUN_143fd4580 and FUN_144049d20; the second
  has no direct caller, so it is reached through a vtable or pointer. FUN_144020fa0 has no direct caller either.
  Static reading cannot show which local commit re-stamped the 13 unexplained cells, or whether heal re-sends are
  installed. Best other source: the runtime test already planned. Frida on FUN_143fd4580, FUN_144049d20 and
  FUN_144016150 in a patched test copy (re/hooks, never detached with a timeout), logging the cell id, layer and
  old/new version per commit during a heal and a Remove stroke.
- **Server change:** none now; after the runtime test, decide the layer-2 base-0 rule and ship zlib1.dll for Windows
  hosts
- **ADVANCED 2026-11-11 (client map, all waves):** New [P]: FUN_144049d20 converts old-format cell data and
  recompresses it through CompressBlockData FUN_144049a00. Nothing in Landmark64.exe 0.695 references it: no absolute
  pointer, no E8/E9 rel32 call or jump, no RIP-relative reference (byte scan of .text and data, 2026-11-11). It is
  dead legacy code and not one of the re-stamp paths. That leaves CellBlocks vtable slot 23 FUN_143fd4580 as the only
  re-stamp entry. New [P]: slot 23 is also called by CellBase FUN_143fdf070 ('ensure compressed stream slot'): when a
  layer's compressed slot is empty, it compresses the decompressed layer, which re-stamps the version, with no stroke
  involved. This is a likely cause for the 13 unexplained cells [I]. FUN_143fdf070 has no direct caller either
  (vtable). The layer release FUN_143fd4490 does not compress. FUN_144020fa0 sits in the VoxelCellBlockCacheImpl
  vtable at 0x1449a9438. Still open, and only a runtime test can answer it: which events call FUN_143fdf070 and slot
  23 on cells the server just installed, and whether heal re-sends are installed. Next: Frida in a patched test copy
  on FUN_143fd4580 and FUN_143fdf070 (plus FUN_144016150 / FUN_144020b50), logging cell id, layer and the +0x14
  version before and after, during a heal and a Remove stroke. Hooks go in re/hooks; never detach them with a timeout.
- **Server change:** Recommended regardless of the test result: stamp every layer the server writes itself (heal
  ClearCells, undo/redo WriteCells, Delete/Cut, paste) with ClientLayerCodec.Version(layer bytes) (0 for an empty
  layer) instead of the Version++ counter. Any client re-stamp of unchanged content then matches by construction. Ship
  zlib1.dll for Windows/LandmarkLocal hosts so the CRC can be computed there. The layer-2 base-0 rule is decided after
  the Frida run.
- **ADVANCED 2026-11-11 (client map, third pass):** New [P, byte scan of <0.695 install>/Landmark64.exe,
  this pass; scripts in <scratch>/leads3/9/vt.py, xr.py, dsm.py]. (1) The 11-11 'likely cause' is wrong.
  FUN_143fdf070 (CellBase 'ensure compressed stream slot') is referenced nowhere except .pdata: no absolute pointer in
  any vtable or data, no rel32 call, jump or RIP-relative reference in .text, and its RVA appears only at file offset
  0x5607df4 (.pdata). The 'called by' line in decomp_annotated_695 (FUN_144019fc0 / FUN_1440221b0 / FUN_14408d430) is
  a heuristic; the decomp text holds no call to it. It is dead code like FUN_144049d20. (2) CellBlocks slot 23
  FUN_143fd4580 sits only at vtable 0x1449a3ab8 +0xb8 and has no direct reference. Its only calls with the (this,
  layer, slot) shape anywhere in the decomp are both inside VoxelCellBlockCacheImpl vslot 3 FUN_144020fa0 (vtable
  0x1449a9420): site A, call FUN_143fdee70 at 0x144021352, a tail-jump thunk slot23(cell, N, N) that runs after layer
  4 is merged into layer N (FUN_143fd4b70 / FUN_143fd4310), return address 0x144021357; site B, call [rax+0xb8] at
  0x1440213d3 = slot23(cell, 4, N), return address 0x1440213d9. Other 3-argument +0xb8 calls are other classes
  (animation FUN_144132610, vehicle loader FUN_14301a820, physics, third-party). So every client re-stamp of a layer
  version goes through FUN_144020fa0, the geometry job that runs when a cell is (re)meshed. [I] Re-meshing a neighbour
  cell that a stroke's brush box or meshing margin touches would re-stamp it with no stroke logged for that cell id.
  That fits the 13 cells. Hook prologue bytes for a safe attach check: 0x143fd4580 4057 4883ec30 488bf9 83fa04;
  0x144020fa0 4055 5657 4154 4155 4156 4157; 0x144020b50 4c8bdc 4d894b20 4d894318; 0x144016150 488bc4 55 57 4154 4156
  4157. Which events run FUN_144020fa0 on cells the server just installed, and whether heal re-sends are installed,
  still needs the runtime test below. [needs: runtime-test] Test: Safe, read-only; dev server stays as it is (no
  restart). 1) If <workspace>/testcopy695 is missing, copy <0.695 install> there and patch the copy
  with re/tools/patch_testclient.py (never the real install). 2) bash re/dlogin.sh tester2 2 (TestPlayer2), on a build
  site TestPlayer2 may edit. 3) New script re/hooks/terrainver/hook_terrainver.js in the run_hook.py protocol (CFG plus
  the CFG_OVERRIDE marker, a 'stop' message that detaches). Only Interceptor.attach with reads: no replace, no writes,
  no calls into game code. Before attaching, compare each prologue with the bytes in this lead and skip any hook that
  differs. Hooks: (a) 0x143fd4580 onEnter: this = rcx (CellBlocks*), layer = edx, slot = r8d, retaddr =
  this.returnAddress (0x144021357 = site A, 0x1440213d9 = site B, anything else = new caller); read u32 at
  rcx+0x10+4*min(layer,3) and rcx+0x14; onLeave: read both again and the return value; log {t, cb, layer, slot, ra,
  before, after}. (b) 0x144020fa0 onEnter/onLeave: log rcx, rdx and a timestamp only, to bracket (a). (c) 0x144020b50
  (CellsUpdate install) onEnter: rdx = param_2, read u64 at [rdx] as the cell id, r8 = new CellBlocks* (param_3), r9 =
  old CellBlocks*; onLeave: read u32 at param_3+0x10..+0x1c; log {cell, cbNew, cbOld, versions}. This gives the
  CellBlocks-to-cell-id map. (d) 0x144016150 onEnter: log rcx, rdx, r8b, r9b to see whether a received cell is queued
  or flagged retry. Cap 20000 events. 4) Find the test copy pid (Get-Process Landmark64 whose Path contains
  testcopy695) and run python re/hooks/recipes/run_hook.py ../terrainver/hook_terrainver.js logs/terrainver.jsonl
  --pid <pid>. Leave the runner alone; never kill it or wrap it in a timeout. 5) The user, or the agent only if the
  user allows input: as TestPlayer2 do one Remove stroke across a cell border, wait 5 s, run a heal over it, wait 5 s,
  then do a second Remove whose brush box overlaps the first one's cells only at the edge. Note the times. 6) Stop:
  close the test client first (the runner ends by itself) or create logs/terrainver.jsonl.stop and wait for 'stopped'.
  Then delete the test copy (memory: test copies deleted after use). 7) Read server-data/worlds/dev/console.log for
  the same minutes. Closes the lead if: for every ApplyDiff refused as stale, the refused base equals an (a) 'after'
  value logged for that cell (through the (c) map), with ra 0x144021357 or 0x1440213d9 inside a (b) bracket, and no
  (a) event from another caller. Heal re-sends: an (c) event for each re-sent cell whose installed +0x14 equals the
  version the server sent closes 'installed'; no (c) event means it was dropped (then check (d) for the retry flag).
  Also record whether layer-2 cells ever get a site A/B event for layer 1, to decide the base-0 rule.
- **Server change:** As recommended 11-11, and now backed because all client re-stamps go through FUN_144020fa0 and
  give CompressBlockData's CRC: stamp every layer the server writes itself (heal ClearCells, undo/redo WriteCells,
  Delete/Cut, paste) with ClientLayerCodec.Version(layer bytes), 0 for an empty layer, instead of Version++. A re-mesh
  re-stamp of unchanged content then matches by construction. Ship zlib1.dll for Windows/LandmarkLocal hosts. Decide
  the layer-2 base-0 rule after the Frida run. Drop FUN_143fdf070 from the suspect list (dead code).
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L261.js, log re/hooks/leadtests/logs/L261.jsonl; TestPlayer2's own site 82 on 464, Remove brush
  7x7x7: five Remove clicks across the cell border between cells 20270AF0BD02701E and 20270B00BD02701E, five Heal
  clicks over them, then four Remove clicks shifted half a brush; server lines console.log 11:17:21-11:18:16 UTC). (1)
  Re-stamp source [P, runtime]: all 32 client re-stamps came from CellBlocks slot 23 at site B (slot23(cell, 4, N)),
  slot 1, ret 1, every one inside a VoxelCellBlockCacheImpl geometry job bracket (FUN_144020fa0 begin/end); none from
  any other caller. Jobs also re-stamped the stroke's neighbour cells 20270B00BC02701E / 20270AF0BC02701E (0 -> 0
  while their layer 1 was empty), so the 13 unexplained cells of the first report are re-meshed neighbours. (2) Heal
  re-sends ARE installed [P]: after each heal the server's CellsUpdate was installed by FUN_144020b50 with the
  server's version (309607422, 309607423, 309607424 for 20270B00BD02701E; 3853055344 / 3853055345 for
  20270AF0BD02701E; old = the client's own re-stamp). (3) The stale case, observed: after the last heal install
  (server version 0x12743C00, the server's Version++ counter) the client's next geometry job re-stamped the unchanged
  cell to its own CRC 0x7CA29D66, and the next Remove sent base 0x7CA29D66 while the server held 0x12743C00.
  TerrainEdits.HoldsClientCopy accepted it (the base is the client's CRC of the server's content); no edit in the run
  was refused (all 19 edit cells: base = server version or accepted by HoldsClientCopy). So a re-stamp after any
  server write changes the client's version to its CRC even when nothing changed [P]. (4) Base 0: layer-1-empty cells
  sent base 0 and the server held 0; base 0 on a non-empty layer never occurred, so the 'empty layer = 0' rule is
  enough and no extra base-0 rule is needed [P]. Side finding: Remove/Add outside the player's own site is refused
  ('tried to build in cell ... without permission', VoxelConstruction result 0x0E) even with FreeBuild on (FreeBuild
  is materials + client claim bypass only); and on 406 near (300, -300) the build brush did not appear at all (no edit
  possible), to check separately.
- **Server change:** Do the recommended change: stamp every layer the server writes itself (heal ClearCells, undo/redo
  WriteCells, Delete/Cut, paste, refusal re-sends) with ClientLayerCodec.Version(layer bytes) (0 for an empty layer)
  instead of the Version++ counter, so the client's later re-stamp of unchanged content equals the stored version by
  construction (today HoldsClientCopy has to accept it). Keep HoldsClientCopy as the fallback; ship zlib1.dll for
  Windows/LandmarkLocal hosts so the CRC can be computed. No layer-2 base-0 rule needed.

### L226. SendSelf +0x10 (u64) and +0x18 (string): what are they? (phaseE3-wire-a.md N1)
- **Need:** the meaning of the first u64 (model `Guid`) and the string (model `AccountName`). Live: +0x10 =
  0x2D4ADFB8 (≠ the character guid 0x4B561BAE72200691 at +0x30), +0x18 = "Freldam" (= the character's first name).
  Server: both u64 = Character.Id, string = Account.Username — so the client may show or use the login name where live
  had the character / display name.
- **Searched:** the SendSelf dispatcher (FUN_142d1ccf0 case 2: logs +0x30 and +0xa8 only); "Player GUID" (game
  +0x32500, not SendSelf); a scan of every function that loads the player (`… + 0xf18)` / DAT_145431a20) and then reads
  +0x10 / +0x18 / +0x20 of it (11 / 7 / 7 hits, e.g. FUN_142cbada0, FUN_143637f60, FUN_1435e5500 — the ones opened were
  other objects or the teardown); the Lua bindings GetName / GetPlayerName / SetChatLanguage (none read it);
  docs/sendself.md, docs/unknowns.md, OPEN-LEADS (no entry).
- **Try next:** a Frida read watch on player+0x10..+0x30 after login (who reads them), or Ghidra xrefs on
  `[reg+0x18]` inside ClientPcData's methods 0x142fc0000-0x142fe0000. If +0x18 turns out to be shown (chat name,
  social), send the character name as live did.
- **ADVANCED 2026-11-05 (client map):** +0x18 is the account name; +0x10 is still unread. - [P] SendSelf reader
  FUN_142c19bd0 writes player +0x10 (u64) and the string at +0x18. - FUN_142fd1bd0 (called from the reader) copies the
  string's text (player +0x20) to command processor +0x3dc8. - FUN_1433c2670 / FUN_1433c6a40 use it as the AccountName
  key of CommandHistory.txt entries. The install's CommandHistory.txt indeed shows AccountName="tester", our server's
  value. - So +0x18 is used only as a per-account command-history key; live's 'Freldam' was just its account or handle
  value there. - +0x10: no reader besides the packet reader, by a scan of functions touching player-only offsets (live
  0x2D4ADFB8 looks like a 32-bit station or account id [I]). - Next for +0x10: a Frida read watch on player+0x10 after
  login with the test client.
- **Server change:** none (the account name in +0x18 is a correct use). docs/sendself.md row 0x18 can say:
  'CommandHistory.txt AccountName key (FUN_142fd1bd0 -> FUN_1433c2670)'.
- **ADVANCED 2026-11-11 (client map, all waves):** +0x18 is settled [P]: FUN_142fd1bd0 copies it to the command
  processor (+0x3dc8) as the CommandHistory.txt AccountName key. +0x10 [P]: the SendSelf reader FUN_142c19bd0 (called
  with *(game+0xf18)) is still the only writer, and no reader was found: - the ClientPcData constructor FUN_142fc7460
  leaves param_1[2] alone; - none of the class's mapped methods (vf2/3/4, stat getters, GiveTime) read +0x10/+0x18; -
  no '...0xf18) + 0x10)' access exists anywhere in decomp_annotated_695. The live value 0x2D4ADFB8 appears in no
  capture except SendSelf.bin, so no other packet links it. [I] It is a 32-bit station or account id the client stores
  and never uses. Next: a Frida read watch on player+0x10 after login with the test client, to prove no runtime
  reader.
- **Server change:** none. docs/sendself.md: row 0x18 = 'CommandHistory.txt AccountName key (FUN_142fd1bd0 ->
  FUN_1433c2670)'; row 0x10 = 'stored, no client reader found'.
- **ADVANCED 2026-11-11 (client map, third pass):** +0x18 stays settled [P] from the earlier passes: FUN_142fd1bd0 ->
  command processor +0x3dc8 -> CommandHistory.txt AccountName key (FUN_1433c2670 / FUN_1433c6a40). New this pass for
  +0x10. Two independent static checks found no client reader. (1) Binary scan, independent of the decompiler: a
  capstone sweep over the whole .text of <0.695 install>\Landmark64.exe. It tracked every register loaded
  from the player global DAT_145431a20 (RIP-relative) or from [reg+0xf18], following register moves, and logged any
  memory access at +0x10/+0x14/+0x18/+0x20 within 12 instructions. Result: 0 hits. The control offsets +0x30 / +0xa8 /
  +0xf8 / +0xfc gave 57 hits with the same tracking, so the scan works. Script and output:
  <scratch>\leads3\3\bin226.py, bin226.out. (2) Decompiler call-graph scan: every function called with the player
  pointer as its first argument (272 direct callees from '*(..+0xf18)' / DAT_145431a20 call sites, plus functions
  those pass param_1 on to: 305 functions in all). Inside the player object, only the SendSelf reader FUN_142c19bd0
  (the writer) touches +0x10. The ctor FUN_142fc7460 and the dtor FUN_142fc8c40 only set the IString vtable at +0x18.
  The other hits are different objects; for example FUN_142efd870 is a PlayerInventoryFilter name setter, reached from
  the inventory-filter managers. Script: <scratch>\leads3\3\scan226.py. Limit of both scans: they cannot see a
  reader that gets the player pointer through a non-obvious copy, such as a stored back-pointer, a vtable call on
  another object, or a 16-byte movups copy. The known +0x18 reader FUN_142fd1bd0 is reached that way and was found
  only by the decompiler pass. So 'stored, never read' is [I] with strong static support. Only a runtime watch can
  prove it. [needs: runtime-test] Test: Test client TestPlayer2 only: copy <0.695 install> to a test copy,
  patch it as usual, log in with re/dlogin.sh tester2 2 against the dev server. The user's TestPlayer client and the
  server stay untouched. All Frida work is read-only on the TEST COPY process: 1) Before login, attach Frida to the
  test-copy Landmark64.exe and Interceptor.attach(ptr('0x142c19bd0') rebased to the module base). In onEnter, save
  args[0] as P (the player object). In onLeave, log P once. 2) Arm a data watch on P+0x10, size 8. On Frida >= 16.4:
  for each thread from Process.enumerateThreads(), call thread.setHardwareWatchpoint(0, P.add(0x10), 8, 'r'). On x86
  'r' means read or write. Add Process.setExceptionHandler(d => { if (d.type === 'single-step' || d.type ===
  'breakpoint') { log d.address, the containing function (DebugSymbol / module offset) and a
  Thread.backtrace(d.context, Backtracer.FUZZY) of 6 frames; return true; } return false; }). Ignore hits whose
  address is inside FUN_142c19bd0 (0x142c19bd0-0x142c1a8ff, the writer). If the installed Frida has no
  setHardwareWatchpoint, use MemoryAccessMonitor.enable({base: P.and(ptr('0xfffffffffffff000')), size: 4096},
  {onAccess: d => log(d.from, d.address)}) instead. It reports only the first access per page, so re-enable it after
  each hit and keep only accesses whose d.address equals P+0x10..P+0x17. 3) In game with the test client, for 3
  minutes: walk; open chat and type; open the character sheet, the social / friends window, the guild window (N) and
  the Escape menu; use /who if available. Then log out to character select (this runs the ClientPcData dtor
  FUN_142fc8c40). 4) Shut down cleanly: unset every watchpoint (thread.unsetHardwareWatchpoint(0)) or disable the
  MemoryAccessMonitor, call Interceptor.detachAll(), then detach the session. Never time out or kill the runner while
  hooks are attached (frida-detach-crash). Close the test client and delete the test copy; clean frida temp files.
  Closes the lead: no hit outside the writer, and at most the dtor -> +0x10 is stored and never read [P];
  docs/sendself.md row 0x10 = 'stored, never read by the 0.695 client'. Any other hit gives the reader's address: open
  it with fn.py, and if it shows the value (UI / chat), send live's 32-bit station or account id there.
- **Server change:** none. docs/sendself.md: row 0x18 = 'CommandHistory.txt AccountName key (FUN_142fd1bd0 ->
  FUN_1433c2670)'; row 0x10 = 'stored; no reader in a whole-.text binary scan or the decompiled player-method graph
  (2026-11-11); runtime watch pending'.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L226.js with a hardware data watchpoint on player +0x10 (8 bytes), log
  re/hooks/leadtests/logs/L226.jsonl). P from the player global 0x145431a20 (aligned, value10 = 2 = TestPlayer2's id as
  our SendSelf writes it); the watchpoint was armed on 148 threads at attach and on each later thread (151 in all, no
  armFail). Then 3 min of play with real input: walking (W/S/A/D), two chat lines, /who (answered in chat: 'TestPlayer2,
  Zone (406) Sleeping Ridge ... 1 players found'), inventory (I), guild (N), map (M), friends (K), Site Management
  (U), Goals Journal (J), Designs (L), Showcase (B), Game Finder, the Escape menu, a 5 m tpo, then Logout. Not one
  hit: no instruction read or wrote +0x10 outside the SendSelf writer [P, runtime]. The logout ended the process (the
  direct-connect harness cannot return to character select: 'Could not return to character select, not using login
  server', a normal shutdown, not a crash), so the destructor's own access was not seen; it is teardown either way. So
  SendSelf +0x10 is stored and never read by the 0.695 client in play.
- **Server change:** None needed. docs/sendself.md row 0x10: 'stored, never read by the 0.695 client (runtime
  watchpoint 2026-11-11, 3 min of play + logout)'. Keep sending the character id there (live sent a 32-bit
  station/account id, 0x2D4ADFB8, which no client code reads).

### L256. The Spire area's carrier and the 360 m ring (spire-claims.md)
- **Built [I which prop]:** GlobalAreas 3 (90 m sphere) on the Hub prop (1871). Live may have put it on the Portal
  Crystal (575, 1.7 m away), and area 27 (r 360 m, Prevent Spawning, the same requirement source) may be a second ring on
  another Spire prop (P1830's "suppress procedural props" over 360 m?). The Hub entity may have had profile 88
  (Requirements 17 "TargetIsHUB"). Sites placed over a Spire before the fix are not removed (live deleted them, P1828 /
  P1833); FreeBuild players see no client refusal (the server's one shows after placing).
- **Try next:** captures with Spire spawns; the readers of area 27; an in-game test with FreeBuild off.
- **STILL OPEN 2026-11-05 (client map):** The client map adds only confirmation. The area-property factory has
  ClientAreaClaimRestrictionBufferProperty (type 22; e.g. FUN_14319c7f0), but no AreaProperties row uses type 22, and
  the Hub area 3 and area 27 use types 17 / 18 / 21 / 36 / 37. Types 18, 36 and 37 have no client class (factory
  FUN_1431ae4f0) [P], so area 27 has no client-visible effect and its job (no-spawn ring) was the server's. Areas 3
  and 27 share requirement source 1/4 (GlobalAreas rows 3 and 27). Which prop carried area 3 (the Hub 1871 or the
  crystal 575, 1.7 m apart) is in no client file. Best next: S1, a runtime test on a patched test copy with FreeBuild
  off (the client's own refusal, 'Claims.InvalidClaimLocation'); 2016 videos around the Spire for the 360 m no-spawn
  ring (props or creatures missing out to ~360 m) and site refusals; the requirement-source meaning (L138).
- **Server change:** none now; after the S1 test, consider making area 27 a no-procedural-spawn ring around the Spire
  (behind a setting, default live) [I]
- **STILL OPEN 2026-11-11 (client map, all waves):** Nothing new in the client. No column reader names
  REQUIREMENT_SOURCE_TYPE/ID: GlobalAreas rows 3 and 27 are both '0^500^0^0^0^0^0^1^4' and are read by position
  (StaticAreaDefinitionManager FUN_143d2c880 / FUN_143d2fb80). The full summaries add no reader of area 27 and no
  client class for its property types (18/36/37). The carrier question has little practical effect: area 3 is a 90 m
  sphere around the carrier's pivot, and the Hub (1871) and Portal Crystal (575) are 1.7 m apart. The 2016 forum/wiki
  dumps only repeat the 'claimable spires bug' and /reportclaim notes (P1828/P1833) and say nothing about a 360 m
  ring. What remains is live server behaviour. Best single source: 2016 YouTube videos of arriving at an island Spire
  (<tools folder> yt-dlp/ffmpeg frames). Look at whether procedural props, trees, ore or creatures are missing out to about
  360 m from the Spire, or only out to about 90 m, and how close the nearest player build sites sit.
- **Server change:** none now. If the videos show the ring, make area 27 a no-procedural-spawn ring of 360 m around
  the Spire, behind a setting that defaults to live behaviour.
- **ADVANCED 2026-11-11 (client map, third pass):** NEW evidence on what the ring is for. (1) The launch patch notes,
  7 Jun 2016 (design/forum/patches/2016-06-07-57252-update-notes-7-june-2016.md:202), say mining nodes should once
  again be kept from appearing around the spires. (2) A developer hotfix of 6 Oct 2014
  (design/forum/patches/2014-10-06-48991-hotfix-notes-10-6-14.md:12-16) says the area around the spire suppresses
  procedural props, and no mining or harvesting is allowed there. (3) The client tables give the 'Prevent Spawning'
  property (type 18, INT1 1, FLOAT1 1.5) to BOTH Spire-family areas: area 3 (90 m sphere) and area 27 (360 m sphere).
  Both share requirement source 1/4 (GlobalAreas rows 3 and 27, '0^500^0^0^0^0^0^1^4';
  trace/0695/spire-claims.md:28-39). Taken together [P for the property, I for the radius], live's no-spawn ring
  around a Spire is 'Prevent Spawning' (mining nodes / procedural props): at least the 90 m area 3, and the 360 m area
  27 if its carrier is a Spire prop. (4) A server gap found this pass: OreVeins.NoVeins only keeps veins out of the
  Spire PLATFORM box (Spire.cs:205 and :788 Spire.Touches; EnvHub.cs:287; OreVeins.cs:103-106 cites P5797), not out of
  the 90 m or 360 m spheres. Videos searched (2016 era, frames read): UTSh9zXjOJk (2016-06-07): at 0:05-0:15 a portal
  crystal stands on open grass with no trees or ore in view, but no Spire and nothing to measure. 2rVLAtCAa2E and
  zSZst8c90Pg (2016-06-05): own build sites. mRL8wKF36u4 (2016-03-25): new-player intro on a build site. None shows a
  Spire from a distance where 90 m and 360 m could be told apart. Still open: (a) the carrier of area 3 (Hub 1871 vs
  Portal Crystal 575, 1.7 m apart). No client file names it; the practical effect is about 1.7 m. (b) The client's own
  site refusal near the Spire with FreeBuild off (S1). [needs: runtime-test] Test: Dev server. Make a fresh patched
  test copy from <0.695 install> and log in TestPlayer2 with re/dlogin.sh tester2 2. Turn FreeBuild off for
  that account or the world, and say so, because the dev world restarts if a setting needs it. Using the harness's Lua
  rpc only (no real mouse or keyboard), stand TestPlayer2 at 50 m, 85 m, 95 m and 370 m from the home Spire's Hub prop
  (1871) and start a build-site flag placement at each spot. Record from the client's chat log and Lua events whether
  the client refuses by itself with 'Claims.InvalidClaimLocation' before any place request reaches the server. Attach
  a read-only Frida hook to the TEST COPY's claim-exclusion check FUN_1436de260 and log its result and the area id it
  matched. Keep the runner alive until the client exits. The test closes S1 if the client refuses inside ~90 m and
  allows it outside: that is area 3, and it confirms area 27 has no client effect. The distance where refusal starts,
  90 m measured from 1871 or from 575, also shows the carrier within the 1.7 m. Close the client and delete the test
  copy afterwards.
- **Server change:** Extend the Spire's 'Prevent Spawning' to match live. Keep ore veins / mining nodes, and any
  server-spawned procedural props or harvest nodes, out of area 3's 90 m sphere around the Spire carrier (client data
  [P] plus patch note 2016-06-07), not just out of the platform box (Spire.Touches → OreVeins.NoVeins). Also add area
  27's 360 m sphere as the default-on live ring, behind a setting (for example SpirePreventSpawningRadius = 360, can
  be set to 90 or 0) [I for 360]. Server-only: types 18/36/37 have no client class.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (S1; test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L256.js, log re/hooks/leadtests/logs/L256.jsonl; FreeBuild off on the dev world for the test,
  start bypass287 0, then restored to true). After @TestPlayer2 spire the client built exactly one exclusion zone from the
  Spire: a sphere of r 90 whose test centre is (0.07, 1032.84, -0.08) local, i.e. the Hub pivot our server spawns with
  StaticAreaId 3. No 360 m zone exists in the client (every spire visit logged the same single r 90 zone), so area 27
  has no client effect [P]. The client's own preview test (from: preview) refused the build-site box with ret 3 (zhit
  ret 1 on that zone) for every box whose nearest x/z point was within 82.9 m of the centre and allowed it (ret 0) for
  every box from 93.3 m out (98 distinct boxes, boxes 210 x 180 x 210 m, swept with the mouse in placement view; the
  box y span always contained the centre height). That is the 90 m sphere measured from the box's nearest point, so a
  site centre is refused while it is within about 195 m along an axis, as trace/0695/spire-claims.md section 0 says.
  Side finding: Command 0x4D with result 0x0A (ResultMaxOwned) is shown as the claim error 'You have reached your
  maximum number of Build Sites ...' and placement does not start; TestPlayer2 was at 10 sites, so site 81 was expired for
  the test. The carrier (Hub 1871 vs Portal Crystal 575, 1.7 m apart) cannot be told by the client: the zone centre is
  whatever prop our server gives area 3; the practical difference is 1.7 m, so the Hub stays.
- **Server change:** None for the exclusion: the server's own check already matches the client (90 m sphere from the
  area-3 prop). Optional later (behind a setting, default live): Prevent Spawning of mining nodes / procedural props
  inside the 90 m area 3 sphere (and 360 m area 27, server-only) instead of only the Spire platform box
  (OreVeins.NoVeins).

### L203. Why a stance sent inside the 1.1 s put-away window never shows (phaseE2-combat.md N1, from L201)
- **Need:** stance rows (223, 224, 246, 248, 480, 844) have no request message, only Stance_Index (a lasting
  variable), yet a stance sent 0.8-1.1 s after EquipmentUnset never showed, even after StandPoses was back in
  Idle_Stand_2 (emotes-client.md §4). Either the client resets runtime variables when the attachments change (the
  actor's AnimationEnumerations re-applied after the unequip), or the Stances state machine (node 14236) needs an entry
  transition that only fires on a change.
- **Searched:** StandPoses / WeaponSwitchCombo (decoded), FUN_143d95d40 (variables are set, then the message),
  AnimationSelection rows.
- **Try next:** `re/out/pe2_combat/sm.py <mrn> 14236` (and the StanceSwitch children) for their conditions; the
  attachment path after vtable +0x498 for a call that re-applies enumerated runtime variables; a Frida read of the
  network's Stance_Index control parameter 1.0 s after an unset with a kneel sent at 0.9 s (low priority: the setting is
  off by default).
- **ADVANCED 2026-11-05 (client map):** [P] An equipment change does not swap the animation network. The only swap,
  FUN_142eb8990, is called only from the mount-ready handler FUN_142eac160, so runtime variables are not reset by a
  network swap on unequip. [P] FUN_143d95d40 (AnimationSelection PlayAnim) first asks the target anim interface
  (vtable +0x10). If that returns false, the whole selection is dropped: no variables, no message. So a stance can be
  lost while the actor is not ready. [I] In re/out/anim/PlayerAnimationNetwork64.mrn the Stances state machine is
  nested inside StandPoses|Idle_Stand_2|Stand|Idle (nodes 10170+). Re-entering Idle after WeaponSwitchCombo would
  restart it at its default child. sm.py cannot decode that copy (10128 / 14236 are not state machines there), so it
  may be the 0.589 file. Still missing: the transition conditions of the Stances default state in the 0.695 mrn, and a
  runtime read of what vtable +0x10 returns. Next: extract the 0.695 mrn (Assets_153.pack) and run sm.py on the
  Stances state machine, then a Frida read of Stance_Index about 1 s after an unset (low priority).
- **Server change:** none (setting off by default; keep the 1.5 s lead)
- **ADVANCED 2026-11-11 (client map, all waves):** New [P], from the 0.695 PlayerAnimationNetwork64.mrn
  (Assets_153.pack, decoded read-only): - The Stances state machine 14236 is reached by this path: StandPoses ->
  Idle_Stand_2 10129 (a switch on WeaponIdle) -> Stand SM 10130 -> state 10131 -> state Stand|Idle|Stances 10222
  (entered while State_Building_Translate < 0.5) -> PassThrough1 10132 (on State_Flung) -> Stances 14236. - Stances
  has two states, Stance 14257 and StanceSwitch 14524. Both are identical switches on Stance_Index: 0 = Switch1 (0
  Stand, 1 Kneel, 2 Placeholder, 3 Dance, 4 Sit_Chair, 5 Laydown, 6 PlayDead, 7 AFK_States), 101-104 = Drunk / Skip /
  Skip1 / Sneak. - All four transitions between them (14752-14755, 0.5 s) need OnMessage 62, which is 'Stance_End' in
  the message list. That index fits 61 Emote, 75 WeaponEnd and 90 WeaponEquipped. - No AnimationSelection row sends
  that message: rows 223/224/246/248/480/844 have an empty MESSAGE and set only Stance_Index. - [I] Each stance
  switch's type-0x39 attribute is 0; the walk-style switch 4045 has 1. So stance switches probably pick their child
  only when they start up, and a new Stance_Index shows only when Stances (re)starts. - Why that restart does not
  happen at 1.1 s is still open. - sm.py's fixed +0xd0 base only fits StandPoses. The real base is the child-count
  marker (N<<16, then cdcdcdcd) minus 0x10, searched from the 4-aligned end of the child-id list. Next: a Frida read
  of Stance_Index and the active state of 10130 / 10131 / 14236 about 1.2 s after an unset, with a kneel sent at 0.9
  s.
- **Server change:** none (setting off by default; keep the 1.5 s lead). Optional: fix sm.py's SM base offset as
  described.
- **ADVANCED 2026-11-11 (client map, third pass):** New, proven from the code: (1) The interface that FUN_143d95d40
  talks to is Animation::MorphemeSelect (constructor FUN_142dfb800). Its methods: - +0x10 is FUN_142dfbed0. It only
  checks that the network pointer is non-null. - +0x18 is FUN_143d97000 (sets one variable through the network's
  vtable +0x98). - +0x20 is FUN_143d96fe0 (sends the message through the network's vtable +0x88; only called when
  MESSAGE is non-empty). - +0x28 is FUN_143d96fd0, an empty function. So STOPS_CURRENT_SELECTION (1 on every stance
  row) does nothing. This means a stance that returned true in the 1.1 s window really did set Stance_Index in the
  network. The 11-05 idea that it was 'lost while the actor is not ready' only applies when the actor has no network
  at all. (2) Nothing in the 0.695 exe or data ever sends the network message 'Stance_End' (62). The string exists
  only in the mrn (re/out/anim/strings.txt:22610). It is not in re/decomp_annotated_695 or any gameData695 table. The
  stance rows 223/224/246/248/480/844 (and 249-251, 351, 478) all have an empty MESSAGE. So the four
  Stance<->StanceSwitch transitions (14752-14755) can never fire on 0.695. (3) Therefore whether a stance shows
  depends only on how the Stance_Index switch is evaluated inside the network, or on something later overwriting
  Stance_Index. These two readings conflict: - If the switch picks its child only when it starts (the 11-11 reading of
  attribute 0x39 = 0), a stance from plain idle could never show either. - If it is evaluated every frame, a
  Stance_Index set at 0.9 s would show as soon as Stances is active again, whatever time it was sent. Only a run can
  tell which is true, and whether something rewrites Stance_Index, or the network after WeaponSwitchCombo returns to a
  Stand path that bypasses Stand|Idle|Stances 10222 (entered only while State_Building_Translate < 0.5). The Morpheme
  switch-node update function is not named in the annotated decomp (part_0178 summaries), so its evaluate-mode field
  could not be confirmed statically. [needs: runtime-test] Test: Use a fresh copy of <0.695 install> as the
  test copy and patch it as usual. Log in TestPlayer2 with re/dlogin.sh tester2 2 on the dev server. Attach read-only
  Frida to the TEST COPY's Landmark64.exe only; no writes, no Interceptor.replace. Hooks (base-relative to
  0x140000000): - FUN_143d97000 (MorphemeSelect vt+0x18, set variable). onEnter: log thisptr, the network pointer at
  this+0x18, the variable record pointer (arg2), the variable name string if readable (follow FUN_143d95d40's
  'variable' log path: name at record+0x10 per the +0x18 call), and the value. - FUN_143d96fe0 (vt+0x20, message). Log
  the message name (arg4). - FUN_143d95d40. Log the selection id (arg3) and the return value. Filter to the local
  player's network (the first network seen after /kneel). Timestamp with Date.now(). Steps: A. Tool not held. Type
  /kneel. Note whether the kneel shows, and that only Stance_Index=1 is logged with no message. If it shows, the
  stance switch reacts to a plain variable change, which disproves 'pick only at start'. B. Type /stand (Stance_Index
  0). C. Equip the Adventurer's pick from the hotbar and wait 3 s. Unequip it. Send /kneel about 0.9 s after the unset
  (the EmoteHolster path with the setting turned on, or a scripted chat send). Keep logging for 3 s. Check for any
  later write of Stance_Index, or of BreatheSpeed or WeaponIdle, after the kneel. D. At about 3 s after the unset,
  send /kneel again (Stance_Index 1 again) and note whether it shows. What each result means: - A shows, C does not, D
  shows: the switch is only re-read on some event that C missed. Look at what D's network does differently. - D does
  not show: Stances is not active after the weapon switch. The network sits in a Stand state outside 10222. - C shows
  a later Stance_Index overwrite: name the writer from its return address. Detach Frida cleanly before closing the
  client (never kill the runner with hooks attached; see the frida-detach-crash note). Close the client after the test
  and delete the test copy.
- **Server change:** none (the setting is off by default; keep the 1.5 s PutAwayLead). Optional: fix sm.py's
  state-machine base offset as described on 11-11.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L203.js, log re/hooks/leadtests/logs/L203.jsonl). Step A, hands empty, plain idle: /kneel (via
  Ui.ProcessChatCommand) played selection 224 (ok 1) on the local network and set Stance_Index to 1 (prev 0), with no
  message - yet TestPlayer2 kept standing on screen, checked at 1.5 s, 3.5 s, 7.5 s and about 10 s after, in third person.
  So a stance sent from plain idle does not show on this client at all: the switch is read only when the Stances part
  of the network starts ('pick only at start'), which makes the put-away-window question (steps C / D) moot. [P for
  the writes and the selection; the 'does not show' is the operator's observation.]
- **Server change:** Before a stance emote (kneel, sit, ...), make the client restart its Stances state: send an idle
  / neutral selection first (e.g. the /stand selection 223) and then the stance, or whatever live sent (check the
  emote packet order in EmoteHolster / Emotes against a capture). Re-test /kneel from idle after the change.

### L195. Why very deep cavern arrivals get no collision (cavefall 2026-10-18)
- **2026-10-26 (pe2-building, phaseE2-building.md L195):** FUN_143324910 releases physics as soon as the player's own cell has voxel data and the player's voxel is air. It never checks the floor cell or a collision mesh, and the view is not limited in height (FUN_143f9ad40, FUN_142b1ced0). So the fall is collision built too late (or never) for the floor. Why that depends on ~1,600 m below the ground is not found yet (cell classification FUN_143fe72f0 / FUN_143fe98f0; cave tiles have only 4-5 LODs). Runtime capture plan in the report; the depth filter and fall guard stay.
- **Need:** the client-side reason a player arriving >~1,600 m below the ground (graveyard 38 on 406: 2,028 m below a
  1,423 m mountain) falls through, although the plinth cell is stored and the client holds physics until the player's
  cell and the one above are loaded (FUN_143324910). Fix in place is a depth filter + fall guard (ours).
- **Try next:** Frida on the cell request / collision build for a deep arrival (LOD / streaming depth limit in the
  client's VoxelFarm view distance), client logs VoxelFarm.log / CellRequests during such a trip.
- **ADVANCED 2026-11-05 (client map):** New [P]: FUN_143fe72f0 builds, for every column, the list of 'surface' cell
  ranges from the shipped CellSurfaceCache (.csc), using FUN_14407bb20, which logs 'GetTerrainSurfaceCellsForColumn
  Failed for Level:%d, X:%d, Z:%d' to VoxelFarm.log. It also stores each column's lowest band cell minus 1 in a u16
  grid (+0x22). So which cells the client treats as surface comes from the .csc band, not the server. Hypothesis [I]:
  an arrival below the column's .csc band (low <= 255 cells over origin y; count <= 63) never gets a surface mesh or
  collision, which would explain why it depends on depth. Still missing: the reader of that bottom grid / band, and a
  check of graveyard 38's arrival y against the 406 .csc band for its column.
- **Server change:** none yet. Offline check first: tools/terrain/csc.py, compare graveyard 38's cell y with the
  column's y+low...y+low+count. If it lies below, make the depth filter 'arrival must be inside the column's .csc
  band' instead of a fixed ~1,600 m.
- **ADVANCED 2026-11-11 (client map, all waves):** I ran the offline check, and it rules out the first pass's
  surface-cache idea. csc.py info 406 gives a band origin of y=170 cells, which is local 720 m (the continent's lowest
  surface cell); low runs 0..62 and count 0..7. Graveyard 24 (arrival y 436.2, stands) and graveyard 38 (y -603.8,
  falls) are both below that origin. So 'below the .csc band' cannot be why one stands and the other falls (arrival y
  from CavernArrivalTests.cs in wt-cavefall). [P] The cache query FUN_143fe6d60 returns 2 (unknown) for any cell
  outside the cached x/y/z box, and 0 only when the LOD is not cached. The column range reader FUN_143fe6fc0 /
  FUN_143fe7140 behaves the same way. Both caverns therefore get the same 'unknown' class. I also tested 2,048 m
  (level 9) cell alignment as a cause. It fails: passes at 1,419 m deep and landings at y -640 fall in the same
  level-9 cell as the falls. Still missing: what really decides the floor cell's contour / collision. Best next
  source: the runtime capture already written in phaseE2-building.md (graveyard 24 against graveyard 38 with the
  TestPlayer2 test client). Hook FUN_143324910, FUN_143fe98f0 / FUN_143fa63a0 for the floor cell, and FUN_142ae8610
  contour generate, and save VoxelFarm.log for both trips.
- **Server change:** none. Keep the fixed ~1,600 m depth filter and CavernArrivalRescue. Do NOT switch to the 'inside
  the column's .csc band' rule the first pass suggested: on 406 every cavern lies below the band, including graveyards
  that work.
- **ADVANCED 2026-11-11 (client map, third pass):** NEW this pass (all offline; scripts in <scratch>\leads3\8\gy.py
  and cav.py, built on LandmarkEmu/tools/terrain/csc.py): (1) [P] What the class values mean, now confirmed in code.
  FUN_143fe6e50 unpacks a cell id as LOD in bits 60-63, x in bits 36-59, y in bits 24-35 (12 bits) and z in bits 0-23.
  csc LOD 0 is level 2 (16 m cells), so a level-0 cell is 4 m. The arrivals are at global y 1,100-1,400 m, which is
  level-0 cell 275-350, so the y field cannot overflow. That cause is ruled out. FUN_143fe72f0 writes 2 bits per cell:
  3 when the cell is below the column's surface band, 1 inside the band, 2 above it. FUN_143fe6d60 returns 2 outside
  the cached box and 0 below level 2. FUN_143fea200 treats a terrain class below 2 as 'needs generation'.
  FUN_143ffccb0 and FUN_143f95840 combine the two tests: (cave class from FUN_143fe98f0 == 1) OR (terrain class < 2).
  So levels 0-1 always pass. From level 2 up, a cell passes only if it holds terrain surface or cave surface. (2) [P
  data] I computed, for every 406 cavern (520 pieces of tile 104) and all 81 graveyards, the lowest level at which the
  arrival cell is a terrain-surface cell. The split follows absolute height, not depth. All 243 caverns at local y >=
  ~0 first become surface at csc LOD 6 (level 8, 1,024 m cells). All 276 caverns below that first become surface only
  at LOD 8 (level 10). The boundary is global y 2,048 m, which is local +48. Graveyard 24 (origin y 457.6, stands) is
  LOD 6 and graveyard 38 (y -582.4, falls) is LOD 8. But the caverns MODLOG 2026-10-14 says were checked and worked
  down to -640 (y -639.6, x 1088-1408, z -3080..-2760) are also LOD 8, the same signature as graveyard 38. So the
  terrain surface cache cannot be what separates standing from falling, at any level. This matches the 11-11 note and
  extends it to every level from 2 to 10. (3) A side result: the 'worked at most 1,419 m' figure
  (docs/gameplay.md:182) is exactly the deepest of the y >= 0 caverns. The depth threshold may partly reflect which
  caverns were tried, not a client limit. Note that the -640 caverns that worked were 1,590-1,780 m down. Still
  missing: the client-side difference between the -640 cavern trips (tile 104, 5 LODs, worked) and graveyard 38 (tile
  111 Graveyard01, 4 LODs, fell). Only the cave-classification half (FUN_143fe98f0 / FUN_143fa63a0 on the cave grids)
  or the contour/collision stage can explain it, and both need runtime values. [needs: runtime-test] Test: Dev server
  (one dev server, client-0.695). Copy <0.695 install> to a fresh test copy, patch it as usual and log in
  TestPlayer2 with re/dlogin.sh tester2 2. Leave CavernArrivalRescue on so a fall is re-zoned. Attach Frida read-only to
  the TEST COPY's process only, and keep the runner alive with hooks attached until the client has exited normally
  (never time out or kill it). Hooks, logging only: (a) FUN_143324910: the return value per call, plus the frame where
  it first returns 1. (b) FUN_143ffccb0 and FUN_143f95840: the argument cell id unpacked as in FUN_143fe6e50 (lod =
  id>>60, x = bits 36-59, y = bits 24-35, z = bits 0-23) and the bool result. Filter to cells whose x/z cover the
  arrival column, at levels 0-10. (c) FUN_143fe98f0: its int result for the same cells. FUN_143fe6d60: its result
  (lod, x, y, z → 0/1/2/3). (d) FUN_142ae8610 (contour generate): the cell ids near the arrival and a timestamp. (e)
  FUN_14314bf50 (VoxelCollisionMesh constructor) and FUN_143150150 (build): count and time. Make three Underground
  Adventure trips with the dev command that forces the target: 1) graveyard 24 on 406 (stands); 2) a -640 cavern on
  406 (the tile-104 piece near local x 1088, z -2952; it worked on 10-14); 3) graveyard 38 on 406 (falls). Save
  VoxelFarm.log and ClientSceneProcessing.log from the test copy after each trip. The lead closes at the first
  level/cell on the path from level 10 down to the floor's level-0 cell where (b) is true in trips 1-2 and false in
  trip 3, or, if (b) agrees, when (d)/(e) never produce the floor cell's contour/collision in trip 3. Close the test
  client after the run and delete the test copy.
- **Server change:** none. Keep the fixed ~1,600 m depth filter, the y >= -650 filter and CavernArrivalRescue. Do not
  add a 'local y >= 0' rule: the -640 caverns that worked show the terrain class alone does not decide this.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L195.js, log re/hooks/leadtests/logs/L195.jsonl + L195_t*_*.log; three 'tp ... nosnap' arrivals
  on 406 with god on). Results swapped against the earlier runs: gy24 stood, c640 FELL 86 m (-639.6 -> -725.9), gy38
  stood. The generation gate decides it [P]: on both standing arrivals the floor cells (level 2, 0.2 / 6 m under) had
  cave class 1 (FUN_143fe6d60), surface class 2, the generation test returned 1 and contour built geometry (gy38 just
  57 ms before physics was released). On the falling c640 arrival the floor cells had cave class 2, no surface class,
  the generation test was never asked and contour ran 3 ms with no geometry, so there was no floor when physics let
  go. Since c640 stood on 2026-10-14 and gy38 fell before, the class a floor cell gets is not fixed per place: most
  likely it depends on whether the cave tile data was loaded when the cell was first classified [I].
- **Server change:** Keep CavernArrivalRescue. For arrivals, hold the player (or delay releasing streams / the loading
  screen) until the client reports the arrival cell's floor, or re-zone again on a fall, until the cave-class timing
  is understood (new lead: what makes FUN_143fe6d60 return 2 for a cavern floor cell - load order of the .cpa / cave
  tile data).

- **CORRECTION 2026-11-11 (L273):** The 'c640 fell' reading of the 11-11 run is wrong. The tp point (piece origin + 10 m,
  Caves.ArrivalOffset) is in mid-air of a 150 m cavern (client class 2 = wholly cave air, static .cpa data); the player
  dropped 85 m onto the real floor (class-1 cell, = Caves.FloorOf) and stood there. Real trips use FloorOf and land on
  class-1 cells (520/520 caverns on 406). The gy38 10-18 fall stays unexplained by the class (its arrival is class 1);
  see L274 (assets not yet installed on a cross-landscape arrival).
### L205. What makes the floor of a cavern far below the ground late or missing on the client (phaseE2-building.md NL-1, from L195)
- **Need:** which client step leaves the floor cell without collision when the arrival is more than ~1,600 m below the
  ground (classification, generation queue or contour).
- **Searched:** as in L195 above.
- **Try next:** the runtime capture in L195. Then the code path that turns the classes from FUN_143fe98f0 /
  FUN_143fa63a0 into generation jobs (the callers of FUN_143fea1d0: FUN_143f90130, FUN_143f95700, FUN_143ff9460,
  FUN_143ffcaf0…).
- **ADVANCED 2026-11-05 (client map):** New [P]: the cell classifier FUN_143fe98f0 combines one class per layer from
  FUN_143fa63a0 (layer +0xe8). That lookup is a per-LOD table of 0x48-byte boxes (LOD index = arg - 2) holding 2 bits
  per cell. It returns 0 for any cell outside the LOD's min/max box (+0x00..+0x18) or past the bit count (+0x40). The
  classifier result is 1 if any layer says 1, or if layers disagree (2 vs 3) or the guid is in the forced set at
  +0x28; otherwise it is the agreed 2 / 3, or 0 if no layer covers the cell. [I]: a floor cell >~1,600 m down may fall
  outside every layer's box at the LOD it is asked at, get class 0 and never queue a mesh job, so there is no
  collision. Still missing: who fills the box tables (likely the cave layer from the .cpa LayerInfo / tile ranges, cf.
  L47) and what Y range they cover. Next: read the writer of the 0x48-byte entries, then compare the boxes with
  graveyard 38 on 406 (2,028 m down). Or run the L195 Frida capture, logging FUN_143fa63a0's arguments and return
  value for the floor cell.
- **Server change:** none yet; keep the depth filter and fall guard. If the box range is confirmed, keep arrivals
  inside the cave layer's Y range rather than a fixed depth.
- **ADVANCED 2026-11-11 (client map, all waves):** The 0x48-byte boxes are
  CavePlacementAsset::CaveCellClassifications::Lod entries, and they come from the .cpa file itself [P]: - v>=13:
  FUN_143fa40b0 -> FUN_143fa3a50 reads, per LOD, an int4 min and int4 max, three class counts, then a bitset (u32 bit
  count + bytes, MSB first, 2 bits per cell, dims = max-min+1). v<=12: FUN_143fa67b0 rebuilds them from three cell-id
  lists. - Parsed for 406 (it ends exactly at end of file; header counts match): Underground has LODs only for levels
  2-6, with level-2 y cells 62-165 covering every piece; Surface has levels 2-5. - Every one of the 81 graveyards (38
  included) is class 1 or 2 at levels 2-5, at its origin and 4-8 m below. So the 'floor outside the box' guess is
  wrong; classification does not explain the depth effect. - [P] FUN_143ffccb0 (VoxelFarmCore vslot): a cell needs
  generation if its cave class is 1 or the surface cache flags it. Cave class is 0 at levels 7-10 for every cave. -
  [I] So a coarse cell wholly below the .csc band is never generated, which points back to the L195 .csc-band idea.
  Next: compare graveyard columns' .csc band (LandmarkEmu/tools/terrain/csc.py) with arrival depth over all 81, then
  the L195 Frida capture.
- **Server change:** none; keep the depth filter and fall guard. Do not switch to a cave-layer Y-range rule (it covers
  every graveyard). Optional: retest graveyard 38 after L268 (MaxLevel 10).
- **ADVANCED 2026-11-11 (client map, third pass):** This pass ran two new offline checks over all 81 graveyards on
  406. Neither explains the depth effect, so the cause is left to the client's runtime generation / contour stage.
  Script: <scratch>\leads3\4\gy.py. Inputs: ContinentCavePlacements[406]_Underground.cpa records (byte@32 set,
  byte@38 = 3), the bake TerrainHeights406.bin, ContinentSurfaceCache406.csc at all 9 LODs, and the classification
  bitsets of both .cpa files. The bitsets were parsed at Underground offset 468766 (5 LODs) and Surface offset 102365
  (4 LODs); both end exactly at EOF. Index = ((dimX*(z-minz) + (x-minx))*dimY + (y-miny))*2, read MSB-first, as in
  FUN_143fa63a0. (1) The .csc band at every coarse level: every arrival, deep or shallow, lies below its column's band
  at levels 2-7 and inside it at level 10. At levels 8-9 the working depths (1,024-1,419 m, e.g. gy35 at 1,107 m) show
  the same 'below by 1' as the falling gy37 (arrival y -671.6, 1,896 m deep; this matches the 10-14 fall at y -673.4).
  Only gy38 is below by 2 at level 8. So the band does not split stands from falls at any level. (2) Combined cave
  class at the plinth-top cell and +-6 m: the Underground class is 1 for all 81 at level 2 (gy38 included); the
  Surface layer is 0 there. Classes at levels 3-6 are 1/1/1 and then 0 or 1 at level 6, with no relation to depth.
  FUN_143ffccb0 (needs generation = FUN_143fea1d0 class 1, or the surface-cache test FUN_143fea200 < 2) therefore
  returns true for every graveyard's floor cell. Other sources checked: client Logs (VoxelFarm.log only has
  LoadSettings lines and no 406 cave-trip trace survives; the 10-18 test copies were deleted); dev console logs (they
  start 10-31, so no cave trips are in them). 2016 videos cannot show client-internal generation of server-stamped
  cells. Cross-link: L228 (below) shows that cells outside the .csc band and not cave class 1 are not re-contoured
  within 3 s. Here the floor cell is class 1, so that gate is passed. What is left is the contour-scheduling order or
  time for a level-2 cell about 2 km under a mountain, which only a runtime capture can show. [needs: runtime-test]
  Test: 1) Copy <0.695 install> to a fresh test folder (never the user's install), patch the copy as
  re/dlogin.sh expects, and log in as TestPlayer2 with: re/dlogin.sh tester2 2, on the dev server. This only reads the dev
  world; the fall guard CavernArrivalRescue stays on. 2) Before the trip, attach a read-only Frida script to the TEST
  COPY's Landmark64.exe. Use Interceptor.attach only, with no memory writes: a) FUN_143324910: log the return value
  per frame, plus the player's cell id for the first frame that returns 1; b) FUN_143ffccb0: log arg2's cell id (u64
  at *arg2) and the bool return, filtered to level-2 cell ids within 2 cells of the arrival column; c) FUN_143fe98f0
  and FUN_143fe6e50: log the cell id and return value for the same filter; d) FUN_142ae8610 (ContourThread
  'Contour--generate'): log the cell id of each job near the arrival, with a timestamp, plus whether FUN_142ac66f0
  returned 0; e) FUN_142af5110: log the floor cell's result. 3) Make two Underground Adventure trips on 406 to fixed
  targets, using the dev command that forces a graveyard (the one the depth sweep used): graveyard 24 (arrival y
  435.6, 747 m deep, stands) and graveyard 38 (y -604.4, 2,009-2,028 m deep, falls). Wait 60 s at each. 4) Remove the
  hooks with Interceptor.detachAll() and let the script exit on its own. Never kill or time out the Frida runner while
  hooks are attached. Then close the client normally, copy VoxelFarm.log and ClientSceneProcessing.log from the copy's
  Logs, and delete the test copy. What closes the lead: compare the floor cell (the level-2 cell 0.2-6 m under the
  arrival) between the two trips. - If FUN_143ffccb0 is false at gy38 only, the cause is the generation gate. - If it
  is true at both but FUN_142ae8610 never takes the gy38 floor cell before the drop (or only after the fall starts),
  the cause is contour scheduling or priority. Then log the queue position. - If the cell is contoured before the drop
  with geometry, the cause is the physics mesh build.
- **Server change:** none; keep the 1,600 m depth filter and CavernArrivalRescue. Do not switch to a .csc-band or
  cave-class rule: this pass found both identical for graveyards that stand and ones that fall.
- **CLOSED 2026-11-11 (runtime test):** Answered by the same run as L195 (2026-11-11): the cause is the generation
  gate, not contour scheduling or the physics mesh. On the falling arrival (c640 this time) the floor cell's cave
  class was 2, the generation test (FUN_143ffccb0 path) never ran and no geometry was built; on the standing arrivals
  (gy24, gy38) class 1, generation 1 and geometry before or shortly after physics release. Which arrival falls changes
  between runs, so the class depends on timing (cave data load) [I].
- **Server change:** See L195.

- **CORRECTION 2026-11-11 (L273):** The 'c640 fell' reading of the 11-11 run is wrong. The tp point (piece origin + 10 m,
  Caves.ArrivalOffset) is in mid-air of a 150 m cavern (client class 2 = wholly cave air, static .cpa data); the player
  dropped 85 m onto the real floor (class-1 cell, = Caves.FloorOf) and stood there. Real trips use FloorOf and land on
  class-1 cells (520/520 caverns on 406). The gy38 10-18 fall stays unexplained by the class (its arrival is class 1);
  see L274 (assets not yet installed on a cross-landscape arrival).
### L208. The dead player's own death pose (state bit 7 on the local entity) (phaseE2-social.md N1, from L196)
- **Need:** whether the 0.695 client survives UpdateCharacterStateDelta {set bit 7} on its **own** entity (live must
  have set it: the local network's State_Dead comes from the same bit, and ReadyToRevive is ignored unless the dead
  entity passes IsKnockedOut — trace/systems/abilities-combat.md); today the dead player stands on their own screen.
- **Searched:** the 0.589 test (2026-10-14) crashed at 0x142e13533 in 0.589 FUN_142e130e0 — the block gated by state
  bit 40 / +0x1461 & 0x40 and +0x947 (0.695 FUN_142eb1950 ≈ lines 584-605, the distance test against the local
  player) — so the crash may come from that test's mask, not bit 7 [I]; the 0.695 local transition in FUN_142eb6a10
  (+0x1452 & 2 branch: FUN_1431cae00, vtable +0xf8 → +0xf9, FUN_142d67090, FUN_142d4e890, vtable +0x478,
  FUN_142ec9f70) is not traced to the end.
- **Try next:** runtime capture (below); then send the Delta to the dead client too (DeadBodies).
- **2026-10-26 (phaseE3-stale §3):** still open: DeadBodies (b0c86c6) sends no bit-7 delta to the dead client itself.
- **ADVANCED 2026-11-05 (client map):** New [P]: FUN_142eb6a10 (applies the queued state-flag deltas) has its own
  branch for the local player (+0x1452 & 2) when the knocked-out/dead state turns on. It notifies owned projectiles
  (FUN_1431cae00). If vtable +0xf8 on +0x10 holds, it sets UI flag +0xf9 = 1, calls Controller::CancelMovingToLocation
  FUN_142d67090 and SetCurrentTarget(none) FUN_142d4e890. It then calls vtable +0x478, stops movement FUN_142ec9f70
  and sets the guid table flag FUN_142df33f0(..,1). On revive it clears +0xf9, calls FUN_142ce84f0 / FUN_142d4eaa0 and
  vtable +0x488. So the 0.695 client is built to receive the death bit on its own entity, which is strong evidence
  live sent it. Still missing: proof that it does not crash. The 0.589 crash lay in the per-tick effect update (0.695
  FUN_142eb1950), not in this branch.
- **Server change:** Behind a default-off setting, let DeadBodies send the {set bit 7} delta to the dead player's own
  client too. Turn it on only after a runtime test with the TestPlayer2 test client (die, check for no crash and a
  lying-down pose, revive).
- **ADVANCED 2026-11-11 (client map, all waves):** New [P]: I disassembled 0.589 Landmark64.exe at 0x142e13533. The
  crash is `mov rdx,[rsi]` on a null rsi, where rsi = [ProxiedCharacterManager + 0x282c8], the local-player pointer
  (set by SendSelf, cleared by RemovePlayer for the player's own guid; trace/0695/agent-collision-history.md B.1). The
  crash sits in the interaction re-query block of the per-frame update (0.695 FUN_142eb1950 lines ~584-605, which has
  the same unchecked dereference). That block runs only for an entity with state bit 40 or +0x1461&0x40 (0x6B
  DynamicInteractionFlagging; highlight-a-client.md). It also needs an interaction timestamp +0x4a68 (set by
  FUN_142ec2b00 from FUN_142f85860 / FUN_142f88e70) aged between DAT_145208b58 and DAT_145208b5c. Bit 7 alone never
  enters it. So the 10-14 crash needed two things: an interactable-flagged entity being updated, and the local-player
  pointer being null at that moment. It was not the bit-7 branch. The server already sends 0x51 deltas to the player's
  own entity without trouble (launch end: clear bit 26; BlockStance). The local death branch of FUN_142eb6a10 calls
  the vtable +0x478/+0x488 functions (FUN_142e9a8f0 / FUN_143330a20 reset, FUN_142ebf620 / FUN_143337980). Their
  summaries show no write to +0x282c8. Still missing: proof that the 0.695 client does not crash. Best source: a
  runtime test with TestPlayer2. Die with no interactable-flagged entity near the player, then once next to one. Check
  that there is no crash, the player lies down, and revive works.
- **Server change:** Keep the default-off setting for sending {set bit 7} to the dead player's own client. When it is
  on, send exactly set=0x80, clear=0 (never bit 40). Never send RemovePlayer for the player's own guid around death,
  because that would null mgr+0x282c8. Turn it on only after the TestPlayer2 test.
- **STILL OPEN 2026-11-11 (client map, third pass):** Tried this pass: (1) Client: the summaries of every callee in
  the local death branch of FUN_142eb6a10. FUN_142e9a8f0 is the LocalProxiedCharacter respawn/reset. FUN_143330a20 and
  FUN_143337980 reset first-person and weapon state. FUN_142ebf620 tears down and resets the local character.
  FUN_142ec9f70 stops movement. FUN_142df33f0 sets the guid table flag +0x140. None of these touches mgr+0x282c8, and
  none enters the interaction re-query block of FUN_142eb1950 (that block needs state bit 40 or +0x1461&0x40). This
  confirms that bit 7 alone avoids the code path behind the 0.589 crash [P from the summaries]. (2) Archives:
  design/wiki/pages/Death.wiki says death shows Resurrect (15 Lumens) / Flee options, and its image Death.jpg is not
  in the local dump. The forum grep for death pose, corpse and lying-on-the-ground wording found only general
  death-penalty talk. (3) Videos: searches for 'landmark game death 2016', 'landmark everquest i died', 'landmark game
  resurrect graveyard', 'landmark 2016 boss fight died' and 'landmark daybreak died resurrect lumens'. Captions were
  checked for Tn3pddaLDGw (MJ launch stream 2016-06-10), QMcBgmuJ-Iw (not Landmark), uq-zSh3W4Dw and OQsjg530vik: none
  shows the player's own death. The only death-related clip, _VgNB__l9WA ('Movers, Landmines and Death', 2014-08-29),
  is a trailer with no HUD. It was downloaded and viewed every 2 s (sheets d_01-d_03) and does not show the local
  death pose. Static analysis cannot prove the 0.695 client survives. Only a run of the test client settles it.
  [needs: runtime-test] Test: Dev server only, with the user's OK to restart it, and say so when it restarts. Use a
  fresh copy of <0.695 install> as the test copy, patched as usual, and delete it afterwards. 1) On the
  server, turn on a default-off setting so that DeadBodies also sends UpdateCharacterStateDelta {guid = own, set =
  0x80, clear = 0} to the dead player's own client. Never set bit 40, and never send RemovePlayer for the player's own
  guid around death. 2) Log in the test client TestPlayer2 with re/dlogin.sh tester2 2. 3) Attach Frida read-only to the
  TEST COPY process only, with hooks that only log (no writes, no replace). Log: FUN_142eb6a10 entry, with the entity
  pointer and whether entity+0x1452&2 is set (local branch); the read of ProxiedCharacterManager+0x282c8 (log its
  value at FUN_142eb6a10 entry and at FUN_142eb1950 entry for the local entity); FUN_142e9a8f0 / FUN_142ebf620 entry;
  FUN_142eb1950's interaction block (0.695 equivalent of 0.589 0x142e13533; log the entity's state bit 40 and
  +0x1461&0x40). Never time out or kill the Frida runner while hooks are attached: detach cleanly first
  (frida-detach-crash rule). 4) Case A: kill TestPlayer2 with a server-side damage command in an open area with no
  interactable-flagged entity nearby. Case B: repeat next to a 0x6B DynamicInteractionFlagging entity (an interactable
  prop). 5) For each case record: no crash; the TestPlayer2 chatlog/rpc shows State_Dead; the character lies down on its
  own screen (Frida log of the death branch plus the client's own state, no screenshots by agents); mgr+0x282c8 stays
  non-null. Then revive (ReadyToRevive / Resurrect) and check that the revive branch runs (+0xf9 cleared,
  FUN_142ce84f0 / FUN_142d4eaa0) and that the player can move. Closes the lead: both cases run without a crash, with a
  death pose and a working revive. A crash in case B only means the null +0x282c8 dereference, not bit 7.
- **Server change:** Keep the default-off setting in DeadBodies that sends {set=0x80, clear=0} to the dead player's
  own client. Never bit 40, and no RemovePlayer for the player's own guid around death. Default it to on (live
  behaviour) only after the TestPlayer2 runtime test passes.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/leadtests/L208.js, log re/hooks/leadtests/logs/L208.jsonl). After @TestPlayer2 hurt 100000 (server death), the
  {set bit 7} UpdateCharacterStateDelta (0x26/0x51) was sent to TestPlayer2's own client with the dev 'send' command. In
  the same millisecond FUN_142eb6a10 ran the whole local death branch: projectiles, CancelMovingToLocation,
  SetCurrentTarget, vt+0x478 FirstPerson, StopMovement, GuidFlag 1, vt+0x490, FUN_142eb12d0; the network variable
  State_Dead went to 1 and animation selection 156 played (ok). So bit 7 on the own entity DOES give the death pose
  [P]. But right after it, ProxiedCharacterManager +0x282c8 (the local character pointer) was 0, and FUN_142eb1950's
  interaction block kept running for an interaction-flagged entity nearby (+0x1461 & 0x40, a recent +0x4a68
  timestamp), dereferencing the null pointer: 291 such passes over 5 s, then the client process terminated. This is
  the same crash as 0.589 0x142e13533. Even TestPlayer2's own claim had such an entity, so 'case A without one' does not
  exist in practice.
- **Server change:** Keep never sending state bit 7 to the dead player's OWN client (DeadBodies already sends it to
  other viewers only: 'body down on 0 client(s)'); sending it crashes the client whenever an interactable-flagged
  entity is near. The own death pose must come from the client's own death handling, not from bit 7.

### L260. The full-site Pioneer slab: what is still open (pioneer-slab-live.md; local/pioneer-slab, 2026-11-01)
- **Built [P shape, I height]:** PioneerSlab "site" (default): a solid Worked Slate square over exactly the 210 m site
  footprint (525 × 525 samples, faces on the box outline), 5 voxels thick, bottom = first air sample above the ground at
  the site's middle (top 1.8-2.2 m proud); per column fill down to the generated ground and cut of higher ground (banks
  on the outline); Starting Location 3 m in from the -x / +z corner on the top; first login 3 m above the middle;
  decoration taken out with trees (Gathering.SitePlaced). Evidence: Olgrey mRL8wKF36u4 (24 Mar 2016), R3KT RAUbrp1aZNg,
  Verlin YnBmejA5MWE + Lj7o-3o93Kg, markeedragon J-YDmIWHMzM, wiki Pioneer-castle.jpg (1 Jul 2016), notes 21 Mar / 30 Jun
  2016.
- **Open:**
  - size and height after the 30 Jun 2016 fix: exactly the 210 m footprint, and exactly 2 m proud (the 1 Jul screenshot
    says "about 1-2 m")? Was the top tied to the ground at the middle, the highest corner, or something else?
  - the exact material (Worked Slate 26 fits the cracked grey look; another slate or a Pioneer-only material?);
  - the first-login spawn point (the videos suggest a ~3 m drop near the middle; the Starting Location instead?);
  - the yellow dashed lines seen on the slab in the videos (a site-box outline effect, a texture, a grid?);
  - north: the compass proves heading 0 = +z; that +x is east (so -x / +z is north-west) rests on the engine's
    handedness — check the CompassWidget art or a map view with a known landmark;
  - live's cut / fill extent on steep ground (ours: fill to the ground, cut to the ground + 0.8 m, both inside the box).
- **Try next:** frame-by-frame measurements of the 2016 videos against the 0.4 m voxel grid (the slab's thickness at an
  edge, the Starting Location's offset); archived forum threads around 29 Jun 2016 on new-player claims; the
  CompassWidget .swf art.
- **ADVANCED 2026-11-05 (client map):** Compass art checked [P] (CompassWidget.swf, read-only export). "indicator"
  holds mcRotate, which is the whole rose with the N label; the frame (shape 1) is fixed. rotateCompass sets
  mcRotate.rotation = the value. FUN_14332c6b0 sends 57.2958·atan2f(v.x, v.z) degrees: constant 0x1446ce1fc =
  +57.2958, passed through WorldMapRotateCompass / EVENT_COMPASS_SET_ROTATION unchanged (ScriptsBase.bin). v = camera
  +0x20 in camera modes 0x1d / 0x1e (FUN_142d054b0), else −(camera +0x30). Flash rotation is clockwise, so the rose
  turns clockwise by the heading angle. If v is the look direction and the widget top is the facing, facing +x puts N
  on the right, which reads as WEST. That contradicts the current [I] "+x = east" assumption
  (Claims.EnsureStartingLocation, Consumables.Direction). Still open: what camera +0x20 / +0x30 mean, plus the slab's
  height, material, spawn point, the yellow lines and the cut / fill extent (only in videos).
- **Server change:** Hold until a runtime test confirms: on the test client, face +x (from the position log) and read
  the compass. If it reads W, the site's north-west corner is +x/+z: move the Starting Location and the travel arrival
  corner, and flip Consumables.Direction. Slab details: frame-measure the 2016 videos (<tools folder> yt-dlp / ffmpeg).
- **ADVANCED 2026-11-11 (client map, all waves):** [P] Basis constants, read from their static initializers in the
  exe: forward DAT_1455f07e0 = (0,0,1,0) (0x1428a1f90), up DAT_1455f07a0 = (0,1,0,0) (0x1428a1fb0), origin
  DAT_1455f0730 = (0,0,0,1). [P] The gameplay camera works in two steps. The look-at FUN_142e581c0 (from
  FUN_142e5ac60) maps local +z onto target−eye. FUN_142e5afb0 then rebuilds the render camera from Euler angles with
  (π−pitch) and roll−π, so the compass's −row2 cannot be pinned by reading the code. [P] The map camera,
  CameraWorldMap::ApplyInput FUN_143655010, sets row1 (screen up) = (sin yaw, 0, cos yaw) and row0 = (cos yaw, 0, −sin
  yaw), because DAT_1446ca180 = +π/2. Row2 points down. At map yaw 0 the compass gets 0 (N at top) with screen up = +z
  and screen right = +x. That reads +z = north and +x = EAST [I: row0 = screen right, the standard D3D view]. This
  disagrees with the 11-05 'west' reading. A clockwise turn by +θ would also spin the rose the wrong way in map view,
  so a sign in the Lua / SWF hop was probably misread. Still open, video-only: the slab's height, material, spawn
  point, the yellow lines and the cut / fill extent.
- **Server change:** Hold the north flip. Runtime test with the test client (TestPlayer2): open the world map at its
  default yaw and note whether N is at the top with +x on the right (from the position log); then face +x and read the
  compass. If it confirms +x = east, keep Claims.EnsureStartingLocation and Consumables.Direction as they are; if it
  reads west, move the Starting Location and travel arrival corner and flip Consumables.Direction. Slab details:
  measure the 2016 videos frame by frame (<tools folder> yt-dlp / ffmpeg).
- **ADVANCED 2026-11-11 (client map, third pass):** North, NEW evidence that north = -z, not +z. (1)
  design/wiki/pages/Coordinate System.wiki: a player measured with /loc that 'x-coordinates are positive towards the
  East' and 'z-coordinates increase towards the South'; the NW map corner is x=-4000, z=-4000. (2) /loc prints the raw
  engine position: re/decomp_annotated_695/by-system/debug-and-admin-tools.c:47403, 'Your current location: %.2f,
  %.2f, %.2f' from the player object's vfunc +0x40, printed by FUN_1433c3310. (3) Compass handedness [P math]:
  rotateCompass turns the rose clockwise by atan2(v.x, v.z) (FUN_14332c6b0). With either sign of v, the server's
  current pair (N=+z, E=+x) puts N on the wrong side when facing east. The only consistent frames are (N=-z, E=+x)
  with v = -forward, which matches the 11-11 look-at finding FUN_142e581c0 (local +z = forward, so -row2 = backward),
  or (N=+z, E=-x). The wiki picks the first. (4) Update notes 21 Mar 2016 (design/forum/patches/2016-03-21-56259) say
  the arrival point 'defaults to the lower north west corner of your claim'. That is the box minimum corner (MinX,
  MinY, MinZ) only when north = -z and west = -x. So the site's north-west corner is -x/-z. The server uses -x/+z
  (Claims.cs EnsureStartingLocation: z = MaxZ - 10), which is the south-west corner, and Consumables.cs:307 Direction
  assumes north = +Z. Slab height, exact material, first-login spawn, the yellow dashed lines and the cut/fill extent
  were not advanced this pass. This pass's footage (Olgrey hub 42:20-44:36, Sweeter 23:00-28:00) does not show the
  slab; they remain frame-measurement items for mRL8wKF36u4, RAUbrp1aZNg, YnBmejA5MWE and J-YDmIWHMzM. [needs:
  runtime-test] Test: Dev server, test client TestPlayer2 via re/dlogin.sh tester2 2, on open flat ground. No Frida and no
  server change are needed. (1) Type /loc in chat and note x, z. (2) Turn until the HUD compass shows N at the top,
  walk forward for about 10 s, then /loc again. (3) Turn to E (N on the left), walk about 10 s, /loc again. Use the
  client's own chat output as the result. Closes the north question: if z decreased in step 2 with x about constant,
  and x increased in step 3, then north = -z and east = +x (the wiki is confirmed). If z increased in step 2, the
  current server assumption stands. Close the client afterwards.
- **Server change:** If the test confirms north = -z: move the Starting Location and travel arrival corner to the
  MinX/MinZ corner (3 m in on the slab: x = MinX + 3 m, z = MinZ + 3 m; Claims.EnsureStartingLocation,
  Pioneer.StartingLocationOnSlab). In Consumables.Direction, change only the z sign so that north = -Z and east = +X
  stay correct. Fix the 'north = +Z' comments in pioneer-slab-live.md and the code. No change to the slab build
  itself.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (TestPlayer2 on the dev server, landscape 464, positions
  from the server's 'pos' dev command): facing east (HUD compass N on the left) and walking moved x +47.9, z -4.7;
  with the camera facing north (compass N at the top), a weapon drawn so movement follows the camera, walking moved z
  -127.9, x +8.0. So north = -z and east = +x, matching the wiki. Note: without a weapon or right mouse held, W walks
  the character's facing, not the camera's (user, 2026-11-11), which explains readings taken with the camera turned
  only.
- **Server change:** Check any server code that turns a compass direction or 'north' into world axes (e.g. Starting
  Location facing, site placement, outpost / landmark orientation, story-tool facing) uses north = -z, east = +x.

### L267. Tree health bar missing on the first tree after joining (player report 2026-11-01)
- **Seen:** Player, world log 19:51-20:03 2026-11-01: no bar on the first tree chopped after a join (19:54:48 tree
  1D00004000035 fresh, or 19:57:58 tree 1D00004000038 half chopped before the relog; which one is not known), bars on
  the later trees. For the failing and the working trees the server sent the same packets in the same order: hit →
  TargetBase SetTarget, ResourcesBase sub 2; the client's RequestSetTarget → ResourcesBase, TargetBase echo; one
  ResourcesBase per hit. The clock was synced (Synchronization 19:57:24) before the chop.
- **Ruled out [P]:** equal ResourcesBase sequences. The client's hold (FUN_14361cd30 via FUN_142d54c10 case 0x9e)
  holds a sub 2 / 3 only while (int)(sequence − synced clock) > 0, releases it once the clock passes it, and drops a
  held one only when a sub 1 for the same guid marks it (+0x20); it never compares two sequences. Our stamps
  (clock − 0x1000_0000) are never held once synced. A per-player increasing stamp was written and reverted unshipped.
  Also not it: the HUD indicator type cache (+0x14b8) recomputes while −1, and a tree matches no TYPE 13 row before
  it is damaged and in slot 9 (healthbar-b-harvest-target.md §2-4).
- **Open:** client state on the first chop: whether the tree was still lightweight when SetTarget / sub 2 arrived
  (record dropped for an unknown entity, and the later per-hit sub 2s), whether slot 9 held the tree, and whether
  hud +0x580 picks the Flash path on the first indicator.
- **Try next:** test client with Frida on the first chop after a join: hook the sub 2 apply (FUN_14361c410), the
  slot-9 SetTarget (FUN_1431e6b40) and the indicator update (FUN_143449e00 +0xfc) for the tree guid.
- **STILL OPEN 2026-11-05 (client map):** The client map adds nothing that settles it. The paths are already traced
  [P]: the hold FUN_14361cd30 (a guid hash at +0x30, sub 1 marks +0x20, sub 2 parses SetCharacterResource and is held
  by FUN_14361b900), SetTarget FUN_1431e6b40 (applied only if the success flag is 1) and the indicator vfunc
  FUN_143449e00. The open part is client state on the first chop after a join: whether the tree was still lightweight,
  what slot 9 held, and which path hud +0x580 took. Only a runtime test shows that: the test client (TestPlayer2) with
  Frida on FUN_14361c410 / FUN_1431e6b40 / FUN_143449e00 for the tree guid, on a fresh join.
- **Server change:** none until the runtime capture
- **STILL OPEN 2026-11-11 (client map, all waves):** New [P]: the sub-2 apply FUN_14361c410 looks the guid up in the
  ProxiedCharacterManager (client +0x31e60, FUN_142f85390). When no entity is found it drops the record without
  logging anything. So the user's client logs cannot show whether the first tree was still lightweight or unknown when
  SetTarget and sub 2 arrived. SetTarget FUN_1431e6b40 likewise applies only when the success flag is 1, with no log.
  Only a runtime test can settle it. Best next source: a test copy with the TestPlayer2 client, on a fresh join, with
  read-only Frida hooks on FUN_14361c410 (did FUN_142f85390 return 0 for the tree guid?), FUN_1431e6b40 (slot 9
  contents) and FUN_143449e00 (the hud +0x580 path) during the first chop.
- **Server change:** none until the runtime capture
- **ADVANCED 2026-11-11 (client map, third pass):** New [P/I] this pass: a client mechanism earlier passes did not
  name. The per-entity indicator driver FUN_143444620 caches the indicator kind in entity +0x14b8, and the cached kind
  is sticky. It is recomputed only while the value is 0 or -1 (trace/0695/healthbar-c-npc.md §1, healthbar-b §2). The
  type-13 walk order is 27, then 22 (req 21: NotPlayer && NotProp && TargetMaxHealth>0 && TargetNotPropProfile), then
  19, then 18 (req 13, the prop/harvest bar), then 1. TargetNotPropProfile means profile != 39 (axe-a-client.md:168).
  Our trees send profile 200+ (Gathering.Health.cs:133), so it passes. So if, at the first evaluation after the tree
  gets a Life record, ClientRequirementIsProp FUN_143710e10 (entity vfunc +0x100) returns null, the tree is cached
  sticky as code 22 (NPC). The tree would still be lightweight / not yet a prop component at that moment. Afterwards
  the type-1 row for code 22 (req 21) fails every frame once the tree is a prop, so that tree never shows an indicator
  for the rest of its life on that client. Later trees, already full props when they first get Life, cache code 18 and
  show the bar. That matches 'first tree after a join, later trees fine' [I]. The server sends Life only when the node
  is the player's harvest target (Gathering.Health.cs:257-264 SendLifeAfterFull; SetLife at :126). After a join, the
  burst of FullCharacterDataRequests could leave the first chopped tree lightweight when SetTarget plus sub 2 arrive.
  Not settled statically: which vtable slot +0x100 resolves to on a lightweight versus full prop. The ProxiedCharacter
  vtable 1446d5a88 slot 32 is a thunk (add rcx,0x20; jmp 0x142ef2b00) that is not decompiled. The ProxiedProp vtable
  address in agent-physics-hooks.md (0x144703fc8) points at string data, so that note is wrong. Candidate vtables
  found by scanning the ProxiedProp ctor FUN_1430a7760 (e.g. 0x14464bdc8, slot 32 = thunk to 0x1429dea90) need
  confirming. The earlier open points still need runtime data: was the record dropped for an unknown guid
  (FUN_14361c410 / FUN_142f85390 return 0), what slot 9 held, and which hud +0x580 path. No video or archive source
  can show client-internal state. [needs: runtime-test] Test: Dev server only. Use a fresh patched copy of the 0.695
  install and delete it afterwards. Log in TestPlayer2 with re/dlogin.sh tester2 2, fresh from char select (a new
  join), at a spot with several unchopped trees. Attach Frida read-only to the TEST COPY only, with log-only hooks.
  (a) FUN_14361c410 (ResourcesBase sub 2 apply): log the guid and the return of FUN_142f85390 (0 means the record is
  dropped). (b) FUN_1431e6b40 (SetTarget): log the slot, the guid and the ok flag. (c) FUN_143444620 for the tree's
  entity pointer: log entity+0x14b8 (cached indicator kind) on every call until it is non-zero, and the return of
  FUN_143710e10 (IsProp) and FUN_143711bb0 (TargetMaxHealth) during that first evaluation. (d) FUN_143449e00: log
  indicator +0xfc and the hud +0x580 byte. (e) The PlayerUpdate LightweightToFullProp handler for the tree's
  TransientId: log the time it lands relative to (a) and (b). Chop the FIRST tree right after the join, then a second
  tree. Closes the lead: if the failing tree shows +0x14b8 == 22 (or another non-18 code) cached while IsProp was 0,
  the sticky-kind cause is proven. If FUN_142f85390 returned 0 for the sub 2 records, the dropped-record cause is
  proven. If neither, the logs show which of slot 9 or hud +0x580 differs from the working second tree. Detach Frida
  cleanly before closing the client, never by timeout or kill.
- **Server change:** none until the capture. If the sticky code-22 cause is confirmed, a fix that stays within live
  behaviour: send a tree's Life (SetCharacterResource type 1) only after that client has the node as a full prop
  (LightweightToFullProp sent and acknowledged by its FullCharacterDataRequest). If the first chop comes before that,
  answer the FullCharacterDataRequest first and then send SetTarget plus sub 2, so the client never sees a non-prop
  entity with Life.
- **CLOSED 2026-11-11 (runtime test):** Runtime test 2026-11-11 (test copy, TestPlayer2, read-only Frida
  re/hooks/recipes/hook_treebar.js, log re/hooks/recipes/logs/treebar2.jsonl): TestPlayer2 logged in fresh (a new join)
  next to a birch and chopped it with the axe (ability 1020). The client applied all 28 ResourcesBase sub-2 records
  for the tree (FUN_142f85390 found the entity every time, 0 dropped), and the HUD bar flag (indicator +0xfc in
  FUN_143449e00) turned on for that tree at the first record and stayed on until it was felled. The reported miss did
  not reproduce, and every client-side link in the chain (record apply, entity lookup, bar flag) is now seen working
  on a first chop after joining. If it shows again, re-run hook_treebar.js on the test copy at that moment (its 'tgt'
  field offsets are wrong and should be ignored).

### L227. Who queues composite effect id 0 (phaseE4-clientlogs.md L-E4-1, F2)
- **Need:** the caller of the effect queue (FUN_143d576a0 / FUN_143d57a70) that passes id 0 in steady 3-per-tick bursts after a site's walk-on banner closes and during cave re-zones (1,843 "Missing effect definition for Id #0" lines on 10-18 / 10-21). The server sends only fixed non-zero effect ids.
- **Searched:** every server effect sender; the client's effect-queue callers (phaseE4-clientlogs.md F2).
- **Try next:** a read-only Frida hook on the two queue functions in a test copy, logging the caller when the id is 0.
- **ADVANCED 2026-11-05 (client map):** Ruled out [P]: PlayerUpdate case 0 (FUN_142cdfa60) queues effects only when
  their ids are non-zero. FUN_14332ff40 (first-person hit) returns on id 0. The decal trail FUN_14303abe0 only fires
  after moving a set distance and after a definition lookup. Area random effects (FUN_143e00e10 -> FUN_143e12560)
  default to a 10-50 s interval, so they cannot fire every tick. Strongest candidate [P chain, I as the source]:
  Despawn vmethod 146 FUN_142e978c0 creates a PropDestructionEntity (FUN_14316baf0 -> FUN_143167d90) for any despawned
  prop that has destruction data. This applies when +0x931 > 0 and the model name has no '#'. When its .pdm loads
  (FUN_14316a9e0), FUN_1431697f0 queues the entity's +0x48cc effect with no zero check. +0x48cc is written only by
  RemovePlayer case 0, and only when that packet's destruction-effect field is non-zero. Our
  PlayerUpdateRemovePlayer.cs always sends version 0 (no effect payload), so every destructible prop we despawn
  (stream-out, cave re-zone entity deletes) queues id 0. That fits the bursts at re-zones and around walk-on
  streaming. Still missing: a runtime check of which caller passes id 0 (most likely FUN_1431697f0), and what live put
  in that field.
- **Server change:** Unconfirmed. If a read-only hook on FUN_143d576a0 (logging the return address when id == 0) shows
  FUN_1431697f0, then send the version-1 RemovePlayer with the prop's destruction composite effect for destructible
  props. Also check whether live used another despawn path for props that only stream out.
- **ADVANCED 2026-11-11 (client map, all waves):** The first-pass candidate is ruled out [P]. Despawn FUN_142e978c0
  only builds a PropDestructionEntity (FUN_14316baf0 -> FUN_14316a9e0 -> FUN_1431697f0) when the actor's two IStrings
  at +0x4960 and +0x4978 are both non-empty (it checks lengths param_1[0x92e] and [0x931]). Those strings are written
  only in the RemovePlayer version-1 branch of FUN_142cdfa60 case 0 (decomp_all_695 part_0065.c:18230-18231, the same
  branch that writes +0x48cc). The constructor leaves them empty (part_0073.c:18398/18401). Our
  PlayerUpdateRemovePlayer.cs always sends version 0, so FUN_1431697f0 can never run on our server. Also ruled out
  [P]: FUN_143e015d0 (area composite property; it dereferences the definition, so the id exists), FUN_142e62f50
  (constant 0x295b), FUN_142e99eb0 / FUN_142eb1950 / FUN_14303af00 / FUN_142eb5ff0 / FUN_143039360 (all check for
  zero), FUN_143086ab0 ToolProp and FUN_143087660 paste (config defaults 10489 / 10495, read from the exe), and
  FUN_1430838d0 0x10C/8 (the id comes from the packet; the server sends only Volume_Delete / Volume_Heal). Still not
  checked (the id comes from data or a queue, with no zero test seen): FUN_1431c7580 queued hit effects (+0x60),
  FUN_143549a00 tells, the projectiles FUN_1436d7260 / FUN_1431c38a0, the vehicle effects FUN_1430392c0 (+0x3c0) /
  FUN_143042e50 / FUN_143043bb0, FUN_143126d90 loot pinata, FUN_1433ca4b0 combat hit, FUN_1436aabb0 travel indicator,
  and the FUN_142e1* ability handlers. Next: on a 0.695 test copy, a read-only Frida hook at the entry of
  FUN_143d576a0 / FUN_143d57a70 that logs the return address when *param_3 == 0, while walking on and off a claim.
- **Server change:** Drop the first-pass proposal (version-1 RemovePlayer with a destruction effect): on our packets
  it cannot be the source. No change until the hook names the caller.
- **CLOSED 2026-11-11 (client map, third pass):** Found the caller: loot pinatas (the resource chunks and loot bags).
  It is a quirk of the client's own data, so a live client logged the same lines. Static chain [P]: the per-state
  effect function FUN_143126fb0 (called from the pinata state machine FUN_143126d90, decomp_annotated_695) passes the
  record at pinata+0xf0 to FUN_143d57870, which calls FUN_143d576a0. That function prints 'Failed to
  QueueCompositeEffectAtLocation ... Id #%d'. FUN_143126fb0 never checks for id 0. The record at +0xf0 is set in the
  LootPinata constructor FUN_143122a50 (param_1[0x1e] = FUN_1431208e0(particle manager, quality)). It is a
  LootParticles row: the loader at decomp_all_695 part_0086.c:19993-20013 / FUN_1431210a0 puts
  CREATION_COMPOSITE_EFFECT_ID at +8, MOVING at +0xC, LANDING at +0x10, IDLE at +0x14 and DEATH at +0x18. The state
  machine queues +8 when leaving state 0 (spawn), +0xC on entering 1, +0x10 when leaving 1 (landing), +0x14 on
  entering 2 and +0x18 on entering 4. gameData695/LootParticles.txt (all 5 rows, qualities 0-4) has CREATION = 0 and
  LANDING = 0. So every pinata queues id 0 twice: once at spawn and once when it lands. Why the lines come in threes:
  LandmarkEmu Game/Abilities.cs:1205-1207 spawns Math.Clamp(yield/5,1,3) chunks per mining swing ('at most 3'), so one
  swing gives 3 creation lines at once and 3 landing lines about a second later. Mining in caves explains the 10-18
  cave re-zone bursts. Mining or chopping on and around claims explains the bursts after walk-on banners. Tree/plant
  chunks (Gathering.cs:337/376) add more. The client logs the line and plays nothing, so there is no visible effect.
  Every earlier candidate stays ruled out.
- **Server change:** none. The client's own LootParticles.txt has 0 in the creation and landing columns, so a live
  client logged the same lines for every pinata. Our chunk count (at most 3 per swing) is not the cause. Optional, not
  needed: leave it, or note in phaseE4-clientlogs.md F2 that it is harmless client noise.

### L228. Cells the build cursor waits for that the server never answers (phaseE4-clientlogs.md L-E4-2, F3)
- **Need:** which cells the client kept pending after an edit (3 s lock, 10-21 ~17:56: 8, 1 and 5 cells) that were not in the edit request; the server answers every cell named in the request.
- **Searched:** PendingCellCursorLock.log, the server's edit and paste answers.
- **Try next:** reproduce with the server's debug log on and FUN_143165920's pending list hooked; check neighbouring cells.
- **ADVANCED 2026-11-05 (client map):** How the pending list is built [P]: FUN_143165920 (SetGenerateDiffMaskArea)
  lists the cells of the edit's area with border = 1 (FUN_143c18c60(...,1)). The border widens the voxel box by
  DAT_1455fe7e8.. (min side) and DAT_1455fe7f8/7fc/800 = 2 voxels (max side). It keeps only the cells VoxelFarm says
  changed (FUN_143f914c0) and registers them in the VoxelClient pending set (FUN_14314edd0 -> FUN_14314ede0,
  VoxelClient +0x138 set at +0x28). How a cell leaves the set [P]: only through VoxelClientImpl vtable 0x144714258
  slots 3 and 4 (FUN_1431565a0 / FUN_1431566e0, VoxelFarm cell callbacks with the cell id at cell +0x40) or slot 23
  (FUN_1431569f0, called through FUN_143f9d780 in VoxelFarm core). In other words, the cell is cleared when VoxelFarm
  processes new data for it, not when the ApplyDiff cell response arrives. Otherwise FUN_143152e20 drops the set after
  0xbb9 ms and FUN_14314cfe0 logs 'Cell not handled'. So the leftover cells are most likely border or neighbour cells
  within 2 voxels of the edit that VoxelFarm marked changed but for which the server sent no new cell data [I]. Still
  missing: the names of slots 3/4/23, and a repro that checks whether the logged ids are neighbours of the request's
  cells.
- **Server change:** Check in Building.cs whether the ApplyDiffRequest's cell list already includes the 2-voxel border
  cells. If not, when an edit reaches within 2 voxels of a cell boundary, also send updated cell data (new version)
  for those neighbour cells, so that VoxelFarm reprocesses them and the client clears its pending set. Confirm with
  the next in-game repro.
- **ADVANCED 2026-11-11 (client map, all waves):** New [P]: how a cell leaves the build cursor's pending set.
  VoxelClientImpl vtable 0x144714258: - slots 3/4 (FUN_1431565a0/FUN_1431566e0) update or refresh the cell's
  VoxelEntity mesh entry and then drop the CellId; - slot 23 (FUN_1431569f0) is reached from VoxelFarmImpl's
  contour-events sub-vtable (0x14499e540 = FUN_143f9d780, forwarding to client +0xb8). ContourThread
  'Contour--generate' FUN_142ae8610 calls that event when the cell's job has no work (FUN_142ac66f0 returns 0).
  Otherwise it hands the result to observer +0x30 (HandlesCellContourResult), which ends in the slot 3/4 entity
  update. So a pending cell is cleared when VoxelFarm re-contours that cell, whether or not it gets geometry. An
  ApplyDiff cell response alone does not clear it. 'Cell not handled' (FUN_14314cfe0, 0xbb9 ms timeout in
  FUN_143152e20) therefore means the cell was not re-contoured within 3 s. FUN_143165920 lists the area with a border
  of 1 (FUN_143c18c60(...,1)). It keeps the cells that VoxelFarm's changed map holds (FUN_143f914c0 -> FUN_142af9c80,
  a hash lookup) and drops the others (the 178 'doesn't think it changed' lines). Two possible causes [I]: (a) changed
  border/neighbour cells that get no new data or version from the server, so VoxelFarm never re-schedules a contour;
  (b) contour threads stalled for an allocator slot (see allocator-slots-options.md), which would leave even answered
  cells pending. Still missing: which of the two happened on 10-21. Best next source: a runtime test with the test
  client (TestPlayer2). Make an edit within 2 voxels of a cell boundary with the server debug log on. Compare the 'Cell
  not handled' ids with the ApplyDiffRequest's CellIdAndPermanentVersion ids (are they the ±1 neighbours?). Then check
  VoxelClient.log / ContourThread timing for those ids in the same second.
- **Server change:** Building.cs: when an edit's box (plus the client's 1-cell / 2-voxel border) reaches into a
  neighbour cell that the edit changed, also send that neighbour's new cell data/version, so VoxelFarm re-contours it
  and the client clears its pending set. Do not change anything until the repro shows the leftover ids are neighbours;
  if they are cells the server did answer, the cause is the contour stall (allocator slots), not missing data.
- **CLOSED 2026-11-11 (client map, third pass):** Answer [P, data]: the cells left pending are cells just outside
  their column's shipped .csc surface band. They are not mainly cells the server leaves unanswered. Evidence: (1)
  Matching the client log with the server log. <0.695 install>\Logs\PendingCellCursorLock.log has 'Cell not
  handled' groups at 10-21 17:56, 10-31 23:52-23:53 and 11-01 00:10-00:13. The 11-01 groups line up with
  server-data/worlds/dev/console_48.log at client local = UTC + 11 h, with the 3 s timer: e.g. 00:10:31 matches the
  13:10:28 brush edit and 00:10:36 matches 13:10:33. The 10-21 and 10-31 logs no longer exist (console logs start
  10-31 12:55 UTC). (2) What the 11-01 groups hold. Over 20 groups, 47 distinct cells were pending. - 20 were not in
  any request; all are Chebyshev neighbours (+-1, a few +-2) of request cells. Clean single-request cases: 00:10:31, 4
  of 4; 00:10:41, 3 of 3; 00:10:53, 2 of 2. - 27 were request cells that the server did answer, with both 0xEC/3
  (TerrainCellClientCellUpdateResponse) and 0xEC/0xB (ModifiedCellManifestUpdate carrying the client's own new hash).
  Example: at 00:11:16 both pending cells, 202705F0CD026FFF and 202705F0CD027000, were applied, answered and given a
  manifest at 13:11:13. (3) What separates them. VoxelFarm.log shows ContinentId 436 for every session involved (10-21
  17:23, 10-31 23:21, 23:56). Against ContinentSurfaceCache436.csc LOD 0 (csc.py read_csc; band = y + low .. + count):
  - 85 of the 88 distinct pending cells over all dates are outside their column's band (1-3 cells above or 1-2 below);
  - 47 of the 58 request cells that cleared are inside it (11-01: in-band 47 cleared vs 2 pending). (4) Client rule
  [P]: FUN_143ffccb0 (VoxelFarmCore vslot) treats a cell as needing generation only if FUN_143fea1d0 returns cave
  class 1 (FUN_143fe98f0: a layer returns 1, layers disagree, or the cell is in the forced set). The forced set is
  filled only by FUN_143fe9480, called from FUN_143f961a0 'invalidate cells of a changed object', not from the edit
  path. Otherwise it needs generation only if FUN_143fea200 finds the surface cache value < 2 (FUN_143fe6d60 returns 2
  for 'unknown' outside the band). Continent 436 has no cave files, so cells off the band fail both tests. (5)
  Inference [I]: such cells are not re-contoured, so FUN_1431565a0 / FUN_1431566e0 / FUN_1431569f0 never drop them,
  and FUN_143152e20 logs them at 0xbb9 ms. This is the shipped client with the shipped .csc, so live would behave the
  same. Both earlier causes are ruled out as the main cause: (a) the neighbour-data idea, because answered request
  cells stay pending too; (b) an allocator stall, because cells inside the band clear within the same seconds.
  Scripts: <scratch>\leads3\4\match2.py, band.py.
- **Server change:** none. Drop the earlier 'send neighbour cell data' change in Building.cs: answered request cells
  off the .csc band stay pending as well, so it would not clear the lock. The 3 s cursor lock is client behaviour from
  the shipped surface cache. Optional runtime confirmation: hook FUN_143ffccb0 and FUN_142ae8610 for the logged ids.

### L245. Hostile creatures' bars at full health (healthbar-c-npc.md; verifier note)
- **Need:** whether live showed a bar over every hostile creature at full health. The client rule does (FUN_143449e00:
  hostile → bar, else only when injured) [P], and our wild creatures are hostile; the player report could describe live
  ("bars ... only on NPCs I had aggro'd then ran away from"). Also: hostile bars are drawn past the 100 m name fade.
- **Try next:** 2016 videos / screenshots of wild creatures at full health; compare after the 2026-10-31 fix in game.
- **STILL OPEN 2026-11-05 (client map):** The client rule is unchanged [P]. FUN_143449e00 shows the bar when hostile,
  or when injured otherwise. Hostility (FUN_142ea9630) comes from server-sent faction / state fields (entity +0x147c,
  +0x1452 bit 1, +0x1448), and the spawn bar-hidden bit is entity +0x1454 bit 0x80. So the server fully controls
  whether live creatures showed a full-health bar, and the client cannot tell what live sent.
- **Server change:** none until evidence. If videos show no bar on full-health wild creatures, send them as
  non-hostile until aggro, or set the bar-hidden spawn bit, behind a toggle (live default).
- **STILL OPEN 2026-11-11 (client map, all waves):** The client rule is unchanged [P]. FUN_143449e00 shows a bar when
  the creature is hostile, otherwise only when injured. FUN_143449560 (FlashProxiedCharacterIndicator) applies
  indicator rules of types 2/7/8/9/11, and HudIndicatorDefinitionNpc FUN_143727270 draws the bar. Hostility comes from
  server-sent faction/state fields (entity +0x147c, +0x1452 bit 1, +0x1448), plus the spawn bit +0x1454 0x80 that
  hides the bar. So only what live sent decides it. The forum and wiki dumps have nothing for the 2016 launch era. The
  only creature remark is from Dec 2014 ('some of the mobs ... no health bar', update notes 17 Dec 2014), which is
  pre-launch and does not decide the question. No 2016 video has been downloaded yet (none in the workspace). Best
  next source: 2016 gameplay videos (<tools folder> yt-dlp + ffmpeg), e.g. yt-dlp "ytsearch30:Landmark 2016 combat" /
  "Landmark chaos caverns 2016" limited to May 2016 - Feb 2017 uploads. Extract frames where a wild creature (wolf,
  bunny, cavern monster) is on screen before anyone hits it, and check whether a bar shows above it at full health.
  Also check whether the bar persists beyond 100 m.
- **Server change:** none until the video evidence is in. If full-health wild creatures show no bar, send them as
  non-hostile until aggro (or set the spawn bit +0x1454 0x80 that hides the bar), behind a toggle that defaults to
  live behaviour.
- **CLOSED 2026-11-11 (client map, third pass):** CLOSED with 2016 live video evidence. The video is 'Landmark 2016 -
  (08) Full PVE Battle', YouTube id OQsjg530vik, uploaded 2016-09-14, three months after launch. It shows a monster
  area in a cavern. 360p contact sheets were made every 10 s, plus two 720p sections (0:55-1:05 and 2:15-2:25). Frames
  are kept in <scratch>\leads3\5\fr (hd135.png, hd55c.png, c_60.png, c_140.png) and
  <scratch>\leads3\5\sheets\s_02.png, s_03.png. At about 2:20 (hd135.png) six or more creatures are on screen
  before the player engages them. They include 'Mossy Chomper' and a creature by the ruins. Each has a red (hostile)
  name over a full-width health bar. At about 0:59 (hd55c.png) an untouched 'Scalewind Shaman' shows the same red name
  with a full bar. More distant creatures at 1:00 and 2:20 show full bars too. In the captions (vtt) the player says
  he is at 'full health' and clearing creatures one by one, so the far ones have not been hit. So live showed a health
  bar over hostile wild creatures at full health. This matches the client rule [P]: FUN_143449e00 sets indicator +0xfc
  when FUN_142ea9630 says hostile, with no injury needed, and HudIndicatorDefinitionNpc FUN_143727270 draws it red
  (UiColors 35). The player report ('bars only on NPCs I had aggro'd') does not describe how live looked for cavern
  creatures. Sub-point on 100 m: the client code applies no distance fade to the bar (FUN_143727270) [P]. The video
  shows bars on creatures far into the ruins, but their exact distance cannot be measured from the frames. Waypoint
  markers in the same view read 87-149 m, but they belong to other objects. So the beyond-100 m behaviour rests on the
  client code. Searched: local forum and wiki dumps (earlier passes); the yt-dlp searches 'landmark game combat 2016',
  'landmark game chaos caverns 2016', 'landmark game monsters caverns' and others; the captions of OQsjg530vik.
- **Server change:** none: keep wild creatures hostile with the bar visible at full health (live behaviour, matches
  the 2026-10-31 fix). Do not set spawn bit +0x1454 0x80 and do not send them as non-hostile until aggro. If a toggle
  is wanted, it defaults to the live behaviour shown here.

### L247. Effect id 0 sent while chopping (client log 2026-10-31)
- **Seen:** the 0.695 client logged "Failed to QueueCompositeEffectAtLocation due to missing effect definition for Id #0!"
  about 150 times during a chopping session (17:22-17:26), so some packet in the chop path (swing, chunk pinata, tree hit
  or fall) carries composite effect 0. **Try next:** find which sender writes a 0 effect id (grep the swing / LootPinatas /
  Gathering senders) and send nothing or the right effect.
- **ADVANCED 2026-11-05 (client map):** Our server is not the sender. Every server PlayAt / PlayOn call site in the
  chop and combat path checks for a non-zero effect id (WeaponCombat.cs:1264, Targeters.cs:165, Field), Gathering and
  LootPinatas send no composite effect, and the server never sends 0x26 sub 0x56 PlayWorldCompositeEffect. That is the
  only server packet whose client case (FUN_142cdfa60 case 0x55) queues without a zero check. The queue FUN_143d576a0
  logs the message. Of its 17 callers, these take ids from client definitions with no zero check: ProjectileManager
  hit effects FUN_1431c7580 (record +0xad0), trail / footprint FUN_14303abe0 (3-bucket queue), PlacedEffect
  FUN_142f8c780, ScheduledAbilityTell FUN_143549a00, ClientAreaRandomEffectProperty FUN_143e12560. Looks like the same
  problem as L227. Merge the two.
- **Server change:** none known. Next: a runtime test on a test copy, a read-only Frida hook on FUN_143d576a0 that
  logs the return address when *param_3 == 0 during chopping (detach cleanly). Then check the matching data row
  (projectile / ability-tell / area-random effect definition) that the server's ability or projectile choice brings
  in.
- **ADVANCED 2026-11-11 (client map, all waves):** New [P]: (1) Two functions log this message: FUN_143d576a0 and
  FUN_143d57a70 (the actor queue). With the wrappers 143d57870 / 57960 / 57b80 they have about 50 callers. (2) The
  L227 candidate is ruled out for our server. FUN_142e978c0 spawns a PropDestructionEntity only when the character's
  IStrings at +0x4960 / +0x4978 are non-empty. The only writer of those strings is the RemovePlayerGracefully
  version-1 branch of FUN_142cdfa60 (annotated part_0065 ~17161). Our PlayerUpdateRemovePlayer sends version 0, so
  FUN_1431697f0 never runs. (3) These callers check for id 0 first: case 1 (both queue calls), FUN_142eb5ff0 (damage
  states), FUN_14332ff40, FUN_142eb1950, and FUN_142e19660 (constant 0x28e4). Still open: unguarded callers live while
  chopping. Main suspect: ProjectileManager hit effects FUN_1431c7580. Its entries are recorded by FUN_1435a14b0
  (reached only through a pointer) with a material / surface id. Tool swings use the held tool's fire mode
  (FUN_14332ff40), so a surface with no hit effect would give id 0 [I]. Also open: ClientProjectile FUN_1436d7260.
  AbilityPlayVfx 0x27/0x19 has no zero check but we never send it.
- **Server change:** none for the id-0 log yet. Next: a runtime test on the test client copy. Put a read-only Frida
  hook on BOTH FUN_143d576a0 and FUN_143d57a70 that logs the return address when *param_3 == 0 while chopping, and
  detach cleanly. Side finding [I]: live probably sent RemovePlayerGracefully v1 (two strings + effect id) for felled
  trees and plants, since 533 *_Destroyed.pdm files exist (trees, plants, loot). Ours only fade out. Merge with L227
  (its candidate is ruled out the same way).
- **CLOSED 2026-11-11 (client map, third pass):** Answer: the id-0 message comes from the client's own loot-bag (loot
  pinata) data. No packet from us causes it, and live would have logged the same thing. Evidence: (1) The user's
  client log (<0.695 install>\Logs\'Landmark PlayClient (Test) (x64).log') has 4,656 of these lines, from
  2026-10-15 to 2026-11-01, across many sessions, not only the 10-31 chop. Every one says 'Failed to
  QueueCompositeEffectAtLocation ... Id #0!', so all come from FUN_143d576a0 and none from the actor queue
  FUN_143d57a70. They arrive in groups of about 2-6 within 60-300 ms, one group every 0.6-0.8 s, which is the harvest
  swing rhythm. (2) Of the ~50 callers, FUN_143126fb0 (part_0086.c ~23081) passes *param_3 to FUN_143d57870 ->
  FUN_143d576a0 with no zero check. Its only caller is the loot-pinata state switch FUN_143126d90. On leaving state 0
  it plays def+0x08; on leaving state 1 (falling) it plays def+0x10. The def is the pinata's +0xF0, set in the
  LootPinata constructor FUN_143122a50 from FUN_1431208e0 (loot particle mapping -> LootParticleDefinition). (3) The
  row reader (part_0086.c ~18799-18819) maps QUALITY_ID +4, CREATION_COMPOSITE_EFFECT_ID +8, MOVING +0xC, LANDING
  +0x10, IDLE +0x14, DEATH +0x18. (4) Resources\LootParticles.txt in the 0.695 install has 5 rows (quality 0-4). Every
  row has CREATION = 0 and LANDING = 0 (MOVING 10578/10904/10905/10906/12752, IDLE 10579/10581/10582/10583/12753,
  DEATH 10591). So each loot bag the client spawns logs the message twice: once at creation, once on landing.
  Chopping, mining and kills all drop bags. Also ruled out this pass: - ProjectileManager hit effects FUN_1431c7580:
  all 6 places that add a hit entry (FUN_1435a14b0, FUN_1435a0570 x4, FUN_1435a1710) skip id 0. -
  CombatPacketAttackProcessed FUN_1433ca930 -> FUN_1433ca4b0 has no zero check, but we never send CombatBase sub 8 (we
  send only 0x0A and 0x0D). - Ability subs 9, 0x0A, 0x19 and 0x21 (FUN_142e1c440 / 1c6a0 / 1bd00 / 0x19 case) have no
  zero check, but we never send them. - ClientProjectile FUN_1436d7260, FUN_14303af00 and FUN_14332ff40 all check for
  id 0. - PlacedEffect is admin-only. L227's candidate was already ruled out on 11-11.
- **Server change:** none. The cause is the client's own data (Resources/LootParticles.txt: CREATION and LANDING
  effect 0 on all 5 qualities) and code (FUN_143126d90 -> FUN_143126fb0, no zero check). Live logged the same thing;
  nothing is missing visually. Do not change the pinata packets. Close L227 together with this lead; its candidate was
  already ruled out.

### L249. The client's selection erase rules (voxdel-a/b/c; Game/BuildingDelete.cs)
- **Need:** exactly which voxels VoxelFarm's op 1 (FUN_143f97df0(core, 1, 1, [origin, origin + (size − 1) voxels + 0.5 dm],
  10) → FUN_142aef6d0 → editor vtable +0x30) changes: the box edges, neighbouring vertex offsets, layer 0 / 2. The server
  erases size voxels per axis and then sends the player its cells, so a difference shows as edge voxels changing once.
- **Try next:** decompile the editor's +0x30, or Frida FUN_1431608c0 on a patched test copy; compare with `cellcompare on`.
- **MOSTLY SETTLED 2026-11-01 (selection-offset.md, workflow wf_a6205152-f54):** the box edges are traced: the client's
  stamp (FUN_1431608c0 + FUN_1440084e0) covers [(G − ½)v, (G + S − 1.375)v] = grid points G .. G + S − 2, one layer
  short of the visible box [(G − ½)v, (G + S − ½)v] on each + face (none at all for S = 1). The server keeps erasing the
  visible box (DeleteMasks, G .. G + S − 1) and its resend of every listed cell corrects the client; a model of the
  client's rule is pinned in SelectionOffsetTests. Still open: the op's vertex rules for neighbouring cubes and layers
  0 / 2 (what changes once on the resend). New Debug lines (BuildingDelete.LogClientCopies) say per cell whether the
  client's "after" version names the server's result; one Delete with Debug on settles the rest. Live's own Delete-key
  erase: L262.
- **STILL OPEN 2026-11-05 (client map):** Nothing new from the client map. FUN_142aef6d0 calls the editor object at
  core +0x60 through vtable +0x30 (op mapped 1→0, 2→1, 4→2, else 3; GetTickCount timing per op), but that object's
  class has no name in the map. The slot-6 candidates I checked (e.g. CMacroTerrainLayer FUN_142aa59b0 returns 0xb)
  are not it. The box edges stay as settled in selection-offset.md. The vertex rules for neighbouring cubes and layers
  0 / 2 are not traced. Best route: one Delete with Debug on (BuildingDelete.LogClientCopies) on the test client; or
  find the ctor that writes the +0x60 editor vftable in the VoxelFarm wrapper and decompile its slot +0x30.
- **ADVANCED 2026-11-11 (client map, all waves):** The editor at core +0x60 is now identified [P]: - FUN_143f94580
  builds the CClipmapView (FUN_142ae4580) at wrapper +0x5a80. It then calls FUN_142af1af0(view, wrapper + 0x55a0),
  which sets view +0x60. - wrapper + 0x55a0 is VoxelFarm::Internal::VoxelFarmImpl's sub-object at offset 21920
  (rtti_695 vftable 14499e550). Its slot +0x30 is FUN_143f9da00. - FUN_143f9da00 maps mode 1-3 and calls
  FUN_1440084e0, the mesh stamp. It builds a VoxelBoxStampMesh (FUN_1440891d0) and voxelises it with FUN_142a88de0.
  That function puts the triangles in three per-axis RTrees, then ray-casts each touched 40^3 cell to set inside /
  surface flags, material and contour offsets. - So the stamp traced in selection-offset.md is confirmed as op 1, and
  the box edges stand. Still missing: which neighbour vertex offsets and which layers (0 / 2) FUN_142a88de0 rewrites
  at the box faces.
- **Server change:** none yet. Next: read FUN_142a88de0's offset / flag writes for cells next to the box faces. Or do
  one Delete with Debug on (BuildingDelete.LogClientCopies) on the test client and compare with cellcompare on.
- **CLOSED 2026-11-11 (client map, third pass):** Answered from the decompile of FUN_142a88de0, the voxeliser that op
  1 runs (FUN_143f97df0 -> FUN_142aef6d0 -> editor slot +0x30 FUN_143f9da00 -> FUN_1440084e0 box branch,
  VoxelBoxStampMesh). Mode: the last argument, 10, reaches FUN_142a88de0 param_10 through FUN_1440084e0 param_9
  (local_230). The material is 0, because FUN_143f97df0 zeroes the editor material at +0x5a8. That makes local_1740 =
  0, which is erase. Flag meanings come from CBufferBlockData::setVoxel FUN_142ab3130: 1/2 = material, 4/8 = contour.
  (1) Rays: each touched 40^3 cell casts 41x41 rays per axis (indices 0..40, loop '< 0x29'). Each axis has a main ray
  plus 5 offset rays. Each main-ray crossing is recorded in the four cubes that share the crossed edge, (u-1|u) x
  (w-1|w) on the other two axes, as long as the index is < 40 in the current cell. The cube at index -1 belongs to the
  neighbour cell, which records it from its own ray 40. So the ring of cubes just outside each box face gets crossing
  data. (2) Inside test: each axis parity scan sets bits 1/2/4 in a 64000-byte mask. A voxel counts as inside when the
  mask is 3 or above 4, so two of the three axes must agree. (3) Vertices: for each cube with crossings, FUN_142aa7f50
  first builds that cube's existing contour geometry from the store and the 'before' copy (FUN_142a9e3a0). It is
  dropped if existing/3 + hits > 64. With exactly one point, the vertex is the hit itself: the axis fraction, and on
  the other axes 1.0 for the u-1 cube or 0.0 for the u cube. With more points the vertex comes from the SVD QEF
  (FUN_142aa2900/3140/37f0/53d0/5700). Each coordinate is clamped to [-1, 2] (DAT_144c412c8 = -1.0f, DAT_144c411a8 =
  2.0) and encoded as floor((v + 1) * 85 + 0.5) (DAT_144c40170 = 85, DAT_144c41158 = 0.5; constants read from the
  0.695 Landmark64.exe .rdata, read-only). The result goes to cell + 0x2ee00 + 3*idx with flag |= 2. Material is not
  touched, so the solid cubes outside the box keep their material and only their vertex moves onto the box face. (4)
  Inside voxels with no crossing: setVoxel is called with flags 8 and material 0xFFFE (offsets to 0, bit 2 cleared),
  then with flags 2 and material 0 (air, bit 1). Inside voxels that have a crossing get only the second call, so they
  end up as material-0 voxels that still have a vertex. (5) Neighbour cells: when any write lands at a local index < 2
  or > 0x25 on an axis, the -1 / +1 neighbour cell on that axis is added to the changed-cell set (param_7,
  FUN_142a83500). That set is what FUN_142aec270 commits and what the client puts in its request. (6) Layers:
  FUN_142a88de0 reads and writes only through the one store it is given (VoxelFarmImpl +0x55a0's data source, vtable
  +0x18 get-cell(key, 1), +0 setVoxel). Every key it builds is level 2 (0x2000000 << 36 = 2 << 60) and has no layer
  field. The commit then lands in the client's edit layer 1 (docs/terrain.md line 155, HandleCellUpdateResponse
  FUN_143f52b60). Op 1 never writes layers 0 or 2. Together with the box extent already settled in selection-offset.md
  (grid points G .. G+S-2), this is the full rule. The cells that change once on the server's resend are the face-ring
  cubes (moved vertices, kept material) and the + face layer.
- **Server change:** Port the client's face rule into BuildingDelete for the server's visible box (G .. G+S-1), or
  first check it against one Delete with BuildingDelete.LogClientCopies plus cellcompare on. The rule has four parts.
  (a) Every cube whose edge is crossed by a box face gets a vertex and keeps its material. One crossing puts the
  vertex on the hit point: the axis fraction, with 0 or 1 on the two other axes. Two or more crossings are solved with
  the QEF (VoxelFarmQef, already ported for TerrainLod), together with the points of the cube's existing contour
  triangles, unless existing/3 + hits > 64. Offsets are encoded as floor((clamp(v, -1, 2) + 1) * 85 + 0.5), and flag
  bit 2 is set. (b) Erased voxels with no crossing: offsets set to 0, bit 2 cleared, then material 0 with bit 1 set.
  (c) Erased voxels that do have a crossing keep a vertex with material 0, so they are vertex-only voxels. (d) A
  neighbour cell goes into the resend set when a write lies at local index < 2 or > 37 on that axis.

### L259. Creature props in Play Mode (workflow wf_0767b6c7-642, 2026-10-31)
- **Built [I strong]:** creature spawners hidden while their site plays (CreaturePropsHideInPlayMode, default on;
  forum 2016-06-24 #161 / #162 "vanish in Play mode", 2016-05-13 wrap-up "reappear" in Edit Mode, the 2016-05-19
  "statue" request); story creatures face their prop's rotation [I, P4715].
- **Open:** did owners / builders in build mode still see spawners during Play Mode (L20-a: the reports don't say)?
  A Story Node bubble / question / emote spoken for a creature uses the spawner's guid for viewers without the creature
  as a full entity — they get no bubble now; another carrier? Does removing the prop close its open settings window
  (L20-d)? Live dropped placed NPCs to a lower floor (#161) where we snap ±2 m. PlayerUpdate 0x22
  SetSpawnerActivationEffect stores entity +0x14b0 (no reader found).
- **ADVANCED 2026-11-05 (client map):** [P] SetSpawnerActivationEffect is 0x26/0x22. FUN_142cdfa60 case 0x22 looks up
  the entity (FUN_142f85390) and calls setter FUN_142d4cd20 (+0x14b0 = u32). Scans for +0x14b0, [0x296] and int index
  0x52c find no reader, so the field is write-only in 0.695 and sending it changes nothing. [P] Settings window
  (L20-d): the remover's own client closes it. FUN_142fb6740 sends PropPickUpPacket (0xED/5) or PropDeletePacket
  (0xED/7), then fires GameEvents:OnCloseInstancedGameSettings itself. What other viewers' windows do when the prop
  goes is not traced. Still open: whether owners / builders saw spawners in Play Mode; the bubble carrier for viewers
  without the creature entity; live's lower-floor drop. Try 2016 Play Mode videos and forum 2016-06-24 #161.
- **Server change:** none (no need to send SetSpawnerActivationEffect)
- **ADVANCED 2026-11-11 (client map, all waves):** Bubble carrier, now answered [P]: DisplayPropText FUN_142f859b0
  (reached from the 0x26 dispatcher FUN_142cdfa60 and Lua Prop FUN_1435fb740) looks the guid up in the client entity
  hash (entity manager DAT_1454311c8+0x31e60, 0x1003 buckets, guid at +0x2b0). Types 4/5 draw a bubble only over a
  found entity (FUN_142ebfcb0). Type 5 falls back to a chat line, bare text when the entity is missing. There is no
  position field and no other carrier, so a viewer without the entity cannot get a bubble. Settings window (L20-d),
  other viewers [P]: OnCloseInstancedGameSettings has only two callers. One is the remover's own FUN_142fb6740. The
  other is HandleGameRecipePacket FUN_1434e9210 (InstancedGamePropRecipePacket 0x10D sub 4), which closes the window
  when the packet's guid equals the default guid DAT_14546b1b8. Removing an entity closes nothing by itself.
  SetSpawnerActivationEffect: write-only (first pass). Still open: did owners/builders see spawners in Play Mode? Wiki
  Starting Location ('only visible in Play Mode when the Build Mode UI is shown') suggests a server rule per viewer,
  but no spawner page says so. Also open: live's lower-floor drop (#161). Next: a 2016 Play Mode video where the owner
  has the build UI open near creature spawners.
- **Server change:** Send story bubbles / emotes with the spawned creature's guid, never the spawner's. Viewers
  without that entity get only the type-5 chat line, as on live. When a creature prop is removed, send 0x10D sub 4
  with the default guid to the other players who have that prop's settings open, so their window closes.
- **CLOSED 2026-11-11 (client map, third pass):** All remaining parts answered. (1) Did owners / builders in Build
  Mode see spawners during Play Mode? No; live hid them for the builder too. Source: video 4mFgp7Rzh-k, 'Landmark
  Scripting NPC's on Build Site for Dungeon' (uploaded 2016-04-15), frames read at 960 px. The last button of the
  build bar shows pause while the site plays and play while it is in Edit. At 724 s, 728 s and 758 s the site is
  playing with the build tray open (Build Mode UI shown). The doorway shows only the spawned 'Shadow Assassin' with a
  red hostile nameplate and health bar, and at 740 s it attacks; no statue. At 764 s, after switching to Edit (button
  shows play), the same doorway shows the spawner statue: white label 'Shadow Assassin' and the blue role disc. At 770
  s the client shows 'Areas are currently not visible. Toggle visibility in the build site dropdown.' At 776 s there
  is a 'Shadow Master' statue label. At 3420 s (Edit) the props are labelled 'SHADOW KING 5938' and 'Electricity Mote
  Emitter_2434'. At 2820 s and 3660 s (Play) only live creature names appear. So spawners vanish for everyone in Play
  Mode, including the builder with the build UI open, and come back in Edit Mode. This fits forum 2016-06-24 #161/#162
  and the 2016-05-13 wrap-up. (2) Live's lower-floor drop is a clearance rule [I, player measurement].
  design/forum/patches/2016-10-10-58022-game-update-11-october-2016.md:720 (post #65, Zaxzia, 13 Oct 2016) says an NPC
  needs at least 14 voxels of clearance (5.6 m at 0.4 m per voxel, docs/terrain.md:91). It spawns on the highest floor
  with that clearance. Failing that, it takes the nearest space BELOW with that clearance. Failing that, it is moved
  sideways or spawns inside the voxels. The June report
  (design/forum/patches/2016-06-15-57451-update-notes-june-16-2016.md:1846) shows the same: in a one-story house the
  NPC drops to the next level down, which was 'known to happen', even when raised to the ceiling. (3) Bubble carrier
  (FUN_142f859b0, entity hash only) and the settings window (0x10D sub 4 with the default guid, FUN_1434e9210) were
  already answered on 11-11. SetSpawnerActivationEffect is write-only (FUN_142d4cd20, +0x14b0).
- **Server change:** (a) Keep CreaturePropsHideInPlayMode, and apply it to EVERY viewer, including the owner and
  builders with the Build Mode UI open. Show the spawner props again when the site returns to Edit Mode (video
  4mFgp7Rzh-k 724-776 s). (b) Replace the ±2 m ground snap for spawned story creatures with live's clearance rule,
  behind a setting that defaults to live. From the spawner's spot, use it if there are at least 14 voxels (5.6 m) of
  air above the floor. Otherwise use the nearest floor below with at least 5.6 m of clearance. Otherwise offset
  sideways to the nearest spot with that clearance. Otherwise spawn in place. (c) As on 11-11: send story bubbles /
  emotes with the spawned creature's guid, never the spawner's. When a creature prop is removed, send 0x10D sub 4 with
  the default guid to the other players who have its settings window open. Never send SetSpawnerActivationEffect.

### L185. Player Studio: live's approval / rejection counts, reviewer rules, staff queue (audit-wiki-gaps.md gap 10)
- **PARTLY CLOSED 2026-10-26 (phaseE2-social, best evidence; built b0c86c6; phaseE3-stale.md §3):** the counts were server data (no client text / packet / table, no dev post, wiki "enough players"); 3 / 3 stays ours (PLAYER_STUDIO_APPROVALS / _REJECTIONS). The wiki's last rule is built: reviewers whose rejections staff overturned get no more reviews (PLAYER_STUDIO_REVIEWER_OVERRULES, default 1). Archived Player Studio FAQ: new lead (Wayback blocked). Still open: the archived Player Studio FAQ (live's counts) — new lead L209.
- **Reasons built 2026-10-18 (leadsfix 1104357):** the staff queue shows the peers' verdict codes ("Rejected for: …"; type names [I] from the 18 Jun 2014 notes). **Still open:** live's approval / rejection counts (ours 3 / 3) and subtype names. Try next: archived Player Studio FAQ pages.
- **Need:** how many peer approvals / rejections decided a product on live, who could review, and how the staff queue
  after a rejection worked.
- **Known:** wiki Player Studio: reviewers had spent "a minimum of 1000 Daybreak Cash"; the creator's name does not
  appear; "If an item is rejected, it will then be queued for review by staff" [W]. Server today: anyone but the
  creator reviews, the review copy names the creator, enough rejections set Rejected with no staff step
  (Commerce.cs:993-1012, 1099-1104).
- **Searched (2026-10-18, wiki-gaps audit):** wiki Player Studio / Showcase.
- **Try next:** forum and dev posts on Player Studio review thresholds; the review popup's client texts.
- **STILL OPEN 2026-11-05 (client map):** Only the part about live's approval / rejection counts is still open, and it
  is tracked as L209. The rest was closed and built in b0c86c6 (reviewer overrule rule) and 1104357 (staff queue
  reasons). The client map has no Player Studio review code. Only the enable_showcase console variable (141d28290)
  appears, with no threshold, text or packet. So the counts were server data. Best other sources: the archived Player
  Studio FAQ (archive.org, through the user-run browser path, never agents), forum archives in design/forum, and
  2014-2016 patch notes.
- **Server change:** none (PLAYER_STUDIO_APPROVALS / _REJECTIONS stay 3 / 3 until L209 finds live's numbers)
- **CLOSED 2026-11-11 (client map, all waves):** Every part the client can answer is closed and built. The only open
  item, live's approval / rejection counts, is already its own lead, L209. [P] The client has no review counts. Its
  whole review path is request / reply / submit: FUN_143250b00 (GetProductForReview 0x45/0x40), FUN_1432704a0
  (SubmitProductReview 0x45/0x43; admins use 'appgamecommerce product approve/reject'), and FUN_1433db240
  (GaqItemMarketplaceItemReviewRequest, the pending-review count). It has no threshold constant. [P] The staff step
  after a rejection is real. The mail row builder FUN_143639de0 picks the text by flag: 0x20 RejectedItem, 0x10
  AcceptedItem, 0x40 CSReviewItem, otherwise PeerReviewItem. Our server already sends these (Commerce.cs:137 and
  :1089, docs/commerce.md:161-162). The design/forum Player Studio threads have no peer-vote counts. They only say
  approval was not instant and that putting an item up for review cost 100 SC.
- **Server change:** none (PLAYER_STUDIO_APPROVALS / _REJECTIONS stay 3 / 3. Live's numbers are tracked in L209)

### L196. Observer-sync leftovers (auditobserver 2026-10-21; details docs/observer-sync.md OL-1..OL-6)
- **PARTLY CLOSED 2026-10-26 (phaseE2-social; built b0c86c6; phaseE3-stale.md §3):** OL-1 tag = guild alias = guild name (Guild.Rename sends the name as alias; SetTag is search keywords) → 0xDF + full character + GuildData alias (Social/GuildTags). OL-2 State_Dead follows state bit 7 every frame (FUN_142eb1950 → FUN_142ea9ef0) → Delta bit 7 to others / newcomers, cleared on revive (DeadBodies, DEAD_BODIES_VISIBLE; two-client check pending). OL-3 full character without temporary buffs. OL-4 preview setup kept and sent first. OL-5 / OL-6 match (no client channel). Combat states: best evidence, kept. Still open: OL-2's two-client check (TESTING-NEEDED) and the dead player's own death pose — new lead L208.
- **Need:** (1) guild tag under names — live showed it (hotfix P1525); client packet 0xDF {u64, string} →
  FUN_142cdf330 → entity +0x21a8, full-character string 3, DisplayPlayerGuildNames option; what live put in it is
  unknown; (2) a dead player's body on other screens (remote knocked-out handler FUN_142ead890 is empty); (3) calculated
  stats in the full character possibly sticking on observers after a buff; (4) build-preview setup for walk-ins;
  (5) mining dust / crafting-station-in-use visuals for observers; (6) short combat states for late arrivals [I].
- **Try next:** see docs/observer-sync.md per item; 2016 videos for (1) (2) (5).
- **ADVANCED 2026-11-05 (client map):** Code side unchanged since the 2026-10-26 partial close (b0c86c6). OL-1, OL-3
  and OL-4 are built [P]; OL-5 and OL-6 match (no client channel). OL-2's mechanism is [P]: FUN_142eb1950 ->
  FUN_142ea9ef0 reads state bit 7 every frame. Two things are still open: (1) OL-2 as a runtime check only, the
  two-client look already listed in TESTING-NEEDED (test client TestPlayer2 next to TestPlayer); (2) the dead player's own
  death pose, tracked as L208. The new client map shows no other observer path for mining dust or crafting-station
  use.
- **CLOSED 2026-11-11 (client map, all waves):** All six observer items now have an answer from the client or are
  already built. OL-1 guild tag: 0xDF handler FUN_142cdf330 (hand: reads the entity GUID and tag string and sets it),
  built b0c86c6. OL-2 dead body: State_Dead follows state bit 7 every frame, FUN_142eb1950 -> FUN_142ea9ef0 [P];
  DeadBodies is built. OL-3 and OL-4 built [P]. OL-5: ResponseObserved FUN_143166bd0 maps construction actions 0-6 to
  an edit effect only. The full client map shows no observer dig or station-in-use path, so this matches. OL-6 matches
  (no client channel). Only two things are left, and both are tracked elsewhere: the two-client look
  (TESTING-NEEDED.md line 150, 'a dead player's body lies down on another client') and the dead player's own pose
  (L208). Neither is a question for this lead.
- **Server change:** none (DeadBodies / GuildTags already built). The runtime check stays in TESTING-NEEDED.md line
  150 and the local death pose stays in L208.

### L214. Fold the 0.695 input fixes into trace.py / uimap.py, refresh coverage_695 statuses (phaseE2-families.md NL1)
- **2026-10-26 (phaseE4-seen.md F4 / F5):** more scanner misreadings: the wrong byte is read as the sub for Activity and Groups, SkillAdminPacketEcho gets the wrong opcode, CountryCodes 0x15 reads "handled" when it reaches the commerce default branch. opcode_stats.tsv mixes three numbering eras (0.589, the old gateway translation, native 0.695), so its "default branch" table can never empty: start a fresh counter (L233).
- **PARTLY CLOSED 2026-10-26 (E3 housekeeping; phaseE3-stale.md §3):** parts 1-3 were folded into trace.py / uimap.py at 07:51 and the outputs regenerated. Part 4: re/tools/coverage.py now reads `if (sub == X)` / `sub != X` / `.Body[0] == X` tests, constants with a comment before the separator, fully qualified handler attributes, raw routes (WorldEditing 0x10C), sub constants passed to Build / Send / Begin, class-qualified constant names, and stack opcodes at vftable +8 / +0x10; re/out/coverage_695.md, trace/families_695, REACHABLE-GAPS-695.md and ui_server_map_695.md are regenerated (0 UI gaps). Still open: the two 0.695 classes coverage_695.md lacks (PlayerUpdatePacketMobMovement, SetSpawnerActivationEffect), classes whose sub is written by their own serializer (Groups 0x2B reads as sub 1 for all 15), raw-byte senders (SendRaw, e.g. WorldEditing PlayEffect 0x10C/8), and part 5 (luabind_695 gives UnFollowCreator the placeholder vtable FUN_14324ff60, so it shows as 0x37).
- **Need:** trace/families_695 (and anything reading it) to show real 0.695 evidence: (1) trace.py must not read the
  0.589 re/out/messages.tsv in 0.695 mode as-is — keep the coverage_695 opcode and map case functions through
  trace/0695/functions.tsv (or build a messages_695.tsv from re/out/agent_coverage_e/sd_695.tsv); (2) UI corpus =
  re/as3 overlaid by re/as3_695 per window; (3) re/out/ui_server_map_695.md rebuilt on that corpus with
  luabind_695 / coverage_695 and without the 70-character cut; (4) re/out/coverage_695.md statuses are from before the
  2026-10-17 native renumbering ("sub NOT handled" for 0x45/0x37, 0x40, 0x32, 0x10D/0x16, 0xF9/0x45-0x46, 0x117/1 …,
  all handled today) and it misses two 0.695 classes (PlayerUpdatePacketMobMovement, SetSpawnerActivationEffect) and
  the opcode of 32 S→C classes; (5) luabind_695 attributes a vtable a native only returns as a placeholder
  (FUN_14324ff60 → UnFollowCreator). trace/UI-AUDIT.md inherits (4) (e.g. RequestAllCellsForClaim "handled", NL2).
- **Searched:** re/tools/trace.py:20-30, 185-215, 322-336; re/tools/uimap.py; re/out/messages.tsv,
  ui_server_map_695.md, coverage_695.md; both installs' UI folders.
- **Try next:** apply the replacements in re/out/pe2_families/trace695.py / uimap695.py to the tools (they are plain
  string patches), regenerate trace/families_695 + FAMILIES_695.md, re-run coverage.py-for-695 against today's server,
  then `python re/tools/famdiff.py --raw` should equal the corrected run.
- **ADVANCED 2026-11-05 (client map):** Tool work, not client logic, but the client map settles two open parts. Part 5
  [P]: FUN_14324ff60 sends PacketInGamePurchaseCommerceRequestAccountStore 0x45/0x37. UnFollowCreator is FUN_1432706c0
  (0x45/0x36), so luabind_695's attribution is wrong. The two missing classes [P]: PlayerUpdatePacketMobMovement
  registers as 0x26/0x72 (FUN_1434c7d50 → registry FUN_1434c7940). SetSpawnerActivationEffect is 0x26/0x22, case 0x22
  of FUN_142cdfa60, setter FUN_142d4cd20 → entity +0x14b0. Still to do: coverage.py handling of serializer-written
  subs (Groups 0x2B) and raw senders (SendRaw), then regenerate.
- **Server change:** none (repo tools: fix luabind_695 UnFollowCreator → 0x45/0x36 and add the two classes to
  coverage_695)
- **CLOSED 2026-11-11 (client map, all waves):** Answered: this is repo-tool work. The client-side facts it needed are
  all in the client map now. - Part 5 [P]: FUN_14324ff60 sends PacketInGamePurchaseCommerceRequestAccountStore
  0x45/0x37. UnFollowCreator is FUN_1432706c0 (0x45/0x36). - Missing classes [P]: PlayerUpdatePacketMobMovement is
  0x26/0x72 (FUN_1434c7d50). SetSpawnerActivationEffect is 0x26/0x22 (case 0x22 of FUN_142cdfa60). - Groups 0x2B subs
  [P]: written by each class constructor, not read from the serializer: Invite 1 (FUN_142de6110), Join 2
  (FUN_142de61e0), SetGroupDescription 9 (FUN_142de63d0), RemoveInvitation 0x17 (FUN_142de6350), AcceptTeleport 0x26
  (FUN_142de7a90). The full receive set is the switch in FUN_142deaa10 (functions-hand.tsv). - What is left is
  coverage.py and the regeneration, not a question about the client.
- **Server change:** none. Repo tools: luabind_695 UnFollowCreator → 0x45/0x36. Add PlayerUpdatePacketMobMovement
  0x26/0x72 and SetSpawnerActivationEffect 0x26/0x22 to coverage_695. coverage.py should take Groups subs from the
  constructors / FUN_142deaa10 cases and handle SendRaw senders (WorldEditing 0x10C/8). Then regenerate
  coverage_695.md, trace/families_695, FAMILIES_695.md and ui_server_map_695.md, and check that famdiff.py --raw
  matches.

### L218. Where ClaimsPacketSetSupplementalData's 25 indices would be read (phaseE3-stale.md N-S1; low priority, unreachable sender)
- **Need:** the S→C or claim-entry field that a 0-24 supplemental index addresses (the claim record carries only 5
  "supplemental" strings, Claims.cs:1097-1101), to name what the admin tool would have set.
- **Searched:** decompile grep "Supplemental" (only the class's ctor / dtor / three senders and the id table
  FUN_1434bc510); text tables; LandmarkEmu.
- **Try next:** the serializer slot of the ClaimsPacketSetSupplementalData vtable (find the vtable that holds
  FUN_142db2270), then the claim-entry offsets near +0x48..+0xa8 for a 25-element array.
- **ADVANCED 2026-11-05 (client map):** One index is now placed [P format match, I mapping]. The only sender the
  client can reach is the template chain: FUN_1431105c0 builds one 'name^guid^count' string per prop ('%s^%llu^%d')
  and sends it with index 0xF (FUN_142dd0510). The admin-site banner FUN_142dc7540 reads the 5th supplemental string,
  claim entry +0xa8, through FUN_142db82e0. That function splits on '^' (0x5e) into
  ClaimDialogs.AdminClaimContributors rows {name, ContributorGuid, VoxelCount, VoxelPercentage}. So index 15 = the
  contributors list (+0xa8). The other four strings (+0x48 / +0x60 / +0x78 / +0x90) are WinnerCompetitionName /
  ClaimName / Description / Date, but which of indices 0-24 set them was chosen by live's admin tool and is not in the
  client. The sender is unreachable on retail (vtable +0xB0 = FUN_142b21000 returns 0). No other source is likely:
  only live admin-tool data would show it.
- **Server change:** none (optionally a comment at Claims.cs:1150 that supplemental index 15 = the contributors
  string, 'name^guid^voxelCount')
- **CLOSED 2026-11-11 (client map, all waves):** Answered from the client [P]. I scanned Landmark64.exe byte by byte
  for E8/E9 calls, RIP-relative LEAs and 64-bit pointers. The two senders that take any index 0-24, FUN_142dd1e50
  (string value) and FUN_142dd1f90 (guid value), are never referenced: the only hits are their .pdata/unwind entries.
  Both also check vtable +0xB0 (FUN_142b21000, which returns 0 on retail). The only sender the 0.695 client ever
  reaches is FUN_142dd0510. Its single call site is 0x14311095b inside FUN_1431105c0, the template contributors string
  '%s^%llu^%d', and it always sends index 15. On the read side, the client never sees an index. It reads the 5
  supplemental strings from the claim entry (+0x48/+0x60/+0x78/+0x90/+0xa8). Index 15 is the contributors string at
  +0xa8 (FUN_142dc7540 -> FUN_142db82e0, rows of ClaimDialogs.AdminClaimContributors). No 25-element array exists on
  the client. So the only index the server has to map is 15 -> the 5th string. Indices 0-24 apart from 15 came only
  from live's admin tool, which no 0.695 client code can send.
- **Server change:** Claims.cs ~1150: map only SetSupplementalData index 15 to the 5th supplemental string
  (contributors, 'name^guid^voxelCount', the one ClaimDialogs.AdminClaimContributors reads). Log any other index and
  ignore it, since no 0.695 client sends one. Add a comment citing FUN_142dd0510 (call site 0x14311095b) and that
  FUN_142dd1e50/FUN_142dd1f90 have no callers.

### L229. Character select loads one outfit model with "[RACE][GENDER]" in its name (phaseE4-clientlogs.md F4)
- **Need:** which packet field gives the character-select actor an unexpanded model name (Founder chest, one Anniversary chest; 6 times on 10-21). The real model loads 4 s later, so probably nothing shows.
- **Try next:** compare the character-list equipment block with the in-world one for those two items.
- **ADVANCED 2026-11-05 (client map):** [P] For the selected character, the race comes from character payload Race
  (+0x2c). It is copied to the summary +0x44 (FUN_1430b4d80), then the UI row (FUN_1430bb290), then scene +0x34, with
  gender at +0x30 (FUN_1430c3b60, default 1/1). FUN_1430c11d0 resolves the tokens with those values. The server fills
  Race and Gender (LoginHandler.cs ~168-180), and that model resolves correctly. [P] The failing load belongs to a GUI
  model: the warning is in GuiModelManager FUN_1434b0a90. GuiModelManager vfunc FUN_1434b5100 resolves attachment
  names with race/gender taken from its request struct (+0x80 / +0x84, not from the character). A request with those
  unset leaves [RACE] in the name (FUN_143b89e80). Still missing: which UI element creates that second GUI model
  request and who fills +0x80 / +0x84. Next step: callers of FUN_1434b5100 / FUN_1434b0190 from the Scaleform GuiModel
  binding.
- **Server change:** Optional: the login server expands [RACE][GENDER] itself in WornAttachments (LoginHandler.cs:123)
  using the character's race and gender. That makes the unresolved name impossible whatever the GUI request carries.
  The world path needs nothing.
- **CLOSED 2026-11-11 (client map, all waves):** [P] The unexpanded name is the character-select GUI model's
  attachment request, which carries race = gender = -1. The CharacterSelectManager constructor FUN_1430b7f40 builds
  its CharacterCustomizationData at +0xf0 with FUN_143b7b370, which sets +0x80/+0x84 (manager +0x170/+0x174) to
  0xffffffff. FUN_1430c1560 copies the current race/gender into it (FUN_1430bccf0) only when the selected guid +0x18
  equals DAT_1454500a8, the 'no character / create' sentinel. When an existing character is selected (FUN_1430c3b60
  sets only +0x30/+0x34), the fields stay at -1. FUN_1430c1560 then calls FUN_1433fb560 -> GuiModel vtable +0x80 =
  FUN_1434b5100 (rtti_695 slot 16) with param_3 = manager+0xf0 and param_4 = manager+0x178. +0x178 is the
  CharacterAttachmentData list (0x198 bytes each), copied per guid from +0x208 (FUN_1430bb450). FUN_1434b5100 resolves
  each name with FUN_143b89e80(race=-1, gender=-1), which leaves [RACE][GENDER] in it. Packet field: the
  character-list per-character attachment model names (server LoginHandler.cs:122-130 WornAttachments, built by
  Cosmetics.cs:41). The 3D actor resolves them correctly through a different path. This is a client quirk, so live
  showed the same warning if it sent token names.
- **Server change:** Optional, harmless: in LoginHandler WornAttachments, expand [RACE][GENDER] with the character's
  race/gender before sending, so the GUI model's -1 race/gender has no tokens left to resolve. The world path needs
  nothing.

### L232. Restore the Game Action Queue at login (phaseE4-seen.md NL1, F1)
- **Need:** whether live sent ListNotifications back at login and what each Data type carries. Friend requests are resent since 2026-10-26 (d4d0ec4); group invites (keyed by session, Groups.cs:100) and trade invites are not.
- **Try next:** key group invites by guid and resend them at entry; trace the trade invite's queue entry.
- **ADVANCED 2026-11-05 (client map):** [P] The client accepts a server-sent ListNotifications (0x01 sub 1) and
  rebuilds the popups. GameActionQueue::HandleNotificationPacket FUN_1433e3bf0 (from FUN_142d1ccf0) reads it with
  FUN_1433d7110. FUN_1433e4730 then switches on Data type: 2 group invite, 3 group approval, 4 friend invite, 6 guild
  invite, 7 trade invite, 9 marketplace review. Data fields [P] (wire order from FUN_1433d6140): u64 id, u32 type, u32
  mode, u64 sender guid, name, u64 (+0xc8), name (+0xd0), u64 (+0x180, the guild id for type 6), u64 (+0x188), u32
  (+0x190). - Type 2 (FUN_1433d8160) keeps +0x188 and shows 'GAQRaidInvite' when +0x190 != 0, else 'GAQGroupInvite'. -
  Type 3 compares +0x188 with the local group guid. - Mode (FUN_1433d7a80): 1 = new (the popup is shown), 2 = normal,
  3 = hidden. The client sends the same packet at UI shutdown, so the round trip is built in. Whether live actually
  sent it at login is server-only; try 2016 videos showing a relog during a pending invite.
- **Server change:** At world entry, send the player's pending group and trade invites again: either resend the
  original invite packets or send one S→C ListNotifications using the type 2 / 7 Data layout above (mode 1). Key group
  invites by guid instead of by session (Groups.cs:100).
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task. The client has the full save and restore round
  trip [P]. At GUI shutdown (FUN_142cd8e80, which runs GuiOnShutdown) it calls FUN_1433f8870 → FUN_1433dd0d0 →
  FUN_1433dd0e0. That function packs every queue entry in state 2 or 3 (normal / hidden; a state-1 'new' entry is not
  sent) into a ListNotificationsPacket (op 1 sub 1) and sends it to the server. The same packet sent S→C is read by
  GameActionQueue::HandleNotificationPacket FUN_1433e3bf0 → FUN_1433e4730, which rebuilds the items: type 2 group /
  raid invite, 3 group approval, 4 friend, 6 guild, 7 trade, 9 marketplace review (Data layout as in the 11-05 note).
  The client has no other reader or keeper of this list. So the server is the store, and it sends the list back on the
  next entry. Today the server only logs the C→S packet (InteractionHandler.HandleNotification, sub 3
  UpdateNotification).
- **Server change:** 1) Read the C→S Notifications sub 1 ListNotifications at UI shutdown and keep it per character,
  minus entries that have expired or been answered. 2) At world entry, send one S→C ListNotifications (op 1 sub 1,
  0x198-byte Data records, mode 2) with the kept entries, plus group invites (type 2, +0x188 group guid, +0x190 raid
  flag) and trade invites (type 7) that are still valid. 3) Key group invites by guid, not by session (Groups.cs:100),
  so they survive a relog. 4) Drop an entry when the client sends UpdateNotification state 4. Friends (resent since
  d4d0ec4) and guilds (resent through the invitation list) stay as they are.

### L233. A fresh opcode statistics counter (phaseE4-seen.md F4 / NL3)
- **Need:** server-data/worlds/dev/opcode_stats.tsv holds 0.589, translated and native traffic since 10-15 (e.g. 0D010D10, 0D011500, 45003600, 45003F00, Claims 0xE3); other translation artefacts (Mail 0x1004, InGamePurchase 0x1030).
- **Try next:** keep the old file as opcode_stats-pre0695.tsv and let the server start a new one at the next deploy.
- **STILL OPEN 2026-11-05 (client map):** This is server housekeeping, not a client question. server-data/worlds/dev
  holds only opcode_stats.tsv (1.5 MB, last written Nov 1); there is no opcode_stats-pre0695.tsv yet. The writer is
  Network/OpcodeStats.cs (merges once a minute; also listed in LandmarkLocal.Core/WorldDataLinks.cs). No other source
  is needed: it just has to be done at the next deploy.
- **Server change:** At the next deploy, rename the old file to opcode_stats-pre0695.tsv so OpcodeStats.cs starts a
  fresh native-0.695-only file. Optionally add a version header or start date to the file.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task, with no client question. Checked 2026-11-11:
  server-data/worlds/dev still holds only opcode_stats.tsv. There is no opcode_stats-pre0695.tsv yet, so the file
  still mixes 0.589, translated and native traffic. The writer is Network/OpcodeStats.cs, which merges the counts once
  a minute.
- **Server change:** At the next deploy, rename server-data/worlds/dev/opcode_stats.tsv to opcode_stats-pre0695.tsv,
  so that OpcodeStats.cs starts a fresh file with only native 0.695 traffic. Optionally, OpcodeStats.cs writes a
  header line with the client version and start date.

### L235. Exact resolution covers 8 % of virtual call sites (phaseE4-vtables.md L-V2)
- **Need:** exact packet → method chains for the other ~89,000 sites (receivers are parameters, list or listener entries). Only needed for exact chains.
- **Try next:** pass argument types into callees.
- **STILL OPEN 2026-11-05 (client map):** This is a static-analysis tooling gap, not something the client lacks or
  that lives on a server. The client map labels 29,671 vtable-slot functions and gives each function a class in
  functions-map.tsv, but it does not resolve call-site receivers. Exact packet -> method chains for the remaining ~89
  k sites still need call-site argument -> callee param_N typing (infer.py) and container element types taken from
  Array / HashList template names. The client map's per-class labels could seed that typing. phaseE4-vtables.md §1
  already bounds the result, so this is only needed for exact chains.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: an analysis-tooling task, not a question about the client
  or live. - The client map labels 29,671 vtable-slot methods by class (functions-map.tsv, rtti_695.tsv), but
  decomp_annotated_695 does not resolve indirect calls: 0 of 283 '(**(code **)' calls in part_0100.c carry a target
  note. - phaseE4-vtables.md section 1 already bounds every packet -> method chain the server needs. To get exact
  chains for the remaining ~89k sites: type call-site arguments into callee param_N (infer.py), seeded with the client
  map's class labels and the element types from Array / HashList template names.
- **Server change:** none (tooling task: extend infer.py with argument -> parameter typing seeded from
  functions-map.tsv owner classes)

### L236. Function-pointer calls not through a vtable or a PTR_ global (phaseE4-vtables.md L-V3)
- **Need:** ~9,800 `(*(code *)expr)(...)` sites (fields, parameters, table entries: listeners, callbacks) are unresolved.
- **ADVANCED 2026-11-05 (client map):** The client map gives all 236,307 functions a system and a one-line summary
  from the decompile itself, without the call graph (trace/0695/client-map/README.md: parse/seed/classify). A function
  reached only through a (*(code*)expr) site is therefore no longer invisible. If it touches the server (packet class,
  send, handler) it shows in the 21,767 hand summaries and can be found with leads.py grep. Initialisers that store
  code pointers (e.g. AS3 thunk tables) are labelled with that code's system. Still missing: the exact target of each
  of the ~9.8k sites (fields, parameters, listener tables). Only needed for exact packet-to-method chains, since the
  phaseE4-vtables upper-bound walk plus the full map already bound it.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: the server-facing part is covered, and the rest is a tool
  task. Measured on re/decomp_annotated_695 (non-PTR_ (*(code*)...) sites): 9,295 sites in 3,540 functions. - ~2,787
  call a local object's own vftable copied into that local in the same function. Most are IString release, slot 2.
  They can be resolved statically. - ~2,089 are slot-0 calls on an object held at +8, taking (self, flag, size)
  arguments. That looks like an allocator interface [I]. - The remaining ~4.4k are field, parameter and listener
  callbacks. 1,445 of them are in third-party libraries and 1,033 in the UI framework. - Every packet sender or
  handler has a hand summary however it is reached (leads.py grep). Dispatchers are switch / registry based (e.g.
  FUN_142cdfa60, FUN_142deaa10), so no server packet chain depends on these sites.
- **Server change:** none. Optional repo tool: resolve the local-vftable release sites (~2.8k) and the +8 slot-0 sites
  (~2.1k) automatically. Only needed for exact method chains.

### L238. Data read only by 0.695-new functions (phaseE4-constants.md E4-C2)
- **Need:** the 3,013 0.695-new functions have no 0.589 partner, so their data values cannot be compared. Read them only when a trace of a new system needs them.
- **ADVANCED 2026-11-05 (client map):** This is a standing 'read on demand' lead, not a question. The client map now
  gives per-function summaries for all 236,307 functions, including the 3,013 that are new in 0.695, so the data a new
  system uses can be found by function. Their .data/.rdata values can be read on demand straight from Landmark64.exe
  with pefile (image base mapping), as done here for PTR_s_Placeholder_14520f1e0 (L220). There is still no 0.589
  partner to compare against; values should be read per system trace when needed.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: this is a server-side process rule, not a question about
  the client. The 3,013 functions new in 0.695 have no 0.589 partner, so there is nothing to compare against. All of
  them now have summaries and names (trace/0695/client-map/functions-names.tsv, re/decomp_annotated_695/by-system), so
  the data a new system reads can be found by function. Its .data/.rdata values can be read straight from
  Landmark64.exe with pefile (VA - ImageBase -> file offset), as done for PTR_s_Placeholder_14520f1e0 (L220) and again
  here for DAT_144701098 = 10489.0 and DAT_1447010a8 = 10495.0 (L227).
- **Server change:** Answered: server task. Each per-system trace or rewrite that uses a 0.695-new function reads that
  function's constants from Landmark64.exe with pefile when needed and cites the address. No standing work.

### L239. Player Studio reviewer overrules counted retroactively (phaseE4-logic.md F11)
- **Need:** a rejection counts as overruled when its product is listed with fewer approvals than the current PlayerStudioApprovals, so raising that setting (or staff listing a resubmitted product) turns old rejections into overrules and, with the default allowance 1, bars those reviewers for good.
- **Try next:** store a "listed by staff" flag on the product at the staff decision (character and commerce databases: a migration in each) and count only those.
- **ADVANCED 2026-11-05 (client map):** The client proves staff and peer reviews arrive on separate paths.
  FUN_1432704a0 checks the admin flag at +0x388. Peers send PacketInGamePurchaseCommerceSubmitProductReview 0x45/0x43;
  admins instead run the console command 'appgamecommerce product approve|reject %llu' [P]. So the server always knows
  the moment a staff decision is made and can record it. Live's counting rule itself is server-side and not in the
  client; the wiki Player Studio page is the only rule source ([W] in StudioRules.cs).
- **Server change:** Record a StaffDecided / ListedByStaff flag on the product wherever staff approve (psreview, and
  the live command 'appgamecommerce product approve' if it is routed). Add it as a migration in the character and
  commerce DBs. Count a rejection as overruled only for staff-listed products. Then raising PlayerStudioApprovals or a
  staff relist after an approvals reset no longer bans old reviewers.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task. This is a rule in our own server, not a client
  question. The client side is already proven [P]: FUN_1432704a0 checks the admin flag (+0x388). Peers send
  PacketInGamePurchaseCommerceSubmitProductReview 0x45/0x43. Staff instead use the console command 'appgamecommerce
  product approve|reject %llu'. So the server always sees the staff decision as a separate event and can record it.
  Live's counting rule is server-side. The only rule source is the wiki Player Studio page, already cited [W] in
  StudioRules.cs:58-71. The current code still derives 'overruled' from listed + approvals < PlayerStudioApprovals
  (StudioRules.Overruled), and no ListedByStaff/StaffDecided field exists anywhere in LandmarkEmu (grep).
- **Server change:** Add a ListedByStaff (StaffDecided) flag on the product, with a migration in both the character
  and commerce databases. Set it wherever staff approve: the psreview path and the 'appgamecommerce product approve'
  command route. Change StudioRules.Overruled to count a rejection as overruled only when the product has
  ListedByStaff = true. Then raising PlayerStudioApprovals, or relisting after an approvals reset, no longer turns old
  rejections into overrules or bars reviewers.

### L252. The axes' target rule and tree profiles on live (axe-a-client.md, axe-b-server.md)
- **Built [I]:** CasterInfoReply +0x90 = 20 for 1020 / 176 / 173 / 1037 and trees sent with profile 200 + 3 × size + wood.
  No live tool CasterInfo or tree spawn with +0x1a0 is on disk. Unchecked side effects of a profile: FUN_142ec55e0 compares
  it with three client config values (hashes -0xba6a6f0, 0x688b992b, 0xdcc5202) and the HUD indicator may label trees by
  their profile name. **Try next:** any live capture with tool caster info or tree spawns; check those config values.
- **ADVANCED 2026-11-05 (client map):** Both unchecked side effects are now ruled out [P]: - Config flags:
  FUN_142ec55e0 (setter of entity +0x1474) compares the new value with three StringHashToValue keys, 0xF4595910,
  0x688b992b and 0x0dcc5202. It sets +0x1453 bits 0x40 / 0x20 / 0x10 only when a key's value is non-zero.
  re/tools/strhash.py finds none of the three in the shipped StringHashToValue.txt (both hash kinds tried), so the
  lookup returns 0 and the flags are never set on the stock client. Sending profiles 200-214 has no effect there. -
  HUD label: the HUD indicator FUN_143449e00 (ProxiedCharacterIndicator vfunc 79) looks up the profile row and throws
  the result away. It labels the entity with its name object (+0x4f*8), not the profile name. Still missing: whether
  live tool CasterInfo +0x90 was 20 and which profile live gave each tree. Only a live capture of tool caster info or
  a tree spawn (+0x1a0) shows these. Archived 2016 harvesting videos (<tools folder> yt-dlp/ffmpeg) can at least confirm
  which entities the axe cursor and outline accepted.
- **Server change:** none (the current [I] profile 200 + 3 × size + wood and +0x90 = 20 are safe on the stock client)
- **CLOSED 2026-11-11 (client map, all waves):** Tree profiles [P data]: ProfileDefinitions rows 200-214 are named
  'Tree: <size>: <wood> Wood' (text 562065-562079). That gives id = 200 + 3*size + wood. Live's own
  ReferenceDataProfileDefinitions capture (sent at login, WorldSession.cs:736) contains rows 200-214. FUN_142ec55e0's
  config flags and the HUD label are already ruled out [P]. Axe target rule [P data + wiki]: RequirementExpressions 20
  'Target is Harvestable Tree' (TargetIsProfile200..214; FUN_143710dd0 compares target +0x1474) is the only expression
  that matches the launch rules: - 8/19/14-16 are the stale tiered tree sets (their profiles are missing or COMBAT). -
  22/34 add plants 90/91/296, but at launch plant harvesting and sickles were retired (design/wiki/pages/Sickle.wiki,
  Plant.wiki), and 'any axe can be used to chop down trees' (Axe.wiki, June 2016). So the current +0x90 = 20 and the
  200 + 3*size + wood profiles match live behaviour. On a launch world, 34 would behave the same.
- **Server change:** none (keep CasterInfoReply +0x90 = 20 for 1020/176/173/1037 and tree profile 200 + 3*size + wood)

### L253. Replicator recipes: 765 has no components, reward sets unused (craft-b-server.md)
- **Need:** recipe 765 (Adventurer's Grappling Hook, Replicator) has no RecipeComponents rows in 0.695, so it crafts for
  free; 132 recipes carry a REWARD_SET_ID the server never uses (1442 → 979, 1574 → 970). What did live charge / grant?
- **Try next:** design/wiki and forum for the Replicator and the grappling hook's cost; any capture of a Replicator craft.
- **ADVANCED 2026-11-05 (client map):** Recipe 765 [P wiki]: design/wiki 'Adventurer's Grappling Hook' lists it at the
  Replicator with 'Unlimited creation / Zero Resources'. Having no component rows is live behaviour, so the free craft
  is correct. Reward sets: the client stores REWARD_SET_ID at recipe def +0x18 (FUN_143cb6e00), but gameData695 has no
  reward-set table; it is server-side data. All 132 recipes with a reward set are type-3 refines or composites
  (Smelted Copper / Iron 150-450, cloths, infusions; each set used by 1-2 recipes). [I]: a patch note says the
  'Mastercraft Bracer now grants increased yield when refining components' (design/forum). So these sets are probably
  the bonus-yield or extra-output grant of refining. Still missing: the contents of sets 970 / 979 etc. Try 2016
  refining videos (inventory gain beyond ITEM_COUNT), Mastercraft Bracer wiki and forum pages, and the RewardBundle
  that follows a refine in any capture.
- **Server change:** Keep 765 free. Leave reward sets unused until their contents are found, perhaps behind a toggle
  with an [I] bonus-yield rule tied to the Mastercraft Bracer.
- **CLOSED 2026-11-11 (client map, all waves):** Recipe 765: free craft is live behaviour (wiki 'Zero Resources';
  first pass). Reward sets [P sources]: - The wiki page Mastercraft Bracer.wiki says the wearer gets '20% more' output
  when converting raw resources at the Replicator. - Update notes 2016-04-13
  (design/forum/patches/2016-04-12-56901-update-notes-april-13-2016.md:256) say 'Lumicite crafted with the Mastercraft
  Bracer now yields a bonus of 150'. - In gameData695 the Lumicite refines 644 (Red, item 920), 645 (Orange, 923) and
  672 (Pink, 981) are type 3 with ITEM_COUNT 750 and reward sets 1020 / 1017 / 1023. 20% of 750 = 150. - All 132
  reward-set recipes are type-3 refines or composites, and the Bracer is a refining accessory. -
  re/out/agent_arch/serveronly_695.tsv lists the server-only admin commands RewardSetGive/List/Find (0x1E 0x417-0x419,
  0x425). So the reward set is a server table: the bonus grant of the recipe's own item when the Bracer is worn. Edge
  [I]: the 7 essence recipes 1739-1745 have ITEM_COUNT 1 (20% of 1 is 0 when rounded down; perhaps a chance).
- **Server change:** Implement the reward-set grant: when a recipe with REWARD_SET_ID != 0 completes and the crafter
  wears the Mastercraft Bracer, also grant 20% of ITEM_COUNT (as a whole number) of the recipe's item. For the count-1
  essences use a 20% chance [I]. Put it behind a toggle that defaults to on (live). It needs a server-built
  Mastercraft Bracer item record: Entitlements.cs lists the Bracer as not granted, and items.json has no record for
  it. Keep 765 free.

### L257. Trees after a site goes, and creatures in open sites (claim-trees.md)
- **Built [I]:** a removed site's spots refill through respawns below the minimum or at the next start (live's exact rule
  unknown). Creatures still use Claims.MayEdit(0, …) for their spawn points (Creatures.cs), so they can spawn in sites whose
  Default Access includes Build; trees no longer do. **Try next:** 2015-16 forum posts on deleted sites and trees; use
  Claims.CoversPoint for creature spawns too.
- **STILL OPEN 2026-11-05 (client map):** The client has no rule for spawn points under build sites. Its claim code is
  only octrees, AOI and visuals (ClaimsManager FUN_142dab830, FUN_142dbc160 point query); trees and creatures come
  from server-placed spawns. Forum 55352 is already used: #1 min/max per biome, respawn elsewhere; #18 covered spawn
  points are skipped for trees. It does not say whether NPC spawn points inside open (Build-access) sites were
  skipped, or how a deleted site's spots refill. Best other sources: 2015-16 videos of public or open build sites with
  creatures standing inside them (<tools folder> yt-dlp/ffmpeg frames); forum search for 'mobs in my claim', 'spawn inside
  claim', 'claim removed trees'.
- **Server change:** Optional, for consistency [I]: use Claims.CoversPoint for creature spawn points too (as trees now
  do), behind a toggle defaulting to the tree rule.
- **CLOSED 2026-11-11 (client map, all waves):** The client has no spawn rule [P, first pass: ClaimsManager
  FUN_142dab830 / FUN_142dbc160 are octree, AOI and visuals only]. The live rule is in
  design/forum/all/2015-06-19-55352: dev post #1 says trees, plants and NPCs use one spawn system, per layer, per
  biome and per type, with min and max counts. Respawns go to 'any random allowed location' within about 20 minutes
  when a count is below its minimum, and a server start re-populates everything. Dev post #18 says spawn points
  'covered' by claims are not used, and spawns look for other points that are still allowed. So a removed site's
  points become allowed again and refill through below-minimum respawns or the next start, which is what we built.
  Because NPCs share the same system, the covered-point rule applies to creature spawns as well [I strong]. Update
  Notes 02.12.14 (design/wiki) also says 'Procedural props will no longer spawn on your claim' and removes existing
  ones. At launch only Fiery Fungus spawns on the surface (wiki 'Monsters (PvE)'), so the change affects only those
  surface spawns.
- **Server change:** Creatures.cs:2243 and :4121: replace Claims.MayEdit(0, ...) with Claims.CoversPoint(zone,
  global...) (geometry only, as Gathering.cs:846 does for trees), so wild Fiery Fungus never spawns inside any build
  site whatever its Default Access. Keep the permission-based rule behind a toggle that defaults to the live
  (CoversPoint) rule. The refill rule stays as built.

### L263. Prop facing on turned / mirrored pastes, and Align to Surface (selection-offset.md, 2026-11-01)
- **Built [I]:** on-grid pastes turn each prop by the paste matrix's rows (local/selection-props), as the off-grid paste
  already did; mirrors move props but cannot mirror them (a plane mirror leaves their turn as it was). The selection's
  face tie rule tests a point 2 cm along each prop's own up axis (Building.HoldsProp), assuming Align to Surface sets a
  wall / ceiling prop's up axis to the surface normal. **Try next:** how the client reads a pasted prop's rotation and
  where its paste preview draws copied props; the Align to Surface placement code (P5508, "Toggle Align to Surface").
- **ADVANCED 2026-11-05 (client map):** [P] On a mirror, the client's paste cursor does turn each prop. FUN_1436cf340
  mirrors the clipboard on an axis and calls FUN_1436cf440, which for every 200-byte prop record does three things: -
  turns the quaternion (+0x1c) into a matrix (FUN_142ecaa30) and takes two direction vectors from it (matrix x
  constant vectors DAT_1455f07e0 / DAT_1455f07a0, likely forward and up [I]; they are set at run time); - flips the
  sign of the mirrored axis's component in both, rebuilds a proper rotation from the two vectors (FUN_143048200, a
  look-rotation also used by the vehicle / first-person code) and writes it back; - sets pos[axis] = size*k -
  pos[axis]. So a mirrored prop's forward and up are reflected; it is not left at its old turn as our server does. A
  90-degree turn rotates each prop quaternion (FUN_143b93b50), which matches the 'turn from the rows' fix. Align to
  Surface is not pinned yet. The candidate is prop-tool flag +0x150, toggled by the Lua Prop binding FUN_1435fb2c0 →
  FUN_142fc1310 (on enable it reapplies the stored Euler from +0xf0); its reader still needs tracing.
- **Server change:** For mirror pastes (on-grid and off-grid), give each prop a new rotation: reflect its forward and
  up axes across the mirror plane, then rebuild the quaternion from them (look-rotation). Keep the position mirror.
  Then check it in game against the client's paste preview.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task. Mirror: the 11-05 trace stands [P].
  FUN_1436cf440 reflects each prop's forward (local +z, DAT_1455f07e0 = (0,0,1,0)) and up (local +y, DAT_1455f07a0 =
  (0,1,0,0)) on the mirrored axis, rebuilds the turn with FUN_143048200 (right = up×fwd, up' = fwd×right, fwd) and
  mirrors the position. Align to Surface is now pinned [P]. The ToolProp flag +0x150 is toggled by FUN_142fc1310 (Lua
  Prop) and read in the per-frame ToolProp update FUN_142fbd5f0. When it is set and the tool state is not 8, that
  update calls FUN_142fbba60. FUN_142fbba60 takes the stored rotation (+0xf0) and multiplies it by FUN_142cb3000, the
  minimal rotation from +y onto +0x80. +0x80 is the hit surface normal: the same update places the prop at hit +
  normal(+0x80)·offset(+0x18c). So an aligned prop's up axis equals the surface normal (exactly for a yaw-only stored
  turn). Building.HoldsProp's up-axis test matches the client. FUN_142fb9b70 gives cursor mode 4 with Align on, 3 with
  it off.
- **Server change:** Mirror pastes (on-grid and off-grid): for each prop, f = q·(0,0,1) and u = q·(0,1,0). Negate the
  mirrored axis's component in both. Rebuild q from the look-rotation: right = normalize(u×f), up = f×right, rows
  [right, up, f]. Keep the position mirror. Leave Building.HoldsProp's up-axis rule as it is. Then check one mirrored
  paste in game against the client's paste preview.

### L272. Client-map stage 2: server-facing gaps not yet in other leads (client-map/systems/*.md, 2026-11-04)
Each item is from one system write-up; most were already rows in coverage-695.md, these were not followed up anywhere:
- **InfiniteLoopMonitor (FUN_142b4d310 / FUN_142b4dc80):** the client ends itself after 180 s of main-thread silence,
  so a server-side load stall that long kills the client (debug-and-admin-tools.md) [P per write-up]. Check against the
  slow-load notes.
- **SetCollidable PlayerUpdate 0x26/0x27** (u64 guid, bool -> FUN_142ec2c20): an opcode exists, nothing sends it;
  needed to switch a prop's collision after spawn (engine-physics.md).
- **PacketDelayWrapped zone 0x38** (FUN_142c23d20, dispatcher case 0x18): the client queues the inner message and plays
  it later (engine-networking.md). Unused by us; could replace server-side holds.
- **Composite effects:** StopCompositeEffect 0x26/0x0C, SlotCompositeEffectOverride 0x26/0x16, PlayWorldCompositeEffect
  0x26/0x56, AddEffectTag / RemoveEffectTag 0x29/0x10-0x11 never sent (engine-renderer-deep.md).
- **Ability tells:** AbilityTellDefinitions (29 rows) scheduled by Abilities::ScheduledAbilityTell (FUN_143549a00);
  the server reads no tell table, so creature telegraphs may be missing (game-abilities-and-combat.md).
- **Combat text:** Combat 0x24 results 0x5-0x8 / 0xB / 0xC / 0xE and PlayerUpdate 0x78 DoCombatNotification not sent
  (CombatSpam.txt lines) (game-abilities-and-combat.md).
- **Reward bundles:** the model reads entry type 1 only; the client factory FUN_143b84200 has 18 more entry kinds
  (game-items-crafting-skills.md; RewardBundle.cs TODO).
- **Store:** EnableMarketplace 0x45/0x19, WalletBalanceUpdate 0x45/0x2D (a lighter balance update), sale schedules
  0x45/0x27 / 0x2C never sent (game-store-and-commerce.md).
- **Breath:** ClientBreathProcessor (FUN_1436432f0) drain / penalty / recharge stats; whether live set them
  (game-client-application.md).
- **Word filter:** the client's FILTER_TYPE bit masks (FUN_143cbd310) vs our IsBlacklisted checks (game-social.md).
- **Raids 0xB8 / Social 0x9C wall subs / FriendUpdateExtraInfos 0x4D subs 4, 9, 0xA:** none handled or sent
  (game-social.md).
- **Remote asset delivery:** HttpRemoteDelivery (FUN_143b34230) fetches manifest.txt.z / manifest.crc over HTTP;
  URL source and who must serve it undocumented (third-party-libraries.md, engine-assets-and-data.md).
- **Requirements:** our server has no general RequirementExpression evaluator (game-requirements.md);
  AdminCommand 0x40c TestRequirement untraced.
- **Missions / achievements:** AchievementObjectiveAdded 0x92/5 not sent; Watch List fields +0x854-+0x8a8 to check
  against our AchievementInitialize (game-missions-and-games.md).
- **Camera:** CinematicStartLookAt 0x32/0xF, SetLookAt, ObjectiveLookAt not sent; death / kill cam mode after our
  revive packets unverified (engine-input-and-camera.md).
- **Coverage table stale rows** (fix the doc, not the server): 0xEC/0xC and 0xEC/0x11 do have readers and are sent;
  ArtData 0x116 is sent (ArtTints.cs); PacketDismountRequest 0xA1/3 is handled (MiscHandler.cs:53).
- **ADVANCED 2026-11-05 (client map):** This is a list of open items, each with its own follow-up. Checked here: -
  InfiniteLoopMonitor [P]: created in FUN_142b24c30 with a timeout of a config value x 1000 ms, a CheckIntervalMs
  setting (default 5000) and an Enabled setting (default 1) in the [InfiniteLoopMonitor] ini section. It watches the
  main-thread heartbeat only, so a server stall kills the client only if it blocks the main thread [I]; the loading
  screen keeps ticking. - The other items stand as written: SetCollidable 0x26/0x27, PacketDelayWrapped 0x38,
  composite effects, ability tells, combat text, reward-bundle kinds, store packets, breath stats, FILTER_TYPE, Raids
  / wall subs, HttpRemoteDelivery, the Requirements evaluator, AchievementObjectiveAdded, camera look-ats. Each is
  client-proven to exist; whether live sent it is server-only. - The stale coverage-695.md rows (0xEC/0xC, 0xEC/0x11,
  ArtData 0x116, Dismount 0xA1/3) need a doc fix only.
- **Server change:** Split into separate leads per item. Fix the stale coverage-695.md rows. Candidates to build: an
  ability-tell schedule, Combat 0x24 text results, and a SetCollidable sender for prop collision changes.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: this is a server task list. Every item is a client feature
  that exists [P per system write-up], and building it is server work. New answers this pass: (a) HttpRemoteDelivery:
  FUN_142caff80 reads [AssetDelivery] from ClientConfig.ini (DirectEnabled, IndirectEnabled, IndirectServerAddress,
  default 127.0.0.1:23777). FUN_143b2c210 picks HTTP (FUN_143b33840) for an http:// address and UDP (FUN_143b33140)
  otherwise. The shipped ClientConfig.ini points IndirectServerAddress at an internal Sony QA patch host with
  IndirectEnabled=1. A failed manifest only logs 'failed to receive manifest' and deletes the indirect delivery, and
  the client runs on direct (local pack) assets. So no server needs to serve manifest.txt.z [P]. (b) Breath: live did
  send the stats. The live capture behind CharacterStats.cs:55-65 has ids 9-14 (BreathPenaltyDuration 11 = 3000 ms,
  BreathRechargeDelay 13 = 250 ms, sent as integers), and our server already sends them; ClientBreathProcessor
  FUN_143c56cd0/e70/f10 reads exactly these [P]. (c) InfiniteLoopMonitor: answered in the first pass (main-thread
  heartbeat only; the [InfiniteLoopMonitor] ini has Enabled and CheckIntervalMs). The rest are open server builds.
- **Server change:** Split into server tasks, one each: (1) SetCollidable PlayerUpdate 0x26/0x27 sender when a prop's
  collision changes; (2) an ability-tell schedule from AbilityTellDefinitions for creature telegraphs; (3) Combat 0x24
  text results 0x5-0x8/0xB/0xC/0xE and PlayerUpdate 0x78 DoCombatNotification; (4) composite effects 0x26/0x0C,
  0x26/0x16, 0x26/0x56 and effect tags 0x29/0x10-0x11 where systems need them; (5) reward-bundle entry kinds beyond
  type 1 (factory FUN_143b84200); (6) store EnableMarketplace 0x45/0x19, WalletBalanceUpdate 0x45/0x2D, sale schedules
  0x45/0x27/0x2C; (7) match the word filter to the FILTER_TYPE masks (FUN_143cbd310); (8) Raids 0xB8, Social 0x9C wall
  subs, FriendUpdateExtraInfos 0x4D subs 4/9/0xA; (9) a general RequirementExpression evaluator and AdminCommand 0x40c
  TestRequirement; (10) AchievementObjectiveAdded 0x92/5 and a Watch List field check against AchievementInitialize;
  (11) camera CinematicStartLookAt 0x32/0xF / SetLookAt / ObjectiveLookAt and a revive camera check; (12) optionally
  use PacketDelayWrapped 0x38 for server-side holds. Doc fix: correct the coverage-695.md rows 0xEC/0xC, 0xEC/0x11,
  ArtData 0x116 and Dismount 0xA1/3, and record that HttpRemoteDelivery and breath stats need no server change.

### L268. Coarse copies stop at level 6; live listed layers 0 / 1 up to level 10 (VoxelFarm audit 2026-11-01)
- **Seen [P]:** TerrainLod.MaxLevel = 6 (MaxDigLevel 4) with no recorded reason. The client's clipmap box builder
  (FUN_142b1ced0) draws 9 levels, 2-10. The captured manifest (WorldServer/Resources/PacketDumps/TerrainCellManifest.bin)
  lists coarse copies at levels 7-10: layer 0 182 / 85 / 27 / 6, layer 1 40 / 22 / 7 / 3; layer 2 stops at 4.
- **Effect [I]:** past about 0.7-1.2 km builds and stamps (Spire, outposts, Pioneer slabs) fall back to generated
  ground. Distances from the box rule, not measured in game.
- **Try next:** MaxLevel 10, check nothing else assumes 6 (TopLevel only), measure start-up cost, check in game from a
  height.
- **ADVANCED 2026-11-05 (client map):** The client side is already [P]: the clipmap box builder FUN_142b1ced0 draws 9
  levels (2-10). The captured live manifest lists layer 0/1 coarse copies at levels 7-10 (layer 0: 182/85/27/6, layer
  1: 40/22/7/3) and layer 2 up to level 4. ClientCellRequest asks for any level the manifest lists, and the client
  never builds coarse data itself (TerrainLod.cs notes; updateBlockLOD has no caller). The client map adds no limit
  below 10; FUN_143155b50 tests levels 2..scene max. Still missing: the server change itself, its start-up cost, and
  an in-game check from a height.
- **Server change:** Set TerrainLod.MaxLevel to 10 (MaxDigLevel stays 4, as the manifest has layer 2 only to level 4).
  Check that only TopLevel depends on it, measure the start-up build time, then check far builds in game from a
  height.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: a server task. The client side is proven: - the clipmap
  builder FUN_142b1ced0 draws levels 2-10, and FUN_143155b50 tests 2..scene max; - the client never builds coarse data
  itself; - live's manifest lists layer 0/1 copies at levels 7-10 and layer 2 only up to 4. On the server, MaxLevel is
  used only through TopLevel(layer) (TerrainLod.cs:112), which is used at lines 331 and 490. Nothing else assumes 6.
- **Server change:** TerrainLod.cs:52 set MaxLevel = 10 (MaxDigLevel stays 4). TopLevel and its loops at lines 331 /
  490 then build layer 0/1 copies to level 10. Measure the BuildLodCopies start-up time, check the manifest now lists
  levels 7-10 (compare with PacketDumps/TerrainCellManifest.bin counts 182/85/27/6 and 40/22/7/3), then check far
  builds and stamps in game from a height. Tell the user that test builds restart the dev world.

### L269. Ore veins have no coarse copies: ore shows only within the level-2 ring (VoxelFarm audit 2026-11-01)
- **Seen [P]:** OreVeins.Compose is applied only to level-2 CellsUpdate (TerrainEdits.cs ~1763, ~2415); TerrainLod
  builds from the overlays only. Live's layer 2 had 63,706 level-2 cells, 40,202 level-3 and 21,338 level-4 copies
  (~1.5 children per parent: scattered, vein-like [I]).
- **Needs:** layer-2 copies from overlay + ore, refreshed when a vein moves, with a coarse solid-ground test (2 m bake,
  Pioneer rule) so no floating ore at 0.8 / 1.6 m sizes; vein regions generated out to the level-4 ring.
- **ADVANCED 2026-11-05 (client map):** Nothing more is needed from the client. Ore shows on coarse levels only if the
  server sends ore in the coarse cells it builds: the client draws whatever material the level-3/4 CellsUpdate cells
  carry, and the client map has no special LOD material rule. Live's layer counts (63,706 / 40,202 / 21,338) are
  already in hand [P]. What is left is server work, not a missing fact.
- **Server change:** Build it: TerrainLod coarse copies from overlay + OreVeins.Compose. Refresh them when a vein
  moves. Use a coarse solid-ground test (2 m bake, Pioneer rule) so ore does not float at 0.8 / 1.6 m. Generate vein
  regions out to the level-4 ring.
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task. The client draws whatever material the
  level-3/4 CellsUpdate cells carry; the 11-05 client map found no LOD-specific material rule [P]. Live's layer-2
  counts are in hand: 63,706 level-2, 40,202 level-3 and 21,338 level-4 cells. The server has still not built coarse
  ore copies. OreVeins.Compose is applied only to level-2 CellsUpdate. TerrainEdits.cs:2184 only checks OreVeins.Known
  / TerrainLod.Has, and has no coarse ore compose.
- **Server change:** Build coarse ore copies: TerrainLod level-3/4 copies from overlay + OreVeins.Compose, refreshed
  when a vein moves. Use a coarse solid-ground test (2 m bake, the Pioneer rule) so ore does not float at 0.8 / 1.6 m.
  Generate vein regions out to the level-4 ring.

### L270. Untouched veins never move (ResourceVeins RESPAWN_TIME_IF_UNTOUCHED 604,800 s) (VoxelFarm audit 2026-11-01)
- **Seen [P]:** all 133 rows carry 7 days untouched / 1,200 s dirty; the client loads both (part_0165 ~12344) and the
  getters FUN_143fdc260 / FUN_143fdc280 have no callers (server code compiled in). We run the dirty timer only and save
  no vein state. [I] job 16 "Vein Validate Cells" by name.
- **Needs:** a per-vein untouched clock that moves the vein in its region, vein state kept over restarts, a toggle
  (default live).
- **ADVANCED 2026-11-05 (client map):** The client confirms only that this is server code. The getters FUN_143fdc260 /
  FUN_143fdc280 have no callers. The Env monitor job list (FUN_143c74ef0) names exactly two vein jobs, "Vein Spawn
  Vein" and "Vein Validate Cells", with no separate untouched job. So live probably moved an untouched vein through
  the spawn and validate jobs [I]. Wiki Caves.wiki: ore sometimes did not respawn as it should, and a daily 5 am PST
  server bounce was the remedy. The 7-day untouched move itself is server-only.
- **Server change:** Build per the lead: a per-vein untouched clock (RESPAWN_TIME_IF_UNTOUCHED) that re-runs the
  region's spawn for that vein, vein state saved over restarts, a toggle defaulting to live; count the work under the
  Spawn Vein / Validate Cells job types. Next source: forum posts 2016 about ore moving or respawning (design/forum).
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task. The client only carries the data [P]: all 133
  ResourceVeins rows hold RESPAWN_TIME_IF_UNTOUCHED 604,800 s and 1,200 s dirty, and their getters FUN_143fdc260 /
  FUN_143fdc280 have no callers. The Env monitor (FUN_143c74ef0) names only two vein jobs, 'Vein Spawn Vein' and 'Vein
  Validate Cells'. I searched the design/forum and wiki dumps again: nothing describes untouched veins moving. The
  only related note is Caves.wiki (ore not respawning, fixed by the daily 5 am PST bounce). The rule itself is the
  table value. How live scheduled it is server-side, and the client's job names are the only trace of it.
- **Server change:** Per vein, keep an untouched clock that starts at spawn and resets on any harvest hit. When it
  passes RESPAWN_TIME_IF_UNTOUCHED (604,800 s from the row), despawn the vein and re-run its region's spawn (move it).
  Keep the 1,200 s dirty timer as it is. Save vein state (position, last touch, dirty) over restarts. Add a server
  toggle that defaults to the live behaviour, and count the work under the Spawn Vein / Validate Cells job types in
  the Env monitor.

### L271. Dig yields from the biome, not the generated voxel's material (VoxelFarm audit 2026-11-01)
- **Seen [P]:** TerrainMaterials picks the yield from the biome bitmap by keyword (docs/terrain.md "Materials under the
  pick"). [I] live's Environment Server ran Cell Generation (job 5) and VoxelMiningResources is an unused input.
- **Try next:** sample the generator's material, or bake a material grid like the heights.
- Also open from the audit: what HandleCellsUpdate (FUN_144016a90) does with the per-layer u8 flag stored by
  FUN_143146cf0 at +8.
- **ADVANCED 2026-11-05 (client map):** [P] Per-layer flag path, side item. FUN_143146cf0 reads the layer record {u32
  layer, u32 version, u8 flag, u32 n + n bytes}. FUN_144020b50 stores the flag per layer 0-3 at cell block +0x20+layer
  (FUN_143fdf390). FUN_143fdee60 ORs the four bytes. FUN_144020970 saves the OR as byte +4 of the cell's version
  record (map +0x150, keyed by cell, layer versions at +8..+0x14) and queues the cell. HandleCellsUpdate FUN_144016a90
  then picks between FUN_14401a980 / FUN_14401ad70 by a separate pending flag. Who reads byte +4 is not found yet.
  Main question (yield from the generator's material vs the biome): server design, not client [I].
  VoxelMiningResources is a client definition manager (FUN_143fbc000) with no reader tied to digging.
- **Server change:** none yet (keep yields from the biome; send flag 0 as now)
- **CLOSED 2026-11-11 (client map, all waves):** Answered: server task. Side question, closed [P]: the per-layer flag
  byte that FUN_144020970 saves at +4 of the cell version record (map +0x150) has one reader, FUN_144015650. That
  function has no callers in the decompile, no 8-byte pointer to it in Landmark64.exe and no E8/E9 or rip-relative
  reference in .text (scanned). The other users of the map (FUN_1440120c0, FUN_1440156f0, FUN_14401a660) read only the
  state int and the layer versions. The flag is dead in 0.695, so sending 0 is correct. Main question: the client
  already holds the rule for what a voxel gives. VoxelMaterialsDefinition loader FUN_143fb8430 stores ITEM_ID at
  material +0x90, and the design cost code reads it as 1 item per voxel (spec-buy-materials.md: FUN_143115670 via
  FUN_1431521c0 +0x28 -> +0x90). In gameData695/VoxelMaterials.txt the natural materials carry ITEM_ID 44 Dirt (54
  rows), 46 Stone (62), 45 Sand (13), 76 Ice (15), e.g. 173 -> 46. VoxelMiningResources (biome / seed / material /
  quantity) is a generator input. Which material a voxel has is chosen by the client's generator (docs/terrain.md:
  hole walls keep the client's generated material), so the yield should follow the carved voxel's material through
  ITEM_ID [rule I strong].
- **Server change:** Dig yield = VoxelMaterials.ITEM_ID of each carved voxel's material. For edited voxels, use the
  stored material (ARRAY_INDEX -> ITEM_ID, as BuildMaterials does). For untouched terrain, compute the generated
  material with a port of the client's procedural-material choice (VoxelBiomeMaterials -> VoxelProceduralMaterials /
  VoxelProceduralMaterialMaterials) or a baked material grid, and keep the biome keyword only as a fallback. Keep
  sending flag 0.

### L1. Procedural placement mask bitmap TilingTestZZ.bmp (the other 13 masks: see Found)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** TilingTestZZ.bmp is not in the live Feb 2017 CDN manifest either (33 masks listed, not it); row 170 is a test row (group 17, altitude 0-4000, angle 0-90). Live clients never had it; the server keeps groups 17/18 out. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — Notes below (trace/0695/agent-leads2-d1.md)
- **Need:** `TilingTestZZ.bmp`, the MASK of ProceduralPlacementSets.txt row 170 (group 17, biome 32, MASK_SCALE 4).
- **Searched:** 0.589 Resources/*.pack raw bytes for "PPP_Mask" (no hit); Resources top folder. 2026-10-15
  (trace/0695/agent-L1-L2.md): full file index of both installs (re/tools/fileindex.py → re/out/fileindex_589.tsv /
  fileindex_695.tsv: every loose file and every pack directory entry; no name containing "tiling"; all 302 .bmp per
  build are loose, none in a pack); text search of every txt/xml/ini/cfg/lua/csv/json in both installs; raw scan of
  both Landmark64.exe (ASCII + UTF-16: no "TilingTest", "PPP_", "ProceduralPlacementTool", ".bmp" path); both
  decompiles and re/out/strings.tsv; testclient (its CommonData links to the 0.589 install).
- **Try next:** other client builds / EQN-era archives the user may have. The client never loads masks (no loader in
  either exe), so this only matters for the server-side placement rebuild.
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 3, agent-leads3-b.md): TilingTestZZ.bmp is not in
  the Feb 2017 CDN manifest either, and row 170 is a test row. The client map adds nothing new. Its only
  procedural-placement class is ProceduralPlacementVoxelInterface (ctor 143f8b880 / 143f8bbd0, vtable slots), part of
  VoxelFarm. No function loads a placement-mask .bmp, and the grep finds no 'TilingTest' or 'PPP_' hit in
  functions-hand or functions-what [P negative].

### L2. Row data of the two server-only procedural tables (schemas found: see Found)
- **CLOSED 2026-10-18 (built):** min/max respawn model built (3c8f9c4, user decision); entity-list rows themselves server-only.
- **Pass 3, 2026-10-17: ADVANCED (proposal)** — Not in the live manifest (server-only, proven). Best-evidence default for the entity-list model from Domino's 55352 post: min / max per island-layer-biome-entity, respawn elsewhere when below min. (trace/0695/agent-leads3-b.md)
- **Need:** the rows of ProceduralPlacementEntityLists.txt and ProceduralPlacementEntityListEntities.txt.
- **Searched:** gameData (0.589 Resources tables). 2026-10-15 (trace/0695/agent-L1-L2.md): both file indexes (no name
  containing "EntityList"), text search of both installs, testclient/Resources, both exes (the ".txt" names exist only
  in the 0x10A packet ctor FUN_142bcf5d0 / 0.695 FUN_142c69030), both decompiles (no loader; no
  StandardDefinitionManager for these definitions in RTTI).
- **Try next:** runtime capture of a 0x10A packet is impossible without a live server; archives (forum / dev posts)
  for entity-list contents; otherwise rebuild rows from ProceduralPlacementSet* tables + live observations.
- **2026-10-16 (procedural-placement-695.md):** the server now places trees from the shipped sets (Gathering +
  ProceduralPlacement.cs); what the entity lists added (per-zone min / max per entity, respawn elsewhere: Domino, forum
  55352) is L113.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (built 3c8f9c4). The client map changes nothing: the
  two .txt names still only show up in the 0x10A packet ctor FUN_142c69030, and the client has no loader or definition
  manager for them [P, agent-L1-L2.md]. The rows themselves are server-only. Min/max respawn model per Domino forum
  55352 (agent-leads3-b.md); per-zone min/max follow-up is L113.

### L3. How retail selects a performance-monitor page
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN [P]):** Monitor global DAT_145432880 (set in FUN_142d12360); its vtable 0x14472a8c8 slots +0x20 / +0x28 / +0x30 / +0x38 / +0x40 (next / prev / set page / toggle / set +0x342a8) are called only by FUN_142d56520 (no reference). Every other use of the global reads +0x50 (page), +0x60, +0x168, +0x186. Retail cannot show a page; decided 2026-10-15 (web admin) (trace/0695/agent-leads3-a.md)
- **Sweep 2026-10-17: NEEDS-RUNTIME** — Only a Frida page hook can show a page; nothing new statically (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what calls FUN_142cbd160 (show + set page) / FUN_14317bc10 in the retail client.
- **Searched:** static callers in re/decomp_all (none), 8-byte and 4-byte pointers in the exe (only .pdata), Lua
  bindings (luabind.tsv), input actions (StatsNext / ToggleStats etc. not in the exe or RefInputProfileActions).
- **Try next:** runtime (Frida on FUN_14317bc10 while pressing Alt+F and keys), indirect calls through jump tables
  Ghidra didn't recover, the 0.695 decompile, server-sent commands that run client commands.
- **2026-10-15 (agent #8, trace/0695/architecture-leads.md L3): narrowed, still open.** Alt+F flips monitor +0x186,
  which only draws the FPS header; pages are drawn and their requests sent only when +0x342a8 is set (vtable +0x38 /
  +0x40, 0.695 FUN_1432266e0 / FUN_143226620), and the only call of those is in FUN_142d56520 (= 0.589
  FUN_142cbd160), which has no caller, no pointer and no rel32 reference in the 0.695 exe; no client command, Lua
  binding, admin.lua line or input action selects pages. So retail never shows a page nor sends 0x109 / 0x4A9 / 0x4AB
  / 0x4FC. **Try next:** Frida test hook (FUN_143226620(monitor,1) + FUN_143226630(monitor,page)) to prove the pages;
  other client builds with the developer command table.
- **CLOSED 2026-11-05 (client map):** Still closed by design [P]. The client map adds nothing new. FUN_142d56520 is
  the only caller of BaseClientPerformanceMonitor vtable slots 6/7/8 (FUN_143226630 / FUN_1432266e0 / FUN_143226620),
  and the map files it as an unreferenced 'Unclassified' function (41 statements, nothing calls it). Retail never
  selects a page. See trace/0695/agent-leads3-a.md and architecture-leads.md L3.

### L4. Replies that feed admin pages 11, 12, 24, 32, 33 (and 30 Storybricks)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Already answered (no reader, no sender in retail; agent-e-leads.md §3). Nothing client-side can show live's layouts (trace/0695/agent-leads3-a.md)
- **E-leads 2026-10-17: FOUND — no retail reader for the three replies; retail can't send the requests (agent-e-leads.md).**
- **Need:** the packets that fill the zone profiler (11), zone stats (12), gateway stats (24), pathing (32) and
  Environment Server (33) pages.
- **Found so far:** pages 11 / 12 / 24 read text from PlayClient vtable +0x2f0 / +0x2f8 / +0x300, which return 0 in
  the 0.589 retail exe; page 32's metrics array (ClientPathMetricEntry) is swapped in by FUN_14316f010, which has no
  static caller; no handler compares Command subs 0x4A9-0x4AD.
- **0.695 checked (2026-10-15):** PlayClient / BaseClient vtable +0xB0 = FUN_142b21000 and +0x2F0 / +0x2F8 / +0x300 =
  FUN_142b20fd0 / FUN_142b20fe0 / FUN_142b20f20 all `return 0` in 0.695 too.
- **Try next:** indirect calls, the module registry FUN_143c16290 / FUN_143c16de0
  (which objects register, their vtable +0x70 HandleCommand), runtime capture with an admin-flagged player.
- **2026-10-15 (agent #8, architecture-leads.md L4): retail answered — no reader; live layouts still open.** Registry
  names 0x1E/0x4AA PathingDataMonitorUpdateResponse and 0x4AC EnvServerDataMonitorUpdateResponse have no class and no
  reader; the Command dispatcher FUN_1433baf00 handles admin subs 0x42A / 0x4AE / 0x4B5 / 0x4D8 and passes the rest to
  the module registry FUN_143cd6dc0 (0.589 FUN_143c17ec0), whose 15 registered modules all have +0x70 = `return 0`
  (FUN_142d90810). FUN_14316f010 is just a slot of Array<ClientPathMetricEntry>'s vtable. Pages 11 / 12 / 24 have empty
  update slots. Page texts name `/profiler on` (zone) and `/gatewayprofiler on` (gateway). **Try next for the live
  layouts:** other / internal client builds, live captures (none known).
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (agent-e-leads.md §3, agent-leads3-a.md). The client
  map agrees: PathingMonitorState tick FUN_14321c770 sends header-only 0x1E/0x4A9 every interval while page 32 is open
  [P]. Zone profiler (FUN_143216880) and gateway stats (FUN_14320f090) pages only print their 'use /profiler on' /
  '/gatewayprofiler on' hint text. No reader exists for 0x4AA / 0x4AC [P].
- **Server change:** none (AdminCommands.Monitor.cs already logs 0x4A9)

### L7. 54 unresolved send sites in the channel map
- **CLOSED 2026-10-17 (pass 2, FOUND):** All 8 remaining send sites resolved: 7 on Zone, and 1 that picks World or Zone; 3 of them are dead Built / done: AbilityLanding read and logged (ef483fb). (trace/0695/agent-leads2-d1.md)
- **Sweep 2026-10-17: ADVANCED** — FUN_14315f270 proven Zone (channel 0 constant, via the L77 trace) (evidence: trace/0695/agent-leads-sweep.md).
- trace/architecture/channels.md (re/tools/channels.py prints them): resolve by hand.
- **2026-10-15 (agent #8, architecture-leads.md L7): 47 of 55 (0.695) resolved** (table in that file; no conflict
  with channels.md). Still open (8): FUN_142e36f70 (World or Zone by argument), FUN_142d4ab90, FUN_14315f270,
  FUN_143165810, FUN_14330e300, FUN_14330e370, FUN_143329ed0 — all Zone except the first. **Try next:** the dev world's
  console.log (class + channel per message) while using clipboard / selection and the Command-area senders; or find
  the owners' constructors writing the vftable into those fields.
- **CLOSED 2026-11-05 (client map):** Already closed 2026-10-17 (trace/0695/agent-leads2-d1.md): all 55 send sites are
  resolved. The 8 hard ones are 7 on Zone and 1 (FUN_142e36f70) that picks World or Zone by argument; 3 are dead. The
  client map adds nothing that contradicts this.

### L8. How the World back end and the zone servers talked to each other
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 2, 2026-10-17: ADVANCED (small)** — Internal tunnel header sizes proven (L69); the sibling client layouts named (trace/0695/agent-leads2-d1.md)
- Server-to-server traffic never reaches the client. **Try:** the internal packet classes compiled into the client
  (Gateway::InternalPackets::*, any other *Internal* / *Server* classes in RTTI), developer posts, the 0.695 client.
- **2026-10-15 (agent #8, architecture-leads.md L8): partly found (names).** The client's packet-id registry names
  ~40 messages with no class or reader in the client whose names give the parties: claims ↔ zone (ZoneAddClaim,
  ZoneAddAllClaims, ClaimMoveItemToPlayerOnZone...), mail ↔ zone (ConsumeAttachmentZoneRequest / Response), zone ↔
  voxel / Environment Server (ZoneSelectionAreaRequest, OffGridPasteZoneRequest, EnvServerResponse,
  Spawn/DespawnExportedTemplateRequest), world admin (WorldKick*, BroadcastZone / World, LockStatusQuery / Reply,
  InternalConnectionBypass, GatewayProfilerRegistration), stats (ZonePlayerProfileStats...). Internal gateway opcode
  0x16 = TunnelPacketToExternalConnectionList (11 + 12 bytes per destination). Layouts and transport: lead L48.
- **CLOSED 2026-11-05 (client map):** Still closed by design. The client map holds no internal server-to-server class
  beyond the registry names and the tunnel header already in trace/0695/agent-leads4.md / L48. Zone-to-world traffic
  never reaches the client.

### L10. Length of the launch Lost Crystal loot lockout (TASKS 6.25)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN):** 24 h + 574500 built; the only number on disk is a player's (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — No new text near 574500; keep 24 h. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED** — The only number ("once every 24 hours or so") is from 24 Jun 2016, after the 16 Jun increase, not from launch. The server's 24 h matches it. 574500 is already built. Comment corrected (01e6ad6). (trace/0695/agent-leads2-c.md)
- **Sweep 2026-10-17: ADVANCED** — No duration found; the refusal text exists: StringHashToValue `CaveRewards.TooSoonToUse` = 574500, which the server does not use (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** how long one player stays locked out of one Lost Crystal's loot at launch (dev, 4 May 2016: "The timer is
  for each Lost Crystal, though, not globally"; on lockout only the teleport prompt shows).
- **Searched (2026-10-15):** trace/0695/patchnotes.tsv; design/forum/all (2016-05-04 feedback thread: only a player's
  guess "once every 24 hours or so"; 2016-06-15 notes: the timer was "significantly increased", no number);
  design/wiki; Outposts.cs.
- **Try next:** the wiki's Lost Crystal page history, other forum threads (search "lockout", "Lost Crystal"), the 0.695
  client (any Lost Crystal timer text or table), archived streams / guides.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (agent-leads4.md): the server uses 24 h and text
  574500. The client map has no Lost Crystal or CaveRewards function apart from the string hash. The client has no
  timer value [P neg].

### L11. Which items wear on harvesting, and by how much (TASKS 6.53) — PARTLY FOUND 2026-10-16
- **CLOSED 2026-10-18 (FOUND, built):** the 12 tools with a DurabilitySet are known [P items.json]; players saw picks / extractors wear on every swing, dirt included, not scaled by material (19 Apr 2016, agent-leads3-b.md). Built: the flat 1 point per swing on those tools. No source gives another number.
- **Pass 3, 2026-10-17: ADVANCED (small)** — Player, 19 Apr 2016: picks / extractors wear even when digging dirt; wear is not scaled by material. Our flat 1 point per swing matches. No change. (trace/0695/agent-leads3-b.md)
- **Sweep 2026-10-17: ADVANCED (weak)** — Forum 56945 (Apr 2016): tools broke and needed Lumen repairs; no per-swing number (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the DurabilitySet of the pick / axe / extractor items and the condition lost per harvest swing.
- **Found 2026-10-16 [P]:** in the live item dump (gameData695/items.json, definition u41_46[4] = client +0x168)
  exactly 12 tools name a set: set 1 (9751) Farseer / Goliath / Charmed / Whirlwind picks 3254-3257 and Hotfoot /
  Goliath / Charmed / Whirlwind axes 3260-3263; set 5 (14751) NovaTech Extractor / Harvestron / Holoseeker /
  Velocitizer 3702-3705. Every other tool (Adventurer's 3253 / 3259 etc.) has set 0. The client's
  DurabilitySetDefinition reader (0.695 part_0146) reads only DURABILITY_COUNT / LOSS_PER_HP_DMG / LOSS_PER_DEATH,
  so the loss per harvest was a server value.
- **Interim (ours, Durability.ToolLossPerHarvest):** 1 point per harvesting swing (mining swing that collects, every
  axe hit, every reaped plant); a broken tool (0 %) gives half the wood (Durability.ToolStrength, mirrors the weapon
  rule; mining's yield in Abilities.Dig doesn't apply it yet).
- **Still open:** the live loss per swing and what "limited functionality" (P4524) / "a bit more functional" (P4846)
  meant for a broken tool. **Try next:** forum / reddit posts Apr - Jun 2016 counting swings until a tool broke,
  repair costs players quoted (cost per point is known: 0.004 Lumen), videos of a broken tool.
- **CLOSED 2026-11-05 (client map):** Already closed 2026-10-18: the 12 tools with a DurabilitySet are known [P
  items.json]. The client's DurabilitySetDefinition reader (part_0146) reads only DURABILITY_COUNT / LOSS_PER_HP_DMG /
  LOSS_PER_DEATH, so the loss per harvest swing was a server value. Players in 2016 reported a flat wear on every
  swing, dirt included. The client map has no harvest-wear reader. The built rule (1 point per swing) stays.

### L12. Where an outpost's Lost Chest could hide (TASKS 6.24)
- **CLOSED 2026-10-17:** answered and built: the ruin templates' "Spawner: Ruins: Chests (1 Limit)" props (2731); Outposts.cs picks one at random. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND (already built)** — The 0.695 ruin_*.otd "Spawner: Ruins: Chests (1 Limit)" props 2731; Outposts.cs picks one at random (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the set of hidden chest spots per outpost (dev, 26 Apr 2016: the chest "won't always be in the same place").
- **Searched:** Outposts.cs (one spot per ruin, chosen by the server), the cavern_ruins_*.otd templates (voxels only;
  2026-10-15: none of the 0.695 cavern_ruins_*.otd holds a "Spawner: Ruins: Chests (1 Limit)" prop 2731, while the 0.695
  ruin_*.otd cavern ruins gained up to 43 each (30 of 32 gained some) — trace/0695/terrain-695.md §4).
- **Try next:** the ruins' prop data in the .otd / design files (chest props placed by the contest builders), forum
  guides to outpost chests, the 0.695 data.
- **CLOSED 2026-11-05 (client map):** Already closed 2026-10-17 and nothing new in the client map changes it. The
  0.695 ruin_*.otd templates carry "Spawner: Ruins: Chests (1 Limit)" props (2731) [P data], and Outposts.cs picks one
  of them at random (trace/0695/agent-leads-sweep.md). Where the chest goes is template data, not client code.

### L13. Bitmap names live sent for the event islands (continents 436-438) — FOUND 2026-10-16 (trace/0695/terrain-695.md §2)
- **CLOSED 2026-10-17 (pass 3, FOUND (no change)):** Bake check of 2026-10-16 stands. (trace/0695/agent-leads3-b.md)
- **Need:** the continent definition in SendZoneDetails for zones 460 Halloween Party, 461 Winter Holiday Party, 462
  Isle of Judgement: BiomeMap / ShapeMap / HeightLayerMap names (no Continent_*_436/438.bmp and no Shape /
  HeightLayerIds for 437 exist in either build) and the other fields.
- **Found so far:** the .ocm/.csc are loaded by continent id (engine +0x5208, 0x143ff376f); 436's surface cache = the
  template island 427/429 (Qeynos / deciduous BiomeIds ee5ba3f32e) at 99.99 %, 437 = 438 at 99.98 %;
  Continent_BiomeIds_437.bmp is the template island in Tundra; continents 424-429 and 432 share Shape and HeightLayerIds;
  VoxelContinentWorld 436 → world setting 43 Museum Qeynos, 437 / 438 → 48 Museum Tundra.
- **Searched:** both installs' CommonData/Voxel and re/out/fileindex_*.tsv (names containing 436-438), Resources tables,
  the 0.695 decompile for "Continent_Shape" / "BiomeIds" format strings (none: names come from the packet / definition,
  FUN_143cdf940 keys BiomeMap / ShapeMap / HeightLayerMap).
- **Found 2026-10-16 [I] → [event-islands-695.md](event-islands-695.md) §2:** caches built from the same three bitmaps
  agree at a 99.994-99.998 % noise floor (425 / 426, 427 / 429), different biome bitmaps on the same Shape differ by
  2.2-2.5 % (low field); 436 = 427 / 429 at the floor → template Shape / HeightLayerIds + BiomeIds ee5ba3f32e (427 =
  429); 437 = 438 and ≥ 6 % from every other cache → the one unused template-layout biome bitmap, BiomeIds_437 (Tundra,
  = VoxelWorldSettings 48 of 437 / 438). The server now sends Shape_424 + HeightLayerIds_424 + BiomeIds_427 (460) /
  BiomeIds_437 (461, 462) (Game/Landscapes.cs). The .csc is decoded (L16), so a bake can be checked against it.
- **Try next:** the bake test (TESTING-NEEDED "Event islands"): bake zones 460-462 on the 0.695 client and run
  `tools/terrain/csc.py pick 460 436 427 424 437` — ~96-98 % against the island's own cache and siding with it where the
  candidates differ proves the bytes (all 28 baked islands score 95.5-98 % against their own cache, 5-7 % against
  others). Still open after that: whether live sent these file names or files the install never got (only a capture
  shows), and which SendZoneDetails field carried StaticZoneData GEOMETRY_ID (456-458 for the event zones; = zone id
  on every island, so the 406 capture's Unknown5 / Unknown7 = 406 cannot tell): the 0.695 PacketSendZoneDetails
  consumer (0.589 dispatcher part_0065 ~44880 copies the packet into locals local_e7e0 = world id, local_e838 compared
  with the current zone at +0x63f5 × 8) — map which local is +0x4c / +0x58 of the packet; forum / wiki screenshots.

- **FOUND 2026-10-16 (bake check):** the 0.695 test client loaded zones 460-462 with the names the server sends (Shape_424 +
  HeightLayerIds_424 + BiomeIds_427 for 436, BiomeIds_437 for 437 / 438): heights baked from the client itself
  (gameData695/TerrainHeights460-462.bin, ~26 MB each, 100 % valid, y 733-1776 m), and `tools/terrain/csc.py pick`
  sides with each island's own shipped cache wherever the candidates differ (460: 436 over 424 80.9 %, over 437 94.4 %;
  461: 437 over 436 / 427 83 %; 437 vs 438 differ in 28 texels only).
- **CLOSED 2026-11-05 (client map):** Bake check of 2026-10-16 stands: the client baked 460-462 from the names we
  send, and csc.py pick sides with each island's own cache. The leftover question is now answered [P]. The
  SendZoneDetails dispatcher case 0x11 (FUN_142d1ccf0) copies packet +0x4c to client +0x31fac. The client's own SOLO
  setup (FUN_142d12360) fills that same field from the ini key "GeometryId". +0x58 goes to client +0x378d0, which sits
  next to the world id at +0x378cc (+0x5c). FUN_143506720 and FUN_142d88780 use the two together, so +0x58 is the zone
  id. Readers of +0x31fac: HudWorldMap::UpdateFogOfWar (FUN_142d88780 → FUN_1434cae60), the build-camera bounds
  (FUN_1435fdb70 → FUN_142ccbe00) and ToolBrush's height limit (FUN_1436aced0). The server already writes this field
  (SendZoneDetails.cs GeometryId; Landscapes.cs:400 sets it to the zone id). Only a live capture can show whether live
  put the table's GEOMETRY_ID (456-458) or the zone id there for the event zones.

### L14. Layer 496 "391_Layer2": a second underground layer for one continent (terrain-695.md §3)
- **CLOSED 2026-10-17 (pass 3, FOUND [P]):** TELEPORT_IMAGE_ID is an Images.txt image id: 10228 = back_depthSelector_tier1.dds, 10229 = back_depthSelector_tier2.dds. Layer 496 is a tier-2 depth layer. The Travel window shows it as a zone row's ImageId (FUN_143174ca0). Built: comment fixed 88fa629. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED** — The client loads every mapped layer of a continent (FUN_143fe3930), so 391 gets both 364 and 496. Each layer's biome bmp and its bmp → property-group pairs are registered. (trace/0695/agent-leads2-b.md)
- **Need:** how the client consumes two VoxelContinentToLayerMapping rows for continent 391 (364 and 496), where tier-2
  caves (property groups 234 / 228 / 258) would come from, and what TELEPORT_IMAGE_ID 10229 shows.
- **Searched:** ContinentCavePlacements[391]_Surface/_Underground.cpa (only groups 227 / 233 and surface groups); the
  cave-file name builder (only "", "_Surface", "_Underground" suffixes, part_0163 ~19231-19506); row parsers
  FUN_144047f00 / FUN_14407ae40; the definitions manager's generic AddOrUpdate (FUN_143fe26f0).
- **Try next:** users of mapping +0xc / +0x10 and layer +0x48 (find the continent → layer lookup through VoxelClientImpl
  +0xc8 definitions, container +0x1008); the warp network's layer handling (FUN_143f34cb0); patch notes for a deeper
  Arid Thicket cave layer; runtime on 391 with a 0.695 client.
- **CLOSED 2026-11-05 (client map):** Already closed on 2026-10-17 (pass 3) [P]. TELEPORT_IMAGE_ID 10229 is
  back_depthSelector_tier2.dds, so layer 496 is a tier-2 depth layer. The client loads every mapped layer of a
  continent (FUN_143fe3930), and the Travel window shows the layer through FUN_143174ca0. Sources:
  trace/0695/agent-leads3-b.md and agent-leads2-b.md. The client map adds nothing new.
- **Server change:** none (comment already fixed in 88fa629)

### L15. How the client picks a continent's VoxelWorldSettings
- **CLOSED 2026-10-17 (pass 2, FOUND):** VoxelFarmCore::InitVoxelStructureContinent FUN_143ffa7c0 reads the client table VoxelContinentWorld, keyed by the core's continent id. Built / done: nothing to change (the client picks the setting itself). (trace/0695/agent-leads2-b.md)
- **Need:** whether the world setting (biome set) of a continent comes from the client table VoxelContinentWorld
  (loaded into the definitions container at +0x2a8, FUN_143fbcb30) or from the server's SendZoneDetails.
- **Try next:** users of container +0x2a8 (container = VoxelClientImpl +0xc8, part_0087 ~16046); the SendZoneDetails
  reader in 0.695 (not located in this pass: PacketSendZoneDetails vtable 0x1446aced0 slots are ctor/dtor only).
- **Supporting evidence 2026-10-16 (event-islands-695.md §2):** the server sends the 406 capture's Sky fields (Sky2 5,
  Sky5 "OpenBeta_Do_NOT_ChangeThisText_16") for every landscape, yet each of the 28 baked landscapes matches its own
  shipped surface cache (95.5-98 %): nothing continent-specific for the terrain comes from those fields, consistent
  with the setting following the continent id (VoxelContinentWorld). Not a proof of which code path reads it.
- **CLOSED 2026-11-05 (client map):** Already closed 2026-10-17 [P]: VoxelFarmCore::InitVoxelStructureContinent
  FUN_143ffa7c0 reads the client table VoxelContinentWorld by the core's continent id (trace/0695/agent-leads2-b.md).
  The client map agrees: FUN_143ffa7c0 is the continent init and carries its own 'InitVoxelStructureContinent' error
  strings. Nothing new.

### L16. Meaning of the .csc / .ocm values, the client without them, and material 65532 in templates
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN):** 65532 found; event islands are refused to 0.589 clients (event-islands-695.md:133, Landscapes.cs needs the 0.695 .csc), so "client without the files" never happens; the .ocm grids are client rendering data the server never needs (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED (bookkeeping)** — Material 65532 is already FOUND (= interior air, ruin-stamping.md §1, VoxelTemplate.InteriorAir). Only the .ocm grids and "client without the files" stay open. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — Notes below. (trace/0695/agent-leads2-b.md)
- **Sweep 2026-10-17: ADVANCED** — The client treats materials 1..0xFFFC as solid (FUN_143f9cc80, FUN_144003140), so 65532 is the top of the solid range (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what the u16 texels of ContinentSurfaceCache (low byte 0-~65, high byte multiples of 4) and the second
  ocean grid / four int-pair lists mean; what a client (0.589) does when ContinentOceanMap / SurfaceCache for its
  continent is missing (FUN_144000110 asset request); what voxel material 65532 (0xFFFC) is in the ruin templates
  (hundreds of thousands per file; e.g. hadder_bunker 860,245).
- **Searched:** readers FUN_14407b070 / FUN_14407b810 / FUN_14407c470 / FUN_14407c370 (layout only), FUN_144000110
  (only "Unrecognized userTypeId" log); LandmarkEmu docs / code for 65532 (none).
- **Found 2026-10-16 (.csc) [P layout, I meaning] → [event-islands-695.md](event-islands-695.md) §3, docs/terrain.md
  "Surface cache":** LOD k texel = column of global cell (x + c, z + r), cells 16 · 2^k m; u16 = low | count << 10 =
  the ground lies in cells y + low … y + low + count (bits 8-9 never set). Rule from the server's 2 m bakes reproduces
  `low` on 95.5-98 % of texels for all 28 baked landscapes; each LOD is computed from the terrain (2 × 2 merge only
  96-97 %). Open here: the .ocm grids / lists, the client without the files, material 65532.
- **Try next:** users of VoxelContinentSurfaceCacheAsset LodLevelSurfaceInfo and COceanLayer; FUN_144000110's failure
  path; the block decoder / compositor (FUN_143f5ce70) for 0xFFFC.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (pass 4, close-by-design). 65532 = interior air; 0.589 clients are
  refused on event islands; the .ocm grids are client-side rendering data. The client map adds nothing new: no
  hand-summarised user of the ocean or surface-cache grids exists (only VoxelOceanMesh ctor/dtor and CellSurfaceCache
  ctors, auto lines).

### L17. Where PaletteCollectionMeshes gets its entries
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Already closed 2026-10-16 (client-only palette). (trace/0695/agent-leads3-b.md)
- **Need:** proof that the Mesh Shapes palette is client-only (no unlock / ownership data from the server).
- **Found so far:** FUN_14374e110 (new) iterates manager DAT_145437390 (entries 0xe0 bytes, +0x2398 / +0x23a0) and
  creates MeshPaletteEntry objects; selection never sends (terrain-695.md §5).
- **Found 2026-10-16 [P] → [mesh-shapes-695.md](mesh-shapes-695.md) §4:** DAT_145437390 is the VoxelClientImpl
  (ctor FUN_14314bda0); its +0x2390 `Array<VoxelShapeDefinition>` is filled by VoxelFarmCore::InitVoxelStructures
  FUN_14349d440 (part_0106 30286-30337) from the VoxelShapes definition manager (list at +0x868; "VoxelShapesManager is
  not available" otherwise), which loads `VoxelShapes.txt` (part_0162 10456). Entry writer FUN_1437ac720 exposes only
  ImageSetId / EntryType "Shape" / name / Enabled (admin level gate). Client-only; nothing from the server. Closed.
- **CLOSED 2026-11-05 (client map):** Already closed 2026-10-16 [P] (mesh-shapes-695.md §4): the palette is
  client-only. The client map agrees: FUN_14374e110 is PaletteCollectionMeshes vtable slot 2. It rebuilds the entries
  from every voxel mesh/brush definition, and nothing is sent or received.

### L18. EditablePropertyValues.txt: the drop-down option table (storytools-695.md §2, §4)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN [P]):** EditablePropertyValues.txt is also absent from the live manifest. The live client never had it, so drop-down options always came from the server's EditSettingsReply. Our option values are legitimately the server's own. (trace/0695/agent-leads3-b.md)
- **Need:** the option values (and defaults) of every drop-down setting: Story Node Mood / Stance / Emote / Text
  Location / Weapon Visuals, spawner Reaction / Combat Tactics / Spawn With Weapons Equipped, Linking Area Allow Voxel
  Destruction (and its "blocked" option's text id). EditableProperties VALUE_DEFAULT on drop-down rows (20 = 89,
  21 = 81, 22 = 51, 25 = 4 in 0.589 / 5 in 0.695, 40 = 109, 41 = 106) does not match LandmarkEmu's values, except the
  text display modes (4 bubble, 5 bubble + chat in FUN_142f859b0).
- **Found so far:** both clients load it (0.695 EditablePropertyValueDefinition loader FUN_143dc1690, columns
  IS_DEFAULT, NAME_STRING_ID, VALUE, EDIT_PROPERTY_ID; file name PTR 0x1452fbca8 → "EditablePropertyValues.txt";
  0.589 part_0151 of re/decomp_all), neither ships it.
- **Searched:** re/out/fileindex_589.tsv / fileindex_695.tsv (only EditableProperties.txt), both Resources folders,
  raw Landmark64.exe 0.695 (only the file name and column names), re/decomp_all and decomp_all_695.
- **Try next:** who reads the manager (IF Gate / settings window code, FUN_142fb71f0) to see whether values double as
  AnimationSelection ids; runtime capture of a 0.589 / 0.695 settings window against our server; pack raw scan for
  "EDIT_PROPERTY_ID"; forum / wiki screenshots of the Story Node window.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 3) [P]: EditablePropertyValues.txt is in neither install
  nor in the live manifest. The drop-down options always came from the server's EditSettingsReply. Nothing new in the
  client map changes this.

### L19. Server-only setting rows and labels (storytools-695.md §4.4-§4.12)
- **CLOSED 2026-10-17 (built 70f7d05):** Combat Node ability rows (Ability N text rows from the linked spawner). [I]: row keys, "Secondary Ability" wording.
- **Pass 4, 2026-10-17: BUILD (Combat Node ability rows)** — The read-only TextLine row (max 0 / min 0) is proven and already used for row 106; FUN_142fb71f0 draws the drop-down list before the plain rows [P], i.e. "Combat Tactics … Below this … a list of the creature's abilities" (P6157). Spec B2 (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED [P]** — Dev post: the IF Gate rows are labelled "If" and "Is". Patch notes + wiki: the Combat Node's settings show Combat Tactics, then the linked creature's ability list. Our server sends the Combat Node no rows (gap). Built: IF Gate labels + Combat Tactics row 88fa629 (ability rows open). (trace/0695/agent-leads3-b.md)
- **Need:** the rows the live server added to settings windows with no EditableProperties row or no text id: IF Gate
  property / comparison / value (comparison words "Equal To"..., P6496), the IF properties of doors and lights (P6494),
  Server Time Node "Desired Time 1-6" (help page, wiki), creature health / damage settings (P6428; "Damage % Multiplier"
  577652 has a text but no row), Combat Node ability rows (P6152), which prop owns row 39 Enable Combat AI Movement.
- **Found so far:** 0.695 drop-down options carry a free string label (FUN_142c1eae0) and the setting record a free
  label string, so the live server could label rows without text ids.
- **Searched:** text_695.tsv (no "Equal", "Greater", "Less Than", "Desired Time"), raw 0.695 exe (no "Equal To",
  "Greater Than", "Less Than", "Not Equal"), as3_695 (InstancePropertyEditor, RulesetObjectSettings), HelpPages.
- **Try next:** forum threads / dev posts and videos of the IF Gate and creature settings (design/forum), 0.695
  settings-window code FUN_142fb71f0 for special-cased keys, runtime capture.
- **CLOSED 2026-11-05 (client map):** Already closed: the Combat Node ability rows were built in 70f7d05, and the IF
  Gate labels plus the Combat Tactics row in 88fa629. FUN_142fb71f0 draws the drop-down before the plain rows [P]
  (trace/0695/agent-leads4.md B2). The row wording is still ours [I] from dev posts and patch notes. The client map
  shows no special-cased setting keys beyond these.

### L20. How the client hides story tools in Play Mode (and shows the Scoreboard / Respawn enabled look)
- **CLOSED 2026-10-17:** the client has no Play Mode rule for props (every read of claim +0x378 traced; Counting Node and Scoreboard differ only in mesh), so live's server hid them [P / I strong]; built (e-playmode: Props.PlayModeVisibility, Respawn Point look) and harness-checked hide / show (agent-playmode.md §1). Open sub-points L20-a..d stay there as notes.
- **Need:** what makes story-tool props invisible in Play Mode while the Scoreboard 3000 and Starting Location stay
  visible, and how a Respawn Point shows enabled / disabled (P6178) — client-side or a server message.
- **Searched:** PropDefs (2901 and 3000 rows identical apart from the name), PropTag / PropTagPropMap, prop-id
  constants (0xbb8, 0xb55...) in both decompiles, CodeStringMappings / tables for "PlayMode" (only
  Claim.NoCameraPlayMode); FUN_142d99b70 returns "PlayMode" for the claim mode (+0x378) — callers not followed.
- **Try next:** callers of FUN_142d99b70 / 0.589 FUN_143485f00; Models.txt / ArtSourceActors for the story models
  (1728 vs 1736); runtime: place a Counting Node on our server and switch modes.
- **CLOSED 2026-11-05 (client map):** Still CLOSED. The client map's Play Mode functions are FUN_142d99b70 ("PlayMode"
  when claim +0x378 == 2), FUN_142dd5630 / FUN_1435e4530 (Claim.NoCameraPlayMode) and FUN_1434e8cd0 / FUN_1434e97c0
  (instanced-game play mode 0x20). None hides props, so the [P/I] conclusion stands: live's server hid them. Built:
  Props.PlayModeVisibility.

### L21. Score / Victory Node placement, the Game Table's "On Game Ended" Link, Audio / Group Node models
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Everything the client can show is built (3010 / 3011 props, 577664-577692 events / actions, EditableProperties row 109, "On Game Ended" 573011). No 0.695 prop uses models 1742 / 1743, so nothing can place an Audio / Group Node. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED** — The Game Table's prop list (InstancedGame.AddAdditionalProp, ScriptPropId) is the only client path that places a prop with no palette entry. Forum 57990 confirms players placed Victory and Score Nodes, that score changes printed chat lines, and what happened at game end. Built / done: already built (Rework.cs lists 3010 / 3011). (trace/0695/agent-leads2-b.md)
- **Sweep 2026-10-17: ADVANCED** — Live prop list: 3011 Score Node uses model 1744 Points Node and 3010 uses 1745, both with image set 0; no prop uses 1742 / 1743 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** how Score Node 3011 and Victory Node 3010 were placed (no palette category, not in IgPropRoleProps), the
  "On Game Ended" Link (P6517) and which prop owns 577665 / 577666 / 577668 / 577684-577687; whether models 1742
  "Audio Node" / 1743 "Group Node" ever had props; whether model 1744 "Points Node" is the Score Node's.
- **Searched:** 0.695 PropDefs, PropCategoryPropMap, IgPropRoleProps, IgRuleSetPlacementProps, text_695.tsv (no
  "game ends" sentence), Models.txt.
- **Try next:** the 0.695 Game Table editor (RulesetObjectSettings as3, "Game Props" tab), IgGeneralSetting /
  IgRuleTypes rows, forum Game Table threads (29 Sep 2016).
- **CLOSED 2026-11-05 (client map):** Already closed (pass 3, agent-leads3-c.md). 3010 / 3011 props, events
  577664-577692 and 'On Game Ended' 573011 are built, and no 0.695 prop uses models 1742 / 1743. The client-map grep
  for Victory/Score Node, OnGameEnded, AddAdditionalProp and ScriptPropId finds no further client function, so there
  is nothing new to add.

### L22. How "The story on this Build Site has been reset!" (577089) reached players
- **CLOSED 2026-10-17 (pass 4, CLOSE (built)):** 577089 on reset and 577105 on Edit → Play are both sent; the carrier is the server's choice (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED** — The twin text 577105 "The story on this Build Site has been saved!" (Claim.StorySaveSnapshot.Message) belongs to Edit → Play (P5276). The server sends 577089 on reset but never 577105. The Claims snapshot packets 0xF9/0x13-0x16 are terrain snapshots, not this message. Built: 577105 on Edit → Play 88fa629. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED** — The key `Claim.StoryReset.Message` is absent from the exe, Lua and swf, so the server sent the text id. ChatPacketFromStringId is the existing carrier. Built / done: 577089 sent on reset (790f139). (trace/0695/agent-leads2-b.md)
- **Need:** the message route for CodeStringMappings `Claim.StoryReset.Message` = 577089.
- **Searched:** both decompiles for the key string and its one-at-a-time hash (-0x6db67177); text 577089 exists in
  both builds.
- **Try next:** server → client text-id messages the client prints (ClientMessage / chat system text paths), forum
  videos of a reset.
- **CLOSED 2026-11-05 (client map):** Already closed (pass 4, agent-leads4.md). 577089 is sent on reset and 577105 on
  Edit -> Play through ChatPacketFromStringId, and the key Claim.StoryReset.Message is absent from the exe, Lua and
  swf [P]. The client map holds no other route.

### L23. Firing details the sources don't state (storytools-695.md §6.5, §6.8)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN):** Firing rules are server logic only (pass 3); ours are documented in StoryTools (TASKS 2.34) (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — Firing rules are server-side only; nothing in the client decides them. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED (forum)** — At game end (Sep 2016) the site reset and players were teleported to the start. The Score Node had an "add points to team" Link and a chat message. (trace/0695/agent-leads2-b.md)
- **Need:** Counting Node "+1" at Max / "−1" at 0 (fire anything?); whether a Reset's restart fires spawner
  "spawns" / Starting Location events; "...parse every entity in this area..." semantics (once per entity, entity as
  triggering character?); the target of a Combat Node "perform Ability N"; whether Pause-and-Reset fires "resets".
- **Searched:** patch notes (P5776-P6553), wiki story-tool pages, 0.695 HelpPages/ScriptObj_*.
- **Try next:** design/forum feedback threads on story tools, dev livestream notes, player tutorials referenced in
  the notes (TR3LON1ST, Grox).
- **2026-10-16 (TASKS 2.34, ours [I]):** delayed events keep the chain that set them up — "When this timer
  completes..." runs with the context of the Link that last started the timer, "When the text on this node expires..."
  with the chain that showed the text (its speaking creature as the chain's creature, so P5964's "have him say the next
  text" reaches him through the next node's fallback). Server Time Node slots have no triggering character. A creature's
  death keeps its killer as the triggering character. Whether live did the same is not stated (P6536 only says
  "whichever entity kicked off the action").
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (pass 4, close-by-design; trace/0695/agent-leads4.md).
  The client map adds nothing new. The firing rules (Counting / Reset / Combat Node targets) are decided only by the
  server, and the client just shows what it is sent. Our rules are documented in StoryTools (TASKS 2.34) [I].

### L24. How the live login item list was chosen, and the ids / definitions of items not in it (trace/0695/items-695.md §1.2-1.3)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN):** Our ids are built; definitions exist only in live captures, none on disk (re-open if a capture turns up) (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — Built with our own ids; no capture on disk. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — No design source gives item ids. (trace/0695/agent-leads2-c.md)
- **Need:** why the live 0x4B list (Resources/PacketDumps/44-CommandBase, 2,885 items, 0.695-era) leaves out items the
  client uses (4419, 4521-4523 named by CharacterCreateOptions; category 291 "Pet" has no item in it), and the item ids
  + full definitions of: the 7 pet figurines (texts 577507-577547), the 22 fireworks consumables (577366-577408), the
  Thank You Token (577640), the titles 577697 / 577727-577734, the Colonist's Flight Suits (577737-577740), Holiday
  Sweaters Green / Blue (577741 / 577742), and the older cosmetics also absent (Skeletal Bodysuits, Holiday Sweaters,
  Year Zero outfits, Tech gear) plus 23 recipe-component items missing in both builds. Candidate ids from gaps in the
  dump's id order (4410-4442, 4450-4454 fireworks / parlor; 4499-4507 pets; 4516-4518 token) are unproven.
- **Searched (2026-10-15):** every 0.695 Resources table column named *ITEM* (re/out/agent_items/items695.py), the
  three 0.695-era dumps (44-CommandBase, 145-PropBase, 39-ReferenceDataItemCategoryDefinitions), text_589 / text_695,
  0.695 ImageSets (icons found: 21667-21680, 21689-21711, 21734-21740, 21775-21777), Models / ArtSourceActors, both file
  indexes, re/as3_695 (no item ids), design/wiki (names only), StringHashToValue, patchnotes.tsv. The client's paths that
  could deliver them (0x4A reply, ItemAdd embedded definition, tooltip reply) are traced (items-695.md §2.1).
- **Try next:** other captures of a live 0.695 session (any packet dump holding 0x29 sub 1 ItemAdd with an embedded
  definition, 0x4A replies, or 0x9E CoinStore product lists, whose product entries name item ids); 0.695 cached data in
  any live-era client folder the user may have (Cache/, Logs/ItemDefinitions.log from 2016); Marketplace screenshots /
  forum posts that show item ids or tooltips.
- **Searched 2026-10-16:** the Steam install's Cache/ (empty folders 0/ and 2/), Resources/ImageCache (empty) and Logs/ItemDefinitions.log: only the emulator's own 2026 sessions, nothing from live.
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 4). The client never holds item definitions for
  these items: they arrive only in server packets (0x4A replies, ItemAdd embedded definitions, items-695.md §2.1). The
  client map adds no table or constant naming them. Reopen only if a live 0.695 capture turns up (0x29/1 ItemAdd,
  0x4A, 0x9E CoinStore lists).

### L25. Fireworks: the consumables' launch effect and the packs' contents (items-695.md §3)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN):** The packs hold 26 Firework_*.fxd (bursts, streamers, Rockets_Launcher_50-80m, Rockets_StraightUp_Gold); the 22 emitter composites 12836-12857 are the only composites that use them [I: name match], which is what Fireworks.Launch plays (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — Built (emitter composite at the player). (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — Only P5913-P5915 (Lumen Station "Fireworks" section). No effect id. (trace/0695/agent-leads2-c.md)
- **Need:** the ability / composite effect a fireworks consumable plays over the player; the reward sets 1124-1129 of
  packs 4444-4449 (grantId; server-only) beyond what the descriptions say; ability 1237 of the Pack of Unstable
  Fireworks (type 4) and its random spread.
- **Searched:** InteractableCompositeEffects / Sets (+44 / +22 rows: emitter sets 129-150, effects 12836-12857 "On"),
  TriggerFXMap (+2: 12950 / 12951), StringHashToValue, the 0.695 Ability* tables (no ability rows; abilities are
  server-defined), the item dump (ability 1237 only on 4443).
- **Try next:** the composite-effect / .fxd files in the 0.695 packs (names with "Fireworks"), the effect ids between
  12836 and 12951 not yet tied to a row, forum videos of a consumable launch.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 4). The packs hold 26 Firework_*.fxd files. The only
  composites that use them are the 22 emitter composites 12836-12857 [I: name match], and those are what
  Fireworks.Launch plays. The pack reward sets 1124-1129 and ability 1237 are server data; no client code holds them.

### L26. Roll Wraps 4406: where it came from, and the record field u59 (items-695.md §1.4, §3)
- **CLOSED 2026-10-17 (pass 2):** Roll Wraps were never released. Recipe 5331's tracker goal 1467 is missing from the Feb 2017 capture, while every released Replicator boot has one. The texts are new in 0.695. No wiki or forum mention. Built: nothing to change (the server can't hand Roll Wraps out). (trace/0695/agent-leads2-c.md)
- **Need:** how Roll Wraps were obtained (recipe 5331 has no CraftingStationRecipeMappings row, CAN_CRAFT_WITHOUT_STATION
  0, DEFAULT_LEARNED 0; other boots are station 53, default learned) and what the definition field u59 (client def
  +0x1d0, read by FUN_142c34a10 at the end of FUN_142c176d0) means: every boot carries one value there (51-69; Roll Wraps
  90), weapons e.g. [50, 82].
- **Searched:** 0.695 Recipes / CraftingStationRecipeMappings, patchnotes.tsv ("roll"), text 577205-577211, the item
  dump field census.
- **Try next:** the readers of def +0x1d0 in the 0.695 decompile (ability / boot ability bar), AbilitySets /
  ItemCategoryStatMappings tables, forum posts about Roll Wraps (Aug - Sep 2016).
- **u59 FOUND 2026-10-16** (trace/0695/cosmetics-695.md §3): u59 = DynamicInputActionSystems id; Roll Wraps 90 →
  state machine 84 → input group 153 → abilities 1207-1214 (all rows new in 0.695). **Still open:** where Roll Wraps
  were obtained (searched again: patch notes, forum archive "roll wraps" — no hit).
- **CLOSED 2026-11-05 (client map):** Already closed (pass 2, trace/0695/agent-leads2-c.md): Roll Wraps were never
  released. Recipe 5331's tracker goal 1467 is missing from the Feb 2017 capture. u59 = DynamicInputActionSystems id
  (cosmetics-695.md §3). The client map adds nothing new.

### L27. Cosmetic pets: summon / follow / dismiss mechanics (items-695.md §3)
- **CLOSED 2026-10-17:** user decision 2026-10-17: keep the Lop Ear Bunny drop at 2 % (one player report only).
- **Pass 2, 2026-10-17: ADVANCED (small)** — Wiki: unlimited use, one pet out at a time. A player says pets reuse the Repair Bot follower. One player's kill count suggests the Lop Ear drop is rarer than our 2 %. (trace/0695/agent-leads2-c.md)
- **Need:** the ability and buff a figurine uses, how the follower entity is spawned (NPC with Models 1729-1735?
  profile 379 "Non-Combat Entity"?), the buff icon that dismisses it, what happens on a build site (P6145).
- **Searched:** rtti_new_695.txt (no pet class), the 0.695 tables diff (Models +7 pet rows, ProfileDefinitions 379
  renamed, KeywordDefinitions 86 / TagDefinitions 623 / category 291 "Pet"), patch notes P6142-P6147, wiki "Cosmetic
  Pet (List)".
- **Try next:** 0.695 functions using KeywordDefinitions 86 or category 291, the buff / "companion" paths of the
  client (follower movement), forum videos of a pet.
- **CLOSED 2026-11-05 (client map):** Closed: user decision on the 2 % drop, and the mechanics are built in
  Game/Pets.cs (figurine ActivateItem 0x2D/0x15, permanent buff icon cancelled via 0x1E, AddLightweightNpc with models
  1729-1735). New [P] detail from the client map: HandlePlayerUpdateAddLightweightNpc (FUN_142cddaa0) has a
  custom-name path. When the packet's name string (+0x28, length at +0x38) is non-empty, FUN_142d89af0 formats it
  through the localized key 'PetName' with token pet_full_name. 'PetName' is in neither CodeStringMappings nor
  StringHashToValue in gameData695 (a Free Realms leftover). Pets.cs leaves that string empty and uses NameId, which
  is the correct choice.
- **Server change:** none (keep the AddLightweightNpc name string empty for pets; add a comment in Pets.cs citing
  FUN_142cddaa0 -> FUN_142d89af0 'PetName' with no 0.695 text)

### L28. Inspect reply: unnamed blob fields (trace/0695/packets-695.md §2)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** No 0.695 reader of InspectProxy +0x110 / +0x11c / +0x118 (pass 2 + sweep). Any value is invisible, so 0 / empty is correct. A runtime read would only show our own values. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED** — Radial entry found: RadialMenuButtons row 75 (menu 3 = player, button 7, text 563898 "Inspect", Lua `Ui.InspectPlayer`). +0x110 / +0x11c sit at the same offsets in 0.589, and no 0.695 reader turned up (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED** — The 0.695 InspectWidget never shows +0x110, +0x11c or the profile list, so the server can send 0 / empty (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the meaning of the StartInspect blob's u32 at InspectProxy +0x110 and +0x11c, of the profile list
  {u32 key, u32 value} (array +0x370), and which right-click entry opens Inspect (RadialMenuButtons +2).
- **Searched:** blob parser FUN_143089c10, InspectProxy vtables 144701380 / 144701468 (no reads of +0x110 / +0x11c),
  data-source filler FUN_14308b5c0 (`Character.InspectData` does not show them), 0.589 parser FUN_142fe9cb0.
- **Try next:** InspectWidget.swf ActionScript (JPEXS export), the actor profile copy FUN_142de67a0, RadialMenuButtons
  rows and their handler, runtime capture.
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 3, trace/0695/agent-leads3-c.md). Nothing in
  0.695 reads InspectProxy +0x110 / +0x11c / +0x118, so 0 / empty is correct. The client map lists no new reader.

### L29. Buying a Design's missing materials: the result and FoundLumenRecipeForAllItems (packets-695.md §3)
- **CLOSED 2026-10-17:** +0x20 is never on the wire (the constructor zeroes it, the reader skips it) and no UI reads it; nothing to send. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND (part)** — +0x20 is never on the wire (the constructor zeroes it, the reader skips it) and no UI reads it (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what the server sent after PurchaseMissingTemplateMaterials (0xF0/0x1F) and how
  FoundLumenRecipeForAllItems (response +0x20) was meant to arrive.
- **Searched:** Template S→C dispatcher FUN_14310bbf0 (no sub after 0x1E), response reader FUN_143100050 (does not read
  +0x20), handler FUN_14310c290, SelectedTemplate.lua (GetResources is a stub).
- **Try next:** TemplateConfirmationWidget.swf (HUD 219) ActionScript; inventory / currency packets around a purchase in
  any capture; patch notes / forum posts on "Get Resources".
- **CLOSED 2026-11-05 (client map):** Already closed. The client map agrees: FUN_1431118e0 reads
  Character.Templates.PointOfSale and sends PurchaseMissingTemplateMaterials 0xF0/0x1F, and FUN_143106160 is only its
  destructor. No hand summary mentions FoundLumenRecipeForAllItems or reads a reply field at +0x20. As before: +0x20
  is never on the wire and no UI reads it [P] (agent-leads-sweep.md).

### L30. Story Node question bubble: DisplayPropText's new fields and the dialog id (packets-695.md §4, §B2)
- **CLOSED 2026-10-17:** the NpcDialogResponse HUD indicator's Yes / No send PropPacketDialogResponse {u64 question id, bool}; built (Props / StoryTools). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — NpcDialogResponse HUD indicator (HudIndicators row 29): Yes/No send PropPacketDialogResponse {u64 question id, bool} (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** which 0.589 DisplayPropText u32 became which 0.695 field (new u64 +0x20, u32 +0x48), and how the speech
  bubble's Confirm / Deny pass Lua arg 1 to Prop.OnConfirmNpcDialog (actor +0x1280 = packet +0x18 is a guess).
- **Searched:** reader FUN_142c27f40, dispatcher case 0x78 of FUN_142cdfa60, FUN_142f859b0, FUN_142ebfcb0,
  FUN_142ece660 (`Character.ActiveChatBubbles` only gets PositionX/Y there), FUN_1434445a0; no other reads of +0x1280.
- **Try next:** SpeechBubbleWidget.swf ActionScript, other writers to `Character.ActiveChatBubbles` (part_0074 ~26315),
  HudIndicatorDefinitionNpcDialogResponse / NpcDialogResponseIndicator (part_0104 ~17385), runtime capture.

- **Partly found (2026-10-15, coordinator):** field mapping. Dispatcher case 0x78 (0.695 FUN_142cdfa60 → FUN_142f859b0,
  0.589 FUN_142c45fa0 → FUN_142ee6ce0): both handlers look the prop up from their third argument, which is packet +0x18
  in 0.589 and **+0x20** in 0.695; both read the mode at string+0x18 (the first u32 after the text) and take the second
  u32 as seconds (×1000). So 0.695 = {u64 question id (+0x18, new: handed with the bool to the bubble FUN_142ebfcb0),
  u64 prop, str, u32 mode, u32 seconds, bool question}. Built in Props.WritePropText. Still open: how the bubble's
  Confirm / Deny pass the question id back (PropPacketDialogResponse u64).
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 [P]. The NpcDialogResponse HUD indicator
  (HudIndicators row 29) sends PropPacketDialogResponse {u64 question id, bool} for Yes/No. DisplayPropText 0.695 =
  {u64 question id +0x18, u64 prop +0x20, str, u32 mode, u32 seconds, bool}; handler FUN_142f859b0, bubble
  FUN_142ebfcb0 (agent-leads-sweep.md). Built in Props / StoryTools.

### L31. Game Finder: MatchmakingUpdate u64, joining a found match, JoinTeam answer (packets-695.md §5b, §5c)
- **CLOSED 2026-10-17 (pass 2, FOUND (client side)):** The client has no other way to move a matched player: the update's u64 is never read, "Match found" only plays a sound, and the S→C Request knows types 4/5/6. JoinTeam has no answer packet. The server already does both (trace/0695/agent-leads2-a.md)
- **Need:** the u64 at MatchmakingUpdate +0x18, what moves a matched player into the game, and what the server sent
  after RequestJoinTeam (Request type 9).
- **Searched:** handler FUN_1434e9a50 (does not read +0x18), Request handler FUN_1434e93e0 (types 4/5/6 only),
  dispatcher FUN_1434ee920.
- **Try next:** GameFinder.swf, DropdownDialog.lua callers, the TeamMembers handler (0.695 sub 0x15), patch notes
  29 Sep / 14 Oct 2016, captures.
- **2026-10-16:** the cross-world Game Finder counts are built (social-service.md §9). A match on another world is
  only reported to the player (system line + log "moving between worlds: L31"); the move itself waits for this lead —
  also look at how a world change is started from the server (Travel / ClientBeginZoning with another world id,
  event-islands-695.md) and whether 0x1A's unread u64 or Request type 6 carried a world.
- **2026-10-16 (B.10):** a server-started world change exists now: Game/CrossWorld.cs hands a connection to another world's zone on a MultiWorld gateway (HandOver 0x25 + transfer attach + re-zone with the new world id; L114). Still missing for a cross-world match: which landscape / site the other world's game is on (MatchmakingUpdate carries only world + game), and carrying the search over (A's searcher ends with the session; B would have to resume it and match locally). Live's way is still this lead.
- **CLOSED 2026-11-05 (client map):** Closed in pass 2 [P]. Handler FUN_1434e9a50 never reads the u64 at +0x18. "Match
  found" only plays a sound. The S→C Request handler FUN_1434e93e0 knows only types 4, 5 and 6. JoinTeam has no answer
  packet. Cross-world moves already go through Game/CrossWorld.cs.

### L32. Game Table rework: unnamed fields (packets-695.md §5e, §B6, §B7)
- **CLOSED 2026-10-17 (pass 2, FOUND):** The last unnamed fields: the settings value's u32 +0x50/+0x54 and the per-block string list are only copied back on Apply. PropState's new u64 = the free-for-all controller's player guid. PropState / PropInteraction drive the "InstancedGameObject" overhead indicator, which we never send Built / done: PropState built (5ae6bdd). (trace/0695/agent-leads2-a.md)
- **Need:** AddOrRemoveRule's u64 (manager table +0x3d8 keyed by rule id), EventPacket's new str, str, u32, u32,
  GetConfigurationResponse's new settings u32, per-block string list and per-trigger u32 + u64, HUD entry's new
  bool + u64, PropState entry's new u64, PropRecipe item / PropRequest new u32.
- **Searched:** FUN_1434f4d60, FUN_1434d6eb0, FUN_1434dbb20 and its nested readers, FUN_1434e98d0, FUN_1434f39a0 (UI
  names only for SettingKey / SettingDescription / SettingValue), FUN_1434d8180, FUN_1434d77c0, FUN_1434d7f90,
  FUN_1434f0f00.
- **Try next:** each packet's handler (FUN_1434e2f70 HUD, the Event handler, FUN_1434e9210 recipe),
  RulesetObjectSettings.swf, the 0.695 IgRules / IgRuleSets / IgGeneralSetting columns (tables-diff.md), captures.
- **CLOSED 2026-11-05 (client map):** Already closed (pass 2, trace/0695/agent-leads2-a.md). All the fields are named,
  and PropState is built (5ae6bdd). The client map confirms the HandleGamePropState / Interaction / Recipe handlers
  FUN_1434e8ea0 / FUN_1434e8d70 / FUN_1434e9210 match that write-up.

### L33. What the live server did with ClaimsPacketPlayerEnteredClaim (packets-695.md §8)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Built: Claims.Entered, and the reward-chest notice 577634 (RewardChests.cs:66, Claims.cs:419). The client reads no reply. (trace/0695/agent-leads3-c.md)
- **Sweep 2026-10-17: ADVANCED (existing)** — leads-L33-L35-L36.md §L33 has the recommendation (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the server's reaction to 0xF9/0x63 {u64 claim}.
- **Searched:** sender FUN_142dc8ec0 (no reply read), Claims S→C dispatcher FUN_142dbecb0.
- **Try next:** patch notes / dev posts (visitor counts, the "To Serve Luminaries" goals, rating prompts), claim S→C
  packets that only make sense after entry.
- **Built 2026-10-15 (ours, interim):** Claims.Entered validates the claim against the player's position and counts the
  visit (DailyGoals Tourist / visit achievements, deduplicated with the position check); answers nothing. Reward-chest
  lockout notice to hook in when chests exist. Lead stays open for live's real reaction.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 3) [P]. The sender FUN_142dc8ec0 reads no reply, so the
  client expects nothing back. Already built: Claims.Entered (visit counting) and the reward-chest notice 577634
  (RewardChests.cs:66, Claims.cs:419).

### L34. Crimson Parlor: use of EquippedAttachmentReply (packets-695.md §9)
- **CLOSED 2026-10-17:** built: the server sends the equipped attachments (Barbershop.cs). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND (existing)** — Its own entry already says FOUND: send the equipped attachments (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what the barber window does with the attachment list stored at customization manager +0x1360.
- **Searched:** FUN_1430a29d0, FUN_1430a5c60.
- **Try next:** readers of manager +0x1360 (preview with / without gear), BarberShopWidget.swf ActionScript.
- **Found 2026-10-16:** the list is the gear the barber window's preview character wears: the preview rebuild FUN_1430a1e60 (called with manager +0x1360 at part_0083 ~27077 / 27341 / 29122) loads Char_Biped_<race>_BaseActor.adr for the chosen race and hands the list to FUN_142e44540 (actor + 0x75e70) with the appearance — so live sent the player's equipped attachments and the preview showed the current gear. Ours sends it empty (preview without gear). To do: write the equipped items' CharacterAttachmentData (reader FUN_1430a0cc0) — the same records the full player data's attachment list takes.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 [P]. Manager +0x1360 is the gear the barber preview
  character wears: preview rebuild FUN_1430a1e60 -> FUN_142e44540 with Char_Biped_<race>_BaseActor.adr. Live sent the
  equipped attachments, and Barbershop.cs now sends them (records read by FUN_1430a0cc0).

### L35. Text ids sent in InventoryPacketShowActivationFailure (packets-695.md §10)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** The refusal-text set is complete (pass 2). Only a live capture could show which carrier live used. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED** — No client code holds any refusal text id as a constant. The 0.695-new unmapped refusal texts are exactly 577364, 577416 and 577705-577707, all already built. List of server-only CodeStringMappings keys added (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED (existing)** — leads-L33-L35-L36.md §L35 has the text table (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** which refusals the live server sent (pets, unlockers, reward chests ...).
- **Searched:** only the client handler (FUN_142f202e0 case 0x1E).
- **Try next:** text-new.tsv / text_695.tsv for item-use refusal sentences, item definitions with activation
  requirements, captures.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 3). No client code holds a refusal text id as a constant.
  The handler FUN_142f202e0 case 0x1E just shows whatever id the server sends. The set of new 0.695 refusal texts
  (577364, 577416, 577705-577707) is complete and built.

### L36. WorldEditingPlayEffectPacket: effect ids, the dispatcher gate, header u32 (packets-695.md §11) — FOUND (trace/0695/leads-L33-L35-L36.md: gate +0x153b = UserOptions DemoModeOthers "Show Previews of Others' Build Actions", composite id + box, header unused; built in VoxelDestruction.PlayEffect)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing)):** leads-L33-L35-L36.md; built in VoxelDestruction.PlayEffect. (trace/0695/agent-leads3-c.md)
- **Need:** which effect ids / table FUN_143d57870 takes, what DAT_145431328 +0x153b is (all 0x10C handling returns
  early without it), and the second header u32 (+0x14).
- **Searched:** FUN_1430838d0 case 8, FUN_14307c4d0, FUN_142c38220.
- **Try next:** the object at DAT_145431328 (setting / option name), FUN_143d57870's table, Linking Area destroy / heal
  traces, captures.
- **CLOSED 2026-11-05 (client map):** Already closed: trace/0695/leads-L33-L35-L36.md. The gate +0x153b is the
  UserOptions DemoModeOthers option; the header u32 is unused. Built in VoxelDestruction.PlayEffect.

### L37. New trailing u32 of the site-game struct (packets-695.md §B5)
- **CLOSED 2026-10-17 (pass 2, FOUND (built)):** FUN_142dc9660 is the only reader of entry +0x15c in the claims and InstancedGame code. The team count is already sent (InstancedGames.cs:445-456) (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED [I strong]** — It is the team count: IgRuleSets DEFAULT_TEAM_COUNT is 2 for every team rule set (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the meaning of the u32 at claim entry +0x15c (CanSwitchTeam needs it ≥ 2; team count is a guess).
- **Searched:** reader FUN_142d9fc20, walk-on window FUN_142dc9660.
- **Try next:** other readers of entry +0x15c, the game rules (IgGeneralSetting NumberOfTeams).
- **CLOSED 2026-11-05 (client map):** Already closed (pass 2) [P]. FUN_142dc9660 is the only reader of claim entry
  +0x15c, and it is the team count (CanSwitchTeam needs at least 2). The server already sends it
  (InstancedGames.cs:445-456). Source: trace/0695/agent-leads2-a.md.

### L38. Sent S→C classes not compared 0.589 vs 0.695 yet (packets-695.md §B9)
- **CLOSED 2026-10-17 (pass 2, FOUND (closed earlier)):** Confirmed: the 0xED changes it listed are built (RewardChests.cs PickUpReply 0xE, PropSettings f64) (trace/0695/agent-leads2-a.md)
- **Need:** a layout comparison for classes the emulator sends whose readers are inline (no reader in the family
  traces or catalog2): PacketChat 0x13/1, ClientUpdate ItemUpdate 0x29/3 and UpdateCalculatedStats 0x29/0x2C,
  Groups 0x2B replies, Encounter 0x2C, Inventory GrapplingHookEquipped 0x2D/0x18, ReferenceData 0x2F/1 and /3,
  Crafting 0x42 (BaseRecipe, SalvagingAddItemResponse), InGamePurchase store bundles / search results / review
  response, QuickChat 0x46, SetLocale 0x5B, Ignore 0x72, Activity 0x8F, Achievement / Tracker initialize 0x92,
  PlayerTitleRemove 0x94, InitializationParameters 0x9F, Skills 0xBC/0xA, Experience 0xBE, Resources 0xC4,
  PlayerUpdateManagedPosition 0xC7, Equipment 0xCB, Hud radial notification 0xDC, 0xDD speech packs / PC data,
  PropFromZoneToClient / EditSettingsReply / AccessReply 0xED, VoxelConstruction 0xF4 (1, 2, 4, 6, 7, 0x16),
  PaletteUpdate 0xF5, Mail ReadMessageResponse, Teleport 0xFC, ChestEnableWindow 0xFF, ToolBase 0x117, Login /
  Gateway external packets.
- **Searched:** re/out/agent_packets closure_check.py / catalog2.py found no reader address for these.
- **Try next:** locate each family dispatcher case in both builds (as done for Claims / InstancedGame / InGamePurchase)
  and diff the inline reads.
- **Status 2026-10-15 (agent #10): closed** — every listed class compared (reader closures incl. ctor-site readers,
  per-case dispatcher comparison of all decoded family switches, zone-case closures, pkt.py layouts): all unchanged
  apart from the PlayerUpdate u32 header, Prop 0xED (EditSettingsReply f64 records / option labels; FromZoneToClient
  list elements; PickUpReply new error 0xE) and the known renumbering. Details: trace/0695/coverage-695.md §3.
  Remaining class ↔ sub gap for classes without compiled vtables: L53.
- **CLOSED 2026-11-05 (client map):** Already closed [P]. Every listed S->C class was compared
  (trace/0695/coverage-695.md section 3, agent-leads2-a.md), and the 0xED changes are built. The client map has no new
  reader that would change this.

### L39. Tint unlocks: which knowledge id an unlocker grants (trace/0695/functions-695.md §3, §7)
- **CLOSED 2026-10-17:** answered in leads-L39.md; built. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND (existing)** — leads-L39.md (evidence: trace/0695/agent-leads-sweep.md).
- **Answered 2026-10-15 → [leads-L39.md](leads-L39.md):** tints = ArtTint ids in set B (type 4, +0x7ae48, vtable
  +0x10); options = CharacterCreateOptions ids in set A (type 3, +0x7ae30, vtable +0x8); wire u16 0x11C, u8 2, u32 n,
  n × u32, u32 type. Built in Game/Unlockers.cs. Left open there: success notice, Marketplace products.
- **Need:** what the live server added to the customization-knowledge set (player +0x7ae28; SendSelfToClient list /
  0x11C sub 2 AddKnowledgeResponse type 3 or 4) when a player used a tint unlocker (Fantasy Parlor Pack, Cowboy Hat /
  Ninja Mask / Samurai Helmet unlockers), so that the 0.695 barber window lists the tints.
- **Found so far:** the tint list FUN_1430a4720 shows a tint if admin, ArtTint DEFAULT_UNLOCKED (+0x40), knowledge
  `contains(tint id)` (vtable +0x10 of player +0x7ae28), or a store bundle sells one of the tint's unlock items
  (FUN_1430a3210 → FUN_143098500: ArtTintGroupUnlockTint → ArtTintGroupUnlock.UNLOCKING_ITEM_ID). Not found yet:
  whether the knowledge entry is the tint id, the unlock group id or the item id on the wire, and whether type 3 or 4.
- **Searched:** FUN_1430a4720, FUN_1430a3210, FUN_143098500, FUN_14368a830 (= 0.589 FUN_1435d7a50), FUN_1430a29d0,
  the ArtTintGroupUnlock loaders FUN_143c6be40 / FUN_143c6c260.
- **Try next:** the knowledge store's `contains` (vtable of player +0x7ae28) to see which set type 3 / 4 feed;
  items-695.md unlocker items and their activation; BarberShopWidget.swf ActionScript; patch notes on the Parlor packs.
- **CLOSED 2026-11-05 (client map):** Already answered and built (leads-L39.md; Game/Unlockers.cs): wire u16 0x11C sub
  2, tint ids in set B (type 4), options in set A (type 3). The client map gives no other reading. The success notice
  and Marketplace products, which stay open in leads-L39.md, are out of this lead's scope.

### L40. Daybreak Designs categories: what ExportedTemplateCategoryMap.TEMPLATE_ID matches (functions-695.md §2)
- **CLOSED 2026-10-17:** TEMPLATE_ID matches TemplateBasicData +0xec (spec-design-categories.md); built. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND (existing, built)** — Matches TemplateBasicData +0xec (spec-design-categories.md) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** which template field the map's TEMPLATE_ID (6 … 1324; category 1 "Starter Castle" 28 ids, category 3
  "Collected" 148 ids) is compared with when the palette files a Design under a category, so the server can send the
  Daybreak Designs with matching ids; and whether ExportedTemplates / ExportedTemplateSide (.otd file names, faces,
  attachment types) are used by any client feature.
- **Found so far:** FUN_1437546f0 builds the categories (0.589 FUN_1436966c0 had a fixed "Template.Category.Daybreak")
  and stores each category's TEMPLATE_ID set (category entry +0x50, FUN_142ea6f90); the ExportedTemplate loaders
  FUN_143de3af0 / FUN_143de3e00 have no caller outside the definition managers.
- **Searched:** FUN_1437546f0, FUN_143752e00, FUN_143753360 / FUN_143753450 (map loaders), the ExportedTemplate
  managers (143de1440-143de4570).
- **Try next:** readers of category entry +0x50 (the palette's per-entry category test), TemplatePaletteEntry
  FUN_1437ad920, the template ids the 0.589 server data uses for Daybreak Designs, DesignsWindow.swf ActionScript.
- **CLOSED 2026-11-05 (client map):** Already answered [P]: ExportedTemplateCategoryMap.TEMPLATE_ID matches
  TemplateBasicData +0xec (spec-design-categories.md). Built.

### L41. New / changed functions with no system evidence (functions-695.md §0)
- **CLOSED 2026-10-18 (out of server scope):** function labelling only; no server behaviour can come from it (pass 4). The relabel path (Ghidra re/Landmark695 xrefs for the 443 still unlabelled, .rdata jump tables) stays in functions-695.md §0 for the RE notes.
- **Pass 4, 2026-10-17: KEEP-OPEN (no server value)** — Function labelling only; next path in §2 (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED** — 141 of the 584 `how = none` functions resolve through 1-3 caller levels. 74 of those are dispatcher noise. 67 usable relabels [I] in §2. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED (3 relabels)** — FUN_142ca4ce0, FUN_142c30e20 and FUN_142ec4be0 relabelled; see below. (trace/0695/agent-leads2-b.md)
- **Need:** a system for the 272 functions classify.py could not label and a check of the 1,851 labelled only by
  address locality (re/out/agent_funcs/final.tsv, `how` = none / locality±n).
- **Searched:** RTTI vtables (rtti_695.tsv), vftable references, source-file / Class::Method strings, Lua bindings,
  direct callers and callees (classify.py); the low-address static initialisers were set aside as noise.
- **Try next:** data references to the functions (vtables Ghidra did not type, jump tables), callers two levels up,
  the Ghidra 0.695 project's xrefs (re/Landmark695), runtime hit tracing for the ones on hot paths.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (out of server scope). The new client map (236,307 functions,
  21,767 hand-summarised) replaces the old relabel path. Function labelling has no server behaviour to add.

### L42. Goal tiers missing from the achievement capture (trace/0695/wiki-content-audit.md §3.3)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — Record ids exist only in captures; built from the wiki. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — The wiki tier pages are already built 1:1 (Achievements.Tiers.cs). Record ids exist only in captures. (trace/0695/agent-leads2-c.md)
- **Need:** full AchievementData records for the 28 combat tiers 575-617 (children of 595 Slayer of All the Things and
  618 There Can Be Only One, named in the capture's objective → child map) and 13 more goals with client text but no
  record (574675 I Make the World, 574677, 574693, 574616, 574619, 575191, 575192, 575194, 575195, 575198, 576237,
  576265, 576271): objective ids, text ids, description, icon, reward bundles; and how / when the live server sent
  them (client AchievementAdd = AchievementBase 0x92 sub 2, FUN_142d92750 case 2 → FUN_142d8c370 / FUN_142d8f4a0).
- **Searched:** 71-AchievementBase (898 records; decode_achievements.py map field), re/out/achievements.tsv, client
  text 0.589 / 0.695 (names and objective texts present), wiki goal pages (counts, Lumens, score, rewards, "Unlocks …"),
  0.589 Achievement* tables (categories / subcategories / quality / trophies only).
- **Try next:** other packet captures or logs with sub 2, the sub-2 reader's layout (#3), objective / description text
  ids next to the names in the text table, forum screenshots of the Journal.
- **2026-10-16 (TASKS 6.57):** 576237 Getting Crafty, 576265 Building Block Basics and 576271 Modular Thinking are built
  (Game/Achievements.Tutorial.cs, ids 9001-9003, goals-audit-695.md "Tutorial goals built from the wiki"): after 685 in
  the Getting Started chain (the captured records' predecessor field h3[6], and the captured player had not finished
  685) [I], steps in order, wiki counts / rewards, Modular Castle designs from Building Block Basics and Architecture
  Tools from Modular Thinking (patch notes, forum 57063). What is still not proven about them is in L112.
- **CLOSED 2026-11-05 (client map):** Closed by design on 2026-10-18 (agent-leads4.md). The missing AchievementData
  records (combat tiers 575-617 and 13 goals) were live server data sent with AchievementBase 0x92 sub 2. The client
  map has only the reader and handler (FUN_142d92750 → FUN_142d8c370 / FUN_142d8f4a0) and no record contents. Tiers
  are built from the wiki (Achievements.Tiers.cs, Achievements.Tutorial.cs); the rest is in L112.

### L43. Replicator tracker achievements and VISIBILITY_REQUIREMENT_ID (wiki-content-audit.md §3.2, Hand-offs)
- **CLOSED 2026-10-18 (FOUND [P], built 1a5b831):** the client never reads VISIBILITY_REQUIREMENT_ID (plain int at recipe def +0x40, no reader; agent-l43.md). It hides recipes from a server-sent set: SendSelf recipe block 3 (FUN_142c1b810) and RecipeBase 0x1F / 0x20 (FUN_142f39870); the window drops them (FUN_143611630) and its start paths refuse them. Built: owned unlocks hidden [I rule]; records now carry ALLOW_CATALYST, TRACKER_ACHIEVEMENT_ID (IsTracking column) and MAX_QUEUE. VERIFIED round 69 (Frida on FUN_143c53c70): after using item 3330 the client found 2003 in its hidden set.
- **Pass 4, 2026-10-17: NEEDS-RUNTIME** — Server refusal built (Crafting.cs:143 UnlockRefusal). Only the client's reader of recipe def +0x40 is open: T1 in §3 (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED [P data]** — VISIBILITY_REQUIREMENT_ID is set on exactly the 581 Lumen Station "unlock" purchases (CAN_CRAFT_WITHOUT_STATION = 1, MAX_QUEUE 1): 555 "Recipe:" items, 22 firework emitter recipes, the Dungeon Builder's Starter Set, the 3 store expansions. It is one id per recipe, numbered in recipe order. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED (tracker part FOUND, already built)** — Dev, 20 Apr 2015: a recipe achievement completes by crafting the recipe once and gives no reward. Already built as TrackerGoalsCrafted. VISIBILITY_REQUIREMENT_ID stays open. (trace/0695/agent-leads2-c.md)
- **Sweep 2026-10-17: ADVANCED (small)** — Stored at recipe definition +0x40 (FUN_143cb6e00); reader not found (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what completed the 186 "Replicator" subcategory achievements (each the TRACKER_ACHIEVEMENT_ID of the recipe
  making the item it is named after; objective = item name, required 1), and what Recipes.VISIBILITY_REQUIREMENT_ID
  refers to (not achievement ids: 512 of 513 values that hit capture ids name an unrelated achievement).
- **Searched:** Recipes.txt (0.589 / 0.695), the capture, re/out/achievements.tsv, Requirements.txt (0.695: no rows
  1394 / 1424 / 1467 / 1563-1584).
- **Try next:** the client's tracker UI path (ObjectivesController / Replicator "track" button) and the recipe window's
  visibility check in the decompile; a runtime capture of tracking a recipe.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 with [P] evidence, built in 1a5b831 and verified in
  round 69. The recipe loader FUN_143cb6e00 stores VISIBILITY_REQUIREMENT_ID at def +0x40 and nothing reads it. The
  client hides recipes from a set the server sends (SendSelf block 3 FUN_142c1b810, RecipeBase 0x1F/0x20
  FUN_142f39870). The client map confirms the loader's column list.

### L44. How the non-elite Barren creature props were unlocked (wiki-content-audit.md §2.7)
- **CLOSED 2026-10-17 (user decision, built 4afe1d7):** unlocked by twelve "Recipe: Barren …" drop items (texts 574376-574399; Game/BarrenRecipes.cs); drop rates ours [I].
- **Pass 2, 2026-10-17: ADVANCED** — Dev: "start with a set of basic creatures, unlock more". The wiki's innate creature list has no Barren. Flameblade comes from the Dungeon Builder's Starter Set. (trace/0695/agent-leads2-c.md)
- **Need:** the source of the 12 non-elite Barren creature props (items 3156-3159, 3161-3164, 3167-3170; props
  2445-2459 without the elites) the wiki marks "Innate: No";
  no "Recipe:" item names or grants them (only the four Elite Barren recipes 3561-3564 exist), and the Dungeon
  Builder's Starter Set gives only 2 Flameblades and 1 Bowman (ItemUses.cs:85-96).
- **Searched:** dump names and grantIds, Recipes (no type-2 recipe for those items), Lumen Station recipes, the wiki
  pages and "Innate Creature Props (List)", patch notes (P4166: creatures unlocked by recipes).
- **Try next:** forum posts / videos of the Lumen Station creature section, 0.695 recipe tables, goal rewards of the
  "<creature> unlocked" goals.
- **2026-10-16 (item-sources-audit-695.md §3.2):** the 0.695 tables have no recipe for them either (no type-2 recipe,
  no Lumen Station row, no grantId). New evidence: the client text (0.589 and 0.695) holds "Recipe: Barren Bowman" …
  "Recipe: Barren Stormshot" names 574376-574387 and "This recipe will teach you how to place the Barren … on your
  Build Site." descriptions 574388-574399 for all twelve, so the recipe items were authored, but no item record of the
  live item list (44-CommandBase) uses those texts; and goal 478 Cry Havoc! asks to "Place the Barren Flameblade
  character from your Props tab" from the start of the Getting Started chain. The server keeps them innate (the
  client's data). Still to try: the item-definition ids next to the Elite Barren recipes 3561-3564 in other captures,
  forum posts on Barren recipes after launch.
- **CLOSED 2026-11-05 (client map):** Already closed by user decision (built 4afe1d7). Twelve 'Recipe: Barren ...'
  drop items (texts 574376-574399, Game/BarrenRecipes.cs) unlock the creatures; the drop rates are ours [I].

### L45. Wiki pages not found under their names; riddle goals (wiki-content-audit.md §2.8, gap 5.10)
- **CLOSED 2026-10-17 (pass 3, FOUND (4 of 5)):** Dark Desert Succulent (+ With Butterflies) = props 275 / 392 "Drylily Plant" (live internal name "desert succulent (dark with butterflies)"; wiki gallery caption). Glowing Jungle (Triple) Pendant Plant = flora OrbSingleGlow01 / OrbThreeGlow01, never a prop. Bowl of Apples: no model exists. Large Square Knotted Rope: model only, no prop. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED** — Rusty Sifter = Rusty Sifter (Small). Coiled Hanging Chain = Coiled Chain (Brass). The riddle goals are already built. (trace/0695/agent-leads2-c.md)
- **Need:** the item / prop behind Bowl of Apples, Coiled Hanging Chain, Large Square Knotted Rope, Dark Desert
  Succulent (+ With Butterflies), Glowing Jungle (Triple) Pendant Plant, Rusty Sifter (candidates in content.tsv); and
  the triggers the wiki marks "?" or "???" (Iron From Ice "Wood of iron burning", Ice Cold Brewskies, Better Than
  Reality, Hashtag Mutant!, Gosh It's Hot "Craziness in a volcanic area", Venison?, the riddle Likes).
- **Searched:** dump names (0.589 + 0.695 text), PropDefs both builds, client text, fuzzy / word-set matching
  (re/out/agent_wiki/audit.py), the wiki pages' Other Information.
- **Try next:** prop images on the wiki pages vs model names (145-PropBase), the wiki page histories in the dump,
  forum goal guides.

- **2026-10-16:** Iron From Ice is a Link goal (description 574800 "Link anything to this most special of magic fire
  colors"; its name sits in the Link-goal block 574756-574760): one of the seven Magic Fire Mote Emitters (567308-567323).
  Which colour "wood of iron burning" means: still open (burning iron's flame colour is orange-gold — a hint, not proof).
- **2026-10-17 FOUND (Iron From Ice, inferred strong):** "Iron From Ice" is episode 1 of Telltale's Game of Thrones
  (House Forrester of Ironrath, https://ttgot.fandom.com/wiki/Iron_From_Ice); in that setting ironwood ("wood of
  iron") burns with a blue flame (https://awoiaf.westeros.org/index.php/Ironwood). So the colour is **blue**: a Link
  to or from Magic Fire (Blue) (prop 1883, text 567308) or (Small Blue) Mote Emitter counts 964 (d2327b4). The other
  L45 items stay open.
- **CLOSED 2026-11-05 (client map):** Already closed (4 of 5 items found, trace/0695/agent-leads3-b.md /
  agent-leads2-c.md). Iron From Ice = a blue Magic Fire link [I strong]. The remaining '?' goal triggers are server
  goal data, not client code, and the client map adds nothing. If the user wants the last riddle triggers chased, use
  the design/wiki page histories and forum goal guides.

### L46. Titles with no known goal: Strip Miner, Deforester, Curator (wiki-content-audit.md §3.5)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN [P]):** No goal of the 898 in the Feb 2017 capture grants 3925 Strip Miner, 3926 Deforester or 4363 Curator (achievement and objective bundles scanned); the "…ium?" / "Teak" capstones 642 / 644 give 80 Lumens only. The server awarding none is right (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — — (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED** — Curator = goal 576977 "My Life, It Used To Be Incomplete" / "Swap Meet Established" (never live). In 0.695 "Curator" 577736 sits among the giveaway titles. Strip Miner / Deforester = the "Obtain …ium?" / "What About Teak?" capstones (I). (trace/0695/agent-leads2-c.md)
- **Need:** which goals awarded title items 3925 Strip Miner, 3926 Deforester ("finally got enough burled wood!") and
  4363 Curator.
- **Searched:** capture reward bundles, the wiki dump (no page names them), client text around the title names.
- **Try next:** announcement texts near 575528-575546 (Achievements.cs AnnouncedTitles comment), forum posts.
- **CLOSED 2026-11-05 (client map):** Already closed by design [P] (pass 4). None of the 898 goals in the Feb 2017
  capture grants 3925, 3926 or 4363. Titles are awarded only by server goal and reward data, so the client map cannot
  add a grant path.

### L47. The .cpa sections after the tile records, and its manual template placements (architecture-leads.md, Caves)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN (islands)):** On the 0.695 islands every manual record is (rot, 4, 76) = the cavern graveyard, built (0fb9cc4). Ids 61 / 75 occur only in the v12 alpha continents 325-384, which the server does not serve (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED (+neg)** — Template ids 61 / 75 / 76 are in neither VoxelSystemTemplates (2-30) nor ExportedTemplates (2-41). Built: graveyard template stamped 0fb9cc4. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED (major)** — The client never uses the manual templates (their only collector has no reference), so the server must stamp them. LayerInfo, CavernInstanceData and the manual-template record decoded across all .cpa files (trace/0695/agent-leads2-d1.md)
- **Need:** the layout and content of CavernInstanceData, LayerInfo, CaveTileObjectGaps / CaveRoomObjectGapData and
  **ManuallyPlacedExportedTemplateData** in ContinentCavePlacements[N]_*.cpa — which exported templates (cavern ruins,
  outposts?) were placed into caves statically, versus the Environment Server's ruin-layer jobs (also feeds L12).
- **Found so far:** class names (RTTI); CavePlacementAsset ctor / arrays at 0.695 part_0161 ~28265-28900; loader
  FUN_143ff1310 / 0.589 FUN_143f2d420; the emulator (CavePieces.cs) reads only the 39-byte tile records.
- **Try next:** the readers of those arrays (callers of the Array vftables in part_0161), then parse every .cpa.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (pass 4). On the 0.695 islands every manual .cpa
  record is template 76, the cavern graveyard, and that is stamped (0fb9cc4). Ids 61 / 75 occur only in the v12
  continents 325-384, which the server does not serve. The client never uses the manual templates: their only
  collector has no reference (agent-leads2-d1.md).

### L48. Layouts and transport of the server-only messages (architecture-leads.md L8)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Need:** fields of ZoneAddClaim / ZoneAddAllClaims, ConsumeAttachmentZoneRequest / Response, OffGridPasteZoneRequest,
  EnvServerResponse, Spawn / DespawnExportedTemplateRequest, WorldKick*, LockStatusQuery / Reply,
  InternalConnectionBypass, GatewayProfilerRegistration, Pathing / EnvServer monitor responses; and whether servers
  used the gateway's internal tunnel packets or direct links.
- **Searched:** RTTI both builds (no classes), the 0.695 decompile outside the id registry (no use), design/forum.
- **Try next:** other client builds (internal / test) that may include server classes; the client-visible sibling
  messages with the same payload (e.g. ClientSelectionAreaRequest vs ZoneSelectionAreaRequest, OffGridPasteClientRequest
  vs OffGridPasteZoneRequest) as a starting layout; developer posts.
- **CLOSED 2026-11-05 (client map):** Closed by design 2026-10-18 (agent-leads4.md). Grepping the client map
  (functions-hand.tsv) for OffGridPasteZone, ZoneAddClaim, LockStatusQuery and InternalConnectionBypass finds nothing
  [P negative]: the 0.695 client has no code for these server-only messages beyond the id registry. The server's own
  layouts stay ours [I], as documented in agent-leads4.md.

### L49. The .vfm cave meshes: submesh meaning and the mesh → .cav voxelisation (architecture-leads.md, Caves)
- **CLOSED 2026-10-17 (pass 2, FOUND):** .vfm planar submeshes = the .cav connection records (92 of 92 match). The 36-index box = the tile's frame (.cav = .vfm shifted so that box is centred) (trace/0695/agent-leads2-d1.md)
- **Need:** what the 36-index (box) and 180-index submeshes mark (connections / caps?) and the transform between a
  .vfm (metres, centred) and its .cav box (e.g. Cap01 .vfm z ±16 m vs .cav z −9.6..19.2 m).
- **Found so far:** full .vfm layout (all 37 parse); same base names and commit minute as the .cav files.
- **Try next:** compare each .cav's air voxels with its mesh (scale 0.4 m, axis swap); the generator's connection
  matching code (FUN_144030970 "connection hash").
- **CLOSED 2026-11-05 (client map):** Still CLOSED (pass 2, FOUND). The .vfm planar submeshes are the .cav connection
  records (92 of 92 match), and the 36-index box is the tile frame. Nothing in the client map contradicts this.

### L50. What live did with the GatewayId in CharacterLoginRequest (architecture-leads.md L6)
- **CLOSED 2026-10-17 (pass 3, FOUND (source) [P]):** `GatewayId` is read from the client's main config object with no section, the same place as the launcher arguments `SessionId`, `Ticket`, `Server`, `StationId`, `CasSessionId`; that object parses the command line (`key=value` words) before and after ClientConfig.ini / LocalConfig.ini. So it is a launch argument (`GatewayId=N`), not only an ini key. Live's launcher never passes it in any file we have → 0 Built: comment fixed 88fa629. (trace/0695/agent-leads3-a.md)
- **Need:** whether the login server honoured the ClientConfig.ini `GatewayId` (u32, default 0) sent after the locale
  in CharacterLoginRequest (FUN_1430b3cb0 / 0.589 FUN_14300d920).
- **Searched:** both decompiles (only the read), the installs' ClientConfig.ini (no GatewayId key).
- **Try next:** design/forum and wiki for GatewayId / ClientConfig tweaks; old launcher configs; runtime with a
  non-zero value against our login server.
- **CLOSED 2026-11-05 (client map):** Already closed [P]. The client map line for FUN_1430b3cb0 confirms the same
  thing: the character login request sends locale, GatewayId from config, character guid and server id. GatewayId is a
  launch or config key (agent-leads3-a.md), and live's launcher never passed it.

### L51. CaveManager's cave filter for the underground teleports (architecture-leads.md, Caves)
- **CLOSED 2026-10-17 (pass 3, FOUND [P]):** A "cave beginning location" is a .cpa tile record with byte 32 set. Its type is byte 38: 1 = surface entrance, 2 = Pioneer isolated cavern, 3 = cavern graveyard (Graveyard01, tile 111). Only type 3 goes into the random-pick table: exactly the 81 Graveyard01 pieces of each classic island. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED** — The filter is the cavern record's type byte. AddCave FUN_143f813e0 enters only type-3 caverns in the random-pick tables. (trace/0695/agent-leads2-b.md)
- **Need:** what value GetRandomCaveBeginningLocation (FUN_143f84420 / 0.589 FUN_143ec0890) compares with node +0x60
  (`*param_5`) when choosing a random cave, and what a "cave beginning location" is (entrance, cavern, layer start).
- **Searched:** the three CaveManager functions (no caller or pointer in the client).
- **Try next:** the CaveManager load path (who fills +0xd78 / +0x1480 / +0x14b8: likely the .cpa CavernInstanceData,
  L47); PacketTeleportRandomUndergroundRequest / NextUndergroundReply layouts (agent #3).
- **CLOSED 2026-11-05 (client map):** Already closed [P]. A cave beginning location is a .cpa tile record with byte 32
  set, and byte 38 is its type (1 = entrance, 2 = Pioneer cavern, 3 = graveyard). AddCave FUN_143f813e0 puts only type
  3 into the random-pick table (trace/0695/agent-leads3-c.md). Nothing new in the client map.

### L52. PropBase 0x0A ListReply: is the 0.695-only prop list send justified? (trace/0695/coverage-695.md §4.7)
- **CLOSED 2026-10-17:** the 145-PropBase dump parses byte-exactly with the shared 0.589 / 0.695 reader; the send is fine for both. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — The 145-PropBase dump parses byte-exactly with the shared 0.589/0.695 reader, so 0.589 can read it (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether the captured prop list LandmarkEmu sends only to 0.695 clients (MiscHandler.cs:283-287,
  Resources/PacketDumps/145-PropBase, PropBase sub 0x0A) is readable by the 0.589 client, and what its body is.
- **Found so far:** both builds have the same reader (0.589 FUN_142f0bc80 = 0.695 FUN_142faa9b0, code "same"; Prop
  dispatcher 0.589 FUN_142f1b980 / 0.695 FUN_142fba9f0 case 0xA identical), so "0.589 has no reader" (the comment
  at MiscHandler.cs:283) is not supported by the client code. The dump's first body bytes (u64 guid, then 01 be 07 …)
  were not matched against the reader (header part FUN_142fa8940: bool, u32, u64; element FUN_142fa7e30: str, u32,
  str, str, 6 × u32 …).
- **Searched:** both decompiles (readers, dispatcher cases); the dump's first 48 bytes.
- **Try next:** walk the dump with the pkt.py layout of FUN_142faa9b0; a 0.589 test with the send un-gated (backup,
  test copy).
- **CLOSED 2026-11-05 (client map):** Already closed [P]. The 145-PropBase dump parses byte-exactly with the shared
  reader (agent-leads-sweep.md). Nothing new.

### L53. Packet classes with no compiled vtable reference: class ↔ sub (coverage-695.md §2, §11)
- **CLOSED 2026-10-17 (pass 3, ADVANCED [P] → CLOSE-BY-DESIGN):** Grief 0xC0 dispatcher FUN_142ee1bf0: sub 1 SetGriefPoints, sub 2 SetGriefLevel (FUN_142ee1850, old → new level texts), sub 3 Reset = header only (zeroes state inline). Method for the rest: per-family dispatcher on demand; every family is unchanged in 0.695 (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — re/tools/packetids.py drops every namespaced id name (`\w+` doesn't match `::`), which loses 135 rows in 0.589. The 0.695 registry FUN_1434c7940 gives 1,397 rows; 23 of the 108 non-PlayerUpdate L53 classes now have a registry sub (trace/0695/agent-leads2-a.md)
- **Need:** the sub-opcode of 176 packet classes (108 outside PlayerUpdate) that appear in both RTTIs but are never
  referenced by vtable in either decompile (header constants not compiled), e.g. Encounter* replies,
  ClientActivityLaunch*, Groups RemoveGroup, Vehicle*, Gaq*.
- **Found so far:** their families' dispatchers / zone closures compare equal 0.589 vs 0.695 (coverage-695.md §9), so
  their 0.695 status is "unchanged"; PlayerUpdate ones are covered through the id table and the per-case comparison.
- **Searched:** both decompiles for `Class::vftable` and the vtable addresses from re/out/rtti*.tsv (no hit).
- **Try next:** match each class's destructor (RTTI slot 0) to the dispatcher case that calls it (sd_*.tsv case
  calls, re/out/agent_coverage), or the RTTI COL / type descriptor references in the exe.
- **CLOSED 2026-11-05 (client map):** Closed by design 2026-10-17. Every family's dispatcher is the same in 0.589 and
  0.695, and subs are found per family when needed (registry FUN_1434c7940 gives 1,397 rows). The client map confirms
  the Grief dispatcher FUN_142ee1bf0 (sub 1 / 2 call their handlers, sub 3 resets the state). Other examples it
  resolves: PlayerUpdatePacketMobMovement registers as 0x26/0x72 (FUN_1434c7d50), and SetSpawnerActivationEffect is
  case 0x22 of FUN_142cdfa60.

### L54. Tokenised rich text: producers other than the prop property editor (trace/0695/ui-trace-695.md, Chat)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing) + mail checked):** Mail needs no server escaping. The client HTML-escapes subject and message (FUN_142d08920: & < >), and the mail window does not detokenise. (trace/0695/agent-leads3-c.md)
- **FOUND 2026-10-17 [P + runtime]:** the chat window detokenises every line it shows (ChatDocumentClass.detokenizeText), and a /say carrying the tokens reached the client's chat layer unchanged (re/test/chat_trace.js) — players could inject markup. The server now neutralises the tokens in chat, guild MOTD / description and site names (Shared/Game/RichTextTokens.cs). Harness 2026-10-17 on the rebuilt test world: the same /say is relayed as `[font color="#FF0000" size="28"]RED TOKEN TEST[/font]` (world log [Chat]), i.e. plain text.
- **Sweep 2026-10-17: NEEDS-RUNTIME** — — (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** which text reaching Chat / NotificationWindow / SpeechBubbleWidget can carry the `~[~ ~]~ ~a~ ~q~` tokens
  (all three detokenise every line in 0.695): only story text from props, or also chat typed by players, mail, system
  messages; and so whether the server must strip or escape these tokens in player chat.
- **Found so far:** the only producer is LargeTextInput.tokenizeText (re/as3_695/InstancePropertyEditor/scripts/controls/
  LargeTextInput.as 239-250).
- **Searched:** both Landmark64.exe images (byte search `~[~`, `~]~`, `~a~`: 0 hits; `~q~`: 2 hits in each build, 0.589 too, not found as a
  string in either decompile),
  0.695 Resources/Scripts and UI/Default Lua / XML (0 hits), every exported 0.695 / 0.589 swf script (only LargeTextInput and the three
  consumers).
- **Try next:** the unchanged swfs' exports in re/as3 for HTML building of chat input (ChatInput / Hud), forum posts
  on "colored text in chat", runtime: type `~[~b~]~` in chat on a 0.695 client against our server and watch the log.
- **CLOSED 2026-11-05 (client map):** Already closed [P + runtime]. The chat window detokenises every line it shows.
  Mail is HTML-escaped by the client (FUN_142d08920) and the mail window does not detokenise. The server neutralises
  the tokens in chat, guild MOTD / description and site names (Shared/Game/RichTextTokens.cs), and the harness
  confirmed it (agent-leads3-c.md).

### L55. SetClaimAdventureFlag "current claim" sentinel (ui-trace-695.md, BuildModeTimeWidget; packets-695.md §6)
- **CLOSED 2026-10-17:** DAT_145476ff0 = 0 [P]; nothing to change. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — DAT_145476ff0 = 0 [P] (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the value of DAT_145476ff0, which FUN_1435e6470 compares the Lua claim argument with before substituting
  the current claim (+0x348). The UI passes 0 (TimePanel.as 405-420); packets-695.md §6 says -1.
- **Found so far:** DAT_145476ff0 lies in .data beyond the raw size (zero-initialised); the 0.695 decompile has five
  reads (part_0113 7740-9307) and no write, so 0 is the likely value.
- **Searched:** decomp_all_695 for every reference to DAT_145476ff0; the exe section table.
- **Try next:** a static initialiser that writes through a pointer (xrefs in Ghidra re/Landmark695), runtime read
  with Frida (rules: never kill the runner with hooks attached), or the packet a 0.695 client sends when a checkbox is
  toggled (claim guid field).
- **CLOSED 2026-11-05 (client map):** Already closed [P]. DAT_145476ff0 is 0: zero-initialised .data with no writer
  (agent-leads-sweep.md). The UI also passes 0, so 0 means the current claim.

### L56. New Lua bindings with no caller found (ui-trace-695.md, Lua bindings)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN [P]):** None of the five bindings sends a packet (luabind_695 "sends packet" empty); SetEyeSlotIndex only changes the character-select preview value. Whatever calls them, the server sees nothing new (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — Tool.GetCursorSmoothing has a caller: ModalToolBrushOptionDefinitions.txt row 45, ACTIVATED_LUA_CHECK_FUNC. The other five still have none. (trace/0695/agent-leads2-b.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — No caller in any Lua, UI, ScriptsBase.bin or pack (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** who calls CharacterSelect.GetEyeSlotCount / SetEyeSlotIndex (FUN_1435da2c0 / FUN_1435da360),
  Mesh.Populate / GetMeshesFilteredByAvailability (FUN_1436080e0 / FUN_143608160), Ui.Get/SetAmbientVolume
  (FUN_1435ce900 / FUN_1435ce760) and Tool.GetCursorSmoothing (FUN_1436066e0) — or whether they are unused.
- **Searched:** the 29 exported new / changed 0.695 swfs (re/as3_695), 0.695 Resources/Scripts, UI/Default, UI/Admin
  Lua / XML, UI/ScriptsBase.bin, InputProfile_Default.xml (only ToggleCursorSmoothing and GameSettings.*AmbientVolume
  have callers). The unchanged swfs are byte-identical to 0.589, which lacks these bindings.
- **Try next:** Lua / swf inside Resources/Assets packs (re/tools/pack.py index), UI/TestMod, native callers of the Lua
  globals (`FUN_142edbdb0` call sites with these names), CharacterCreate eye slots in CharacterCreateOptions tables.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (pass 3, close-by-design [P]). None of the five Lua bindings sends
  a packet. The client map's Lua-binding lines confirm they only change local UI or preview state.

### L57. Design materials confirmation: how the cost line showed the server's total (ui-trace-695.md)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Settled 2026-10-17 (DesignMaterials re-sends the currencies). (trace/0695/agent-leads3-c.md)
- **SETTLED BY DESIGN 2026-10-17:** the widget draws its cost line at initialize (invalidate "Text", TotalLumens of PointOfSale row 0) and again only on a `Character.Currencies` change (TemplateConfirmationWidget.as 62-63, 89-117, 176-178); FUN_14310c290 writes only PointOfSale. Our server re-sends the currencies right after 0x1E (Game/DesignMaterials.cs, `session.SendCurrencies()`), so the line shows the total whichever way live did it; a re-send of unchanged currencies is harmless. Whether live sent it stays a history question only.
- **Sweep 2026-10-17: NEEDS-RUNTIME** — — (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether the live server followed TemplatePacketPurchaseTemplateMaterialsDataResponse (0xF0/0x1E) with a
  currency update, because TemplateConfirmationWidget redraws its "Total Lumen Cost" line only on
  `Character.Currencies` changes (TemplateConfirmationWidget.as 63, 178; PointOfSale events only invalidate the list,
  173), and the widget opens before the response arrives.
- **Searched:** TemplateConfirmationWidget.as, SelectedTemplateDocumentClass.as 359-365, hudstate.lua
  OnOpenTemplateConfirmation, the 0x1E handler FUN_14310c290 (fills `Character.Templates.PointOfSale` only).
- **Try next:** forum / patch notes 14 Jul 2016 on "Get Resources" screenshots; runtime on a 0.695 client (does the
  line update when the response arrives?); whether FUN_14310c290 or its caller touches `Character.Currencies`.
- **CLOSED 2026-11-05 (client map):** Already CLOSED by design 2026-10-17 [P]. TemplateConfirmationWidget.as redraws
  the Total Lumen cost line only at init and on Character.Currencies changes. FUN_14310c290 (0xF0/0x1E) fills only
  Templates.PointOfSale. Our server re-sends the currencies after 0x1E (DesignMaterials.cs), so the line is right
  either way. Whether live re-sent them is history only: a 0.695 runtime test or 14 Jul 2016 screenshots could show
  it, but the server does not depend on it.

### L58. Interaction glow missing on the 0.695 client (first in-world test, 2026-10-15)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing)):** Runtime 2026-10-17: the flag arrives; no change. (trace/0695/agent-leads3-c.md)
- **FOUND 2026-10-17 (runtime, re/test/interaction_probe.js):** on 0.695 every flagged guid was in the entity table and its indicator was created (Spire pads, crystals, 81 cave crystals at login) — the flag is not dropped; the 10-15 "missing glow" was timing / a fading outline. No server change.
- **Sweep 2026-10-17: ADVANCED → NEEDS-RUNTIME** — The 0x6B path is identical in both builds; the flag is dropped if the guid is not yet in the +0x50 table (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** why the NPC / player near the spawn shows the purple "interactable" outline on the 0.589 test client but
  not on the 0.695 one, at the same spot with the same server data.
- **Found so far:** the server sent PlayerUpdate 0x6B DynamicInteractionFlagging three times to each session
  (console.log 23:51:45 / 23:53:42); neither build's main PlayerUpdate dispatcher has a case for it (0.589
  FUN_142c45fa0, 0.695 FUN_142cdfa60), both route it to the proxied-packet handler, and the 0.695 one
  (FUN_142d54c10) reads the sub as a u32, matching ClientWire695. Screenshots: 0.589 taken right after loading, 0.695
  about a minute later, so it may be timing (a fading outline) rather than a lost flag.
- **Try next:** screenshot both at the same moment after load; follow FUN_142d54c10's 0x6B branch to the flag write
  (0.589 FUN_142ee6aa0 sets entity +0x1461 bit 0x40) and compare the 0.695 target; Frida read of the flag on 0.695.
- **CLOSED 2026-11-05 (client map):** Closed by runtime evidence (2026-10-17, re/test/interaction_probe.js). On 0.695,
  every flagged guid was in the entity table and got its indicator. The 0x6B flag is not dropped. The missing glow was
  timing or a fading outline. highlight-a-client.md has since traced the outline slots, colours and reach [P].

### L59. Leaderboards: who called them and what the reply looked like (trace/architecture/world-channel-service.md)
- **CLOSED 2026-10-17 (pass 2, FOUND (negative)):** ClientLeaderboardManager has only a destructor: no reader, no caller (trace/0695/agent-leads2-d1.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — No caller of Leaderboard.* anywhere (Lua, UI, packs) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether anything in Landmark asked for leaderboards, and the layout of the replies.
- **Found so far:** Lua natives Leaderboard.GetLeaderboard (FUN_143527e40 → ProfileStatsPacketGetLeaderboard 0xCA/6,
  send FUN_143257af0, World) and GetPlayerLeaderboardEntry (FUN_143527f50 → 0xCA/8, FUN_143257b80, World);
  LeaderboardPacketGetPlayerStats 0xC6/2 goes on Zone (FUN_143257bf0). The reply ids ProfileStats 0x7 Leaderboard /
  0x9 PlayerLeaderboardRow are in the id table with **no client class or reader** (coverage-695.md 0xCA), and
  ClientLeaderboardManager exists in RTTI (trace/managers.md).
- **Searched:** re/as3, re/as3_695, 0.589 install UI/*.lua / *.xml for "Leaderboard." / GetLeaderboard (no caller);
  luabind.tsv; family files 00C6 / 00CA.
- **Try next:** ClientLeaderboardManager's vtable / data sources (a reader may be inline there); Resources/Scripts and
  UI/ScriptsBase.bin; the pack index (re/tools/pack.py) for leaderboard UI; forum / wiki for in-game leaderboards.
- **CLOSED 2026-11-05 (client map):** Confirmed negative with the client map. ClientLeaderboardManager now also has a
  constructor (FUN_1433044f0) and two senders: FUN_1433049a0 sends 0xCA/6 GetLeaderboard and FUN_143304a30 sends
  0xCA/8 GetPlayerLeaderboardRow. The Lua bindings FUN_1435d99e0 / FUN_1435d9ae0 call them. Still no reader for the
  0xCA/7 or 0xCA/9 replies: FUN_1434c8d50 only registers debug names, and fn.py -x finds no callers in the decompile
  text. No Lua or UI caller either (sweep). FUN_1441ea440 ('social leaderboard' score insert) is reached only by
  address, with no packet link. Nothing asked for leaderboards in Landmark.

### L60. Teleport queue: what opens the queue prompt and what PostQueueNotify carries (world-channel-service.md)
- **CLOSED 2026-10-17 (pass 2, FOUND (confirmation)):** PostQueueNotify uses only its text id. The queued pair is the client's own last TeleportRequest {world, zone} (trace/0695/agent-leads2-d1.md)
- **Need:** who creates the Game Action Queue item GaqItemTeleportToZoneRequest (vtable 14469e3b8; accept
  FUN_14332d5b0 → FUN_143350e00(…, 1) → PacketTeleportToQueuedLocation 0xFC/6 {u32, u32 from teleport manager +0x30 /
  +0x34} on World; decline FUN_14332f7b0 → PacketTeleportCancelQueue 0xFC/7 FUN_1430c6430, World), what the fields of
  PacketTeleportPostQueueNotify 0xFC/5 mean (reader FUN_1430c2960: u8, u32 × 4; handler FUN_1430c7580 → GameEvents
  OnPlayerTeleportPostQueueNotify), and when live queued a teleport (landscape full? instanced zone?).
- **Searched:** 0.589 install UI Lua (only Dialog.lua:69 OnCancelTeleportQueueButtonClicked → Teleport.CancelQueue; no
  OnPlayerTeleportPostQueueNotify handler), re/as3 / re/as3_695 (no TeleportToQueuedLocation), family file 00FC.
- **Try next:** callers of the GaqItemTeleportToZoneRequest ctor (vtable reference in both decompiles); FUN_1430c7580's
  second half (what it stores at +0x30 / +0x34 and whether it adds the GAQ item); patch notes for "queue" + "landscape".
- **Found 2026-10-17 (E.8):** the travel queue's client side is the login-queue object in state 2: zone packet PacketLoginQueueStatus 0xE0 (FUN_143171ae0 → FUN_14368afa0; same fields as login tunnel type 3 plus four unused u32) opens and updates the queue dialog; the client leaves it only by TeleportToQueuedLocation 0xFC/6 or TeleportCancelQueue 0xFC/7 (FUN_143173a90 / FUN_143171570, both close it with FUN_14368acd0), carrying two u32 from the queue object +0x30 / +0x34 — set by PacketTeleportPostQueueNotify (to confirm). A zone-side hold tried on 2026-10-17 showed the dialog stays open without them.
- **CLOSED 2026-11-05 (client map):** Closed in pass 2 [P]. PostQueueNotify uses only its text id. The queued pair the
  client sends back is its own last TeleportRequest {world, zone}, kept at queue object +0x30 / +0x34. The client
  opens and updates the queue dialog from PacketLoginQueueStatus 0xE0 in state 2 (E.8).

### L61. Logout to character select without a reply: what the client does at its 60 s deadline (world-channel-service.md)
- **CLOSED 2026-10-17:** the client gives up with "Timed out while waiting for a relogin session." and shuts down; the server answers in time (admin2). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — The client gives up with "Timed out while waiting for a relogin session." and shuts down (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the client's behaviour when PacketCharacterSelectSessionResponse 0xF7 never arrives (the World-channel
  back end down or restarting): FUN_142cbead0 (0.589) sets game +0x324a0 = now + 60000 when it sends
  PacketCharacterSelectSessionRequest 0xF6 on World; FUN_142c38920 tests "deadline set".
- **Searched:** the writers / readers of +0x324a0 in re/decomp_all (FUN_142cbead0, FUN_142c38920; callers at
  part_0073 ~13801, part_0074 ~666, part_0098 ~5655 not followed yet); MODLOG 2026-10-09 logout notes (state 0x15
  WaitingForReloginSession → 0xF7 → 0x16 / 0x17).
- **Try next:** follow the three callers of FUN_142c38920 to the expiry branch; a test in the isolated Docker copy with
  the world-channel container stopped (client log + run state).
- **CLOSED 2026-11-05 (client map):** Already closed [P] (sweep, agent-leads-sweep.md). At the 60 s relogin deadline
  the client shows 'Timed out while waiting for a relogin session.' and shuts down. The server answers 0xF7 in time.

### L62. Commerce session ticket and Spice web auth: who asked and where the ticket went (world-channel-service.md)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: ADVANCED [P]** — The windows that would start a Spice REST action (GameCode → `PromotionalScreen.RedeemCode`, StationCashPurchase → `InGamePurchaseStoreScreen.FundWalletWithPaypal / Sms`, CreditCard*) are loaded (UI/Default manifest) but nothing opens them: no Lua, XML, data table or native shows them. Only the in-game web pages could (L137). 0x78 {false} (built) is the right answer for good (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — Commerce session = ticket for 12 Spice REST actions (`https://<host>/rest/commerce/<id>/<action>`). The SpiceWebAuthUrl senders are dead Built / done: 0x77 answered with 0x78 false (ef483fb). (trace/0695/agent-leads2-d1.md)
- **Need:** when the client requests a commerce session (PacketCommerceSessionRequest 0x77, built in FUN_142ca25a0,
  World; called only from ClientInGamePurchaseManager vtable 144666448 slot 15 FUN_143596940) and what the in-game
  browser posts the returned ticket to (handler FUN_143972530: "Total time for session ticket retrieval", adds form
  field "sessionID" to a pending browser request and POSTs it; failure text "Failed to request commerce session.");
  same for PacketInGamePurchaseSpiceWebAuthUrlRequest 0x45/0x2A (sends FUN_1431a3f40 / FUN_1431b9080) → 0x2B.
- **Searched:** decomp callers of FUN_142ca25a0 / FUN_143596940 (none direct: vtable slot), callgraph.tsv,
  docs/showcase.md (the Showcase pages never needed it so far).
- **Try next:** who calls ClientInGamePurchaseManager slot 15 (the browser / CEF glue around FUN_143972360,
  FUN_143978880; slot 9 FUN_143596630 builds a "&service=http%3A%2F%2Fwww.soe.com" ticket URL); runtime: log the
  0x77 send while browsing the Showcase on the real client.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-18. The client map adds only names. FUN_142d3bac0 sends
  PacketCommerceSessionRequest 0x77 and is reached only through FUN_143649720, which is ClientInGamePurchaseManager
  vtable slot 15 (rtti_695.tsv) and has no direct caller. FUN_143a2a410 posts the queued Spice REST requests once the
  ticket arrives. FUN_1432569c0 handles 0x45/0x2B (error, or open the URL externally or in the in-game web view).
  FUN_143264160 sends 0x45/0x2A with type 5. 0x77 answered with {false} stays right.

### L63. World-channel requests with Lua natives but no UI caller found: lobbies, mini-game invites, quizzes, requisitions, encounter matchmaking, telemetry bodies (world-channel-service.md)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN [P neg]):** The data-table Lua columns (new space) hold none of the lobby / quiz / requisition / Wall-of-Data natives (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — The match-invitation and mini-game-invite response senders are dead in 0.695 (trace/0695/agent-leads2-d1.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — No caller in Lua, UI or packs (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether Landmark's UI ever sent JoinLobbyGame family 0x67 (Create / Join / Leave / Start / LeaveLobby;
  natives CreateNewLobbyGame FUN_14351f500, JoinLobbyGame FUN_14351f5a0 …), PacketInviteAndStartMiniGame 0xAD/1, /3,
  QuizRequest 0xAF/1, /3 (RequestQuiz FUN_14353e010), RequisitionItems 0x6E (FinishRequisition FUN_1434ff7a0),
  EncounterMatchmaking::MatchInvitationResponse 0x8A/0xA, and the bodies of the telemetry messages
  PlayerUpdatePacketUpdateSteamInfo (FUN_142f3c790, sends when SteamUser's id differs from +0x100), PacketClientLuaMetrics
  (FUN_142cc0b10), WallOfData* (Marketplace FUN_1435162f0 …, UIEvent FUN_14351c5c0), ItemReview::PacketOptInAccount
  (FUN_143539b80).
- **Searched:** re/as3, re/as3_695 and the 0.589 install UI Lua / XML for the native names (no hits for
  JoinLobbyGame, CreateNewLobbyGame, RequestQuiz, FinishRequisition, MarketplaceCategorySelected, SetWallOfData,
  OwnerMatchmakeActivity); luabind.tsv; family files 0067 / 0068 / 00AD / 00AF / 006E / 008A / 010B.
- **Try next:** Resources/Scripts and UI/ScriptsBase.bin (compiled Lua), the pack index, GAQ item classes that call
  the 0x1433509a0 / 0x143350a40 response functions (mini-game / match invitations), runtime log of channel-1 traffic in
  a long play session (console.log "Channel: 1").
- **CLOSED 2026-11-05 (client map):** Already CLOSED by design 2026-10-17 [P neg]. No Lua, UI, pack or data-table
  caller exists for the lobby, quiz, requisition and Wall-of-Data natives (agent-leads3-a.md). The match and mini-game
  invitation response senders are dead in 0.695 (agent-leads2-d1.md). The client map's hand summaries add no new
  callers.

### L64. Guild mail: how a player addressed a mail to a guild (trace/architecture/social-service.md §3.1)
- **CLOSED 2026-10-17 (pass 3, FOUND (UI path) [P]):** The only guild "Send Mail" in 0.695 is the guild roster radial menu (RadialMenuButtons row 48, menu type 6, text 564058) → `Guild.OpenComposeWindowForTarget(memberGuid)` → GameEvents:OnComposeGuildMail(member name) → HudStateManager:SendGuildEmailMessage → compose window with To = that member's name. No guild-wide compose exists (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — No guild field and no guild compose UI. Text 564049 implies a guild named as the recipient [I] (trace/0695/agent-leads2-d1.md)
- **Sweep 2026-10-17: ADVANCED [P layout]** — ComposeRequest has no guild field: To names, ToGuid, Subject, Message, COD, attachments (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the compose path that sends a guild mail: mail result 0x11 "player tried to send guild mail and is not in
  a guild" (Mail.Error.Compose.PlayerNotInGuild 564049; result tables 0x14521a980 / 0x14521aa90) and mail kind 0x100
  shown as "[Guild] [*GuildName*]" / "Guild message sent from: [*PlayerName*]" (FUN_143585ac0 → FUN_143589e50, guild id
  in MailData's second u64) prove guild mail existed; what the client put in ComposeRequest for it (ToGuid +0x18 set
  from a data-source "ToGuid", FUN_143588240; a guild name in "To"?) is not found yet.
- **Searched:** 0.589 AS3 EmailComposeWindow / Inbox / EmailMessageWindow / GuildWindow / GuildInfoWindow /
  ContactWidget (no guild mail action; ToGuid only in ClaimFeedback), luabind.tsv (Mail.* natives), CodeStringMappings.
- **Try next:** 0.695 AS3 (re/as3_695) and its luabind; Resources/Scripts and UI/ScriptsBase.bin; slash commands
  (FUN_142ae3120 registrations, dynamic command lists) for a guild-mail command; forum / wiki for "guild mail".
- **CLOSED 2026-11-05 (client map):** Already closed [P]. The only guild Send Mail is the guild roster radial menu
  (RadialMenuButtons row 48). It calls Guild.OpenComposeWindowForTarget(memberGuid) and opens the compose window with
  To = that member. There is no guild-wide compose, and ComposeRequest has no guild field (agent-leads3-a.md,
  agent-leads-sweep.md).

### L65. Public numbered chat channels (General / Trade / Crafting / Newbie): wire identity and join (social-service.md)
- **CLOSED 2026-10-17 (pass 2, FOUND (by agent-chat.md)):** General = public id 0, the only public channel in 0.695; the client sets it up itself (trace/0695/agent-leads2-d1.md)
- **2026-10-17 (agent-chat.md, merged e-chat):** a public line carries a 38-byte block after the message, then on channel 9 a u16 channel id (0 = General, the only one; the client registers General itself as /1). The u64 after the position was read as a string (room lines reached nobody) — fixed. ChannelOn / Off and the bubble colour come only from Lua natives no shipped script calls; built anyway.
- **Sweep 2026-10-17: ADVANCED [P]** — OnAddChatChannel / OnRemoveChatChannel are never called from native code (the names are not in the exe) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** how a line on wire channel 9 (ChatChannels.txt row 10 "Public") says which public channel it belongs to,
  and how a client joins / leaves General: CommandPacketChatChannelOn / Off 0x1E/0x22 / 0x23 {string} on World (Lua
  Ui.ChannelOn FUN_143521850 / Ui.ChannelOff FUN_143521b30), ChatManager.lua OnAddChatChannel(label, channelName,
  defaultCommand, isPlayerCreatedChannel) / OnRemoveChatChannel (install Resources/Scripts/ChatManager.lua 382-391),
  and the unknown string after the position in PacketChat's trailing block (writer FUN_1432a93e0). Dev posts: General
  is a "custom chat channel" (P3672), joinable with server-kept membership (P1826, P1893, P4311), can be disabled in
  Chat Options (P5310).
- **Searched:** re/as3 (no ChannelOn / "General" caller outside soe utils), the 0.589 decompile for
  OnAddChatChannel (no native string reference), strings.tsv ("General" only in settings functions).
- **Try next:** who calls the Lua globals OnAddChatChannel / OnRemoveChatChannel (string hashes or the Lua event
  table near ChatManager), the room manager FUN_14357d8d0 (RoomInfoNotification kind 1 → tab), the chat options UI
  (ChatOptions .swf) for ChannelOn; runtime: Frida log of OnAddChatChannel arguments after a RoomInfoNotification.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (agent-chat.md / agent-leads2-d1.md). General is
  public channel id 0, the only one in 0.695, and the client registers it itself. A line carries the 38-byte block and
  then a u16 channel id on wire channel 9. Native code never calls OnAddChatChannel / OnRemoveChatChannel.

### L66. Friend presence fields, friend positions and friend groups (social-service.md §3.1)
- **CLOSED 2026-10-17 (pass 2, FOUND (most)):** Friend row columns, FriendStatus / ProfileInfo layouts, and the 10 s offline debounce proven (trace/0695/agent-leads2-d1.md)
- **Need:** the meaning of FriendData's online block (+0xcc…+0xec incl. the 5 × u32 FUN_14348c770), FriendStatus
  0x4D/9 (copied to the friend's +0x128…+0x138 by FUN_143493e80), FriendUpdateProfileInfo 0x4D/4 {str, 4 × u32},
  FriendUpdatePositions 0x4D/5 {u64, string, bool, 3 × u32} (FUN_143493a70, answer to CommandPacketFriendsPositionRequest
  0x1E/0x18 on World, Ui.GetFriendPositions FUN_1435189e0) — world / zone / position? —; how the stored friend groups
  (FriendUpdateExtraInfos 0x4D/0xB: HashListMap<IString, FriendExtraInfoEntry>, 3 strings per entry, FUN_143498ce0 /
  FUN_14348cd20) came back to the client (FriendData trailing string +0x108?); the time window of the client's
  offline debounce (FUN_143490ae0 stores guid + time at manager +0x78; FUN_143493150 checks it before UI_FriendOnline).
- **Searched:** the friend dispatcher FUN_143493360 and its handlers, ContactWidget / TeleportWidget AS3 (they use
  only FriendName / GUID / Online), luabind (ClientFriends.MoveFriends / CreateGroup …).
- **Try next:** readers of friend +0x118…+0x138 (map / teleport widgets, FUN_143497820 row refresh → data source
  columns), who expires the +0x78 map (the manager's update), MapWidget AS3 for friend markers; runtime with values.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (agent-leads2-d1.md): friend row columns, the
  FriendStatus / ProfileInfo layouts and the 10 s offline debounce are proven [P]. audit-wire-c.md confirms the 4D/1,
  /5, /6 readers match our writers. FriendUpdateExtraInfos subs 4 / 9 / 0xA (not handled or sent) are now tracked
  under L272.
- **Server change:** none (extra-info subs tracked in L272)

### L67. /who, the pending-mail notification, quick chat ids and chat-service-down texts (social-service.md)
- **CLOSED 2026-10-17 (pass 2, FOUND (b, c, d) + server bug):** NewMailInboxNotification needs a u16 count, or the 0.695 client drops it Built / done: new-mail notification u16 count fixed and client-verified ("You have 1 message.", ef483fb). (trace/0695/agent-leads2-d1.md)
- **Sweep 2026-10-17: ADVANCED (a)** — Wiki and forum: /who lists every player on the current server, with a count (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** (a) /who: 0x1E/0x1 WhoRequest has an id but no client class (only CommandPacketWhoReply, reader
  FUN_1432d6c80, WhoData FUN_1432d8e50 {string, i8, u32, u32, u32, u64}, "%d %s" UI_WhoCommandPlayersFound in
  FUN_14330f560) — which server command list registered /who and what the WhoData numbers are; (b) the Notifications
  0x01 entry for pending mail ("You have [*count*] message(s)", Mail.GAQ.*, FUN_14332b9a0) — type id and fields;
  (c) family / sub of QuickChatSendChatToChannelPacket (FUN_143290f30, hints 0xff / 8) and QuickChatSendTellPacket
  (Zone); (d) whether the client has any text for a tell / guild line that can't be delivered because a back end is
  down (PacketTargetClientNotOnline 0x1A, reader FUN_142bb13b0, is never sent today).
- **Searched:** RTTI (no WhoRequest class), family files 001E / 0046 / 001A, CodeStringMappings (Mail.GAQ keys).
- **Try next:** dynamic-commands.md world command list, FUN_14332b9a0's caller (GAQ item ctor) and its type switch
  FUN_143337930, the QuickChat send templates FUN_14329e500 / FUN_14329e680, the zone dispatcher's 0x1A case.
- **CLOSED 2026-11-05 (client map):** Already closed (agent-leads2-d1.md): (b) is Mail 0xF8/0xF
  NewMailInboxNotification and needs a u16 count (fixed, client-verified). (c) and (d) were found. (a) /who is built
  (Game/Who.cs). The client map confirms the WhoReply side only: reader FUN_1433bc350 prints "Who Results" through Lua
  UI params, and the WhoData list has its own ctor and dtor. There is still no WhoRequest class.

### L68. When live sent PacketClientServerShuttingDown 0x4C (operations.md)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** 0x4C is only a chat line (pass 2). Keep it out of the character-select hand-over; optional on a final stop (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — 0x4C only prints a chat line (no state change). Live's countdown text came from 0x5F (forum 2014) (trace/0695/agent-leads2-d1.md)
- **Need:** when the live server sent 0x4C (no body; zone dispatcher case 0x21 shows "The server has shutdown and
  logged you out.") — at every stop, only on forced stops, or never.
- **Found so far:** the emulator's shutdown sends players to character select with a fresh session instead (tested
  2026-10-14); 0x4C would undo that hand-over, so it is not sent.
- **Try next:** developer posts / forum threads about restarts quoting the message; captures; other callers of the
  message text (localisation key) in the client.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (pass 3, close-by-design; agent-leads3-a.md). 0x4C
  only prints 'The server has shutdown and logged you out.' (zone dispatcher case 0x21) and changes no state. Live's
  countdown text came from 0x5F. Keep 0x4C out of the character-select hand-over; it is optional on a final stop.

### L69. Gateway internal packet fields beyond the header sizes (trace/architecture/gateway-service.md §1.4)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** The tracker header sizes are profiler bookkeeping in shared engine code; the client never sends or reads opcodes 7 / 8 / 0x16 (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — The tracker's header table is now read: external 5 / 6 = 1-byte headers; internal 7 = 19 B, 8 = 13 B, 0x16 = 11 + 12·n (n at byte 7) (trace/0695/agent-leads2-d1.md)
- **Need:** the fields of live's internal gateway packets: opcode 7 (19-byte header), 8 (13-byte header), 0x16
  (11 + 12 × n, u32 n at offset 7) — which of 7 / 8 is TunnelPacketFromExternalConnection vs ...ToExternalConnection,
  what the remaining header bytes and the 12-byte ExternalDestination hold.
- **Found so far:** sizes and opcodes from ApplicationPacketTracker FUN_143c7a9c0 / 0.589 FUN_143bba9c0 (table set in
  ctor FUN_143c78d10); 0x16 = ToExternalConnectionList (ctor). Our layouts fill those sizes (gateway-service.md §3.4).
- **Searched:** RTTI classes 0x144949838-0x1449498b8 (only dtor slots), the 0.695 decompile (no other use).
- **Try next:** other client builds with server code; any serialiser for Gateway::InternalPackets in packs / DLLs.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (pass 3, close-by-design). The header sizes for
  opcodes 7 / 8 / 0x16 are only profiler bookkeeping in ApplicationPacketTracker FUN_143c7a9c0 (shared engine code).
  The client never sends or reads them, so their fields are server-internal and our layouts are free
  (gateway-service.md §3.4).

### L70. What live's gateway did when a back end was down (gateway-service.md §1.1, §3.5)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** The client only logs ChannelIsRoutable / ConnectionIsNotRoutable; holding vs dropping is the gateway's choice. Our 2026-10-16 rules stand (trace/0695/agent-leads3-a.md)
- **Need:** when ChannelIsRoutable / ConnectionIsNotRoutable were sent, the meaning of ChannelIsRoutable's second
  bool, and whether client packets for a downed channel were held or dropped.
- **Found so far:** layouts (opcode 7: channel bits, bool, bool; opcode 8: empty); the client only logs both
  (ClientGateway FUN_142df6310 / FUN_142d582a0, FUN_142df6370 / FUN_142d58300); NetInfo.log shows them at runtime.
- **Searched:** both decompiles (listener slots, receive switch FUN_143a4bd20), design/forum (no gateway posts).
- **Try next:** forum / wiki for "routable" or zone-crash player reports; patch notes about zone crashes keeping
  players connected.
- **Ours meanwhile (2026-10-16, gateway-service.md §3.5 notes):** ChannelIsRoutable per channel (0, 1, 3) when a
  channel loses / regains every back end that could take it, second bool false; ConnectionIsNotRoutable only at a login
  with no zone for the landscape (then wait like a hold); packets of an unroutable channel held (256), channel 1 to the
  world-channel service during a zone outage. Change when the lead is answered.
- **CLOSED 2026-11-05 (client map):** Closed by design [P], and the map confirms it. FUN_143a49ee0 reads
  ChannelIsRoutable (opcode|channel<<5, two bools) and FUN_143a4bd20 dispatches opcodes 7/8, but the client only logs
  them. Holding or dropping packets is the gateway's choice, so the rules of 2026-10-16 stand.

### L71. Who sends the gateway Logout (opcode 3) (gateway-service.md §1.1)
- **CLOSED 2026-10-17:** nobody: FUN_143a4bb50 is dead in 0.695 (only exception-table references). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — Nobody: FUN_143a4bb50 is dead in 0.695 (its only references are exception-handling tables) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the caller of FUN_143a4bb50 / 0.589 FUN_143993c70 ("Logout sent to the server. DisconnectTimeoutMs=%d,
  ForceDisconnectOnTimeout=%d.").
- **Searched:** 0.695 decompile callers (none), rel32 call / jmp scan (none), 8-byte pointer scan (none); one 4-byte
  .rdata reference at 0x145080210 (likely unwind data) — not checked.
- **Try next:** identify the .rdata structure at 0x145080210; the ExternalGatewayApi vtable thunks; runtime (Frida hook
  on FUN_143a4bb50 during Exit Game / logout).
- **CLOSED 2026-11-05 (client map):** Already closed in the sweep (agent-leads-sweep.md): FUN_143a4bb50 (gateway
  Logout opcode 3) is dead in 0.695. Its only references are exception-table entries. The client map lists no caller
  either.

### L72. Expected connections: how the login server announced a client to the gateway (gateway-service.md §1.2, §3.7)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** processExpectedConnectionsOnly is a server-side UdpLibrary option; the client is the connecting side. Our gateway's ticket check in LoginRequest does that job (trace/0695/agent-leads3-a.md)
- **Need:** where UdpParams.processExpectedConnectionsOnly (UdpLibrary, reader part_0133 ~36282) is checked and what
  "expecting" a connection meant (address, ticket?) between live's login server and gateway.
- **Searched:** strings (no ExpectConnection / expected-connection text), the UdpParams reader.
- **Try next:** the UdpManager connect-request path (callers of the params copy, field +0x180 of the params struct);
  other SOE titles' public UdpLibrary notes are NOT to be used as evidence (client only).
- **CLOSED 2026-11-05 (client map):** Closed by design (agent-leads3-a.md): processExpectedConnectionsOnly is a
  server-side UdpLibrary option, and the client is always the connecting side. Client map: the UdpManager ctor
  FUN_142b5cc90 only sets up the expect-incoming list, with no client use. Our gateway's ticket check in LoginRequest
  does this job.

### L73. Re-attaching a connected client to a restarted / different zone process (gateway-service.md §3.5, §3.6)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN (rest)):** The restart case is answered and built; zone-to-zone process hand-over is server-internal (names only in the client) (trace/0695/agent-leads3-a.md)
- **Need:** how to make the client drop the entities it holds when a restarted zone re-zones it on the same landscape
  (ClientBeginZoning keeps terrain and entities when zone name and id match), and whether live moved players between
  zone processes without a reconnect.
- **Found so far:** the client connects to a gateway only in run state 0xA (BaseClient vtable +0x118 = FUN_142d53aa0 /
  FUN_142cba700), so every zone change happens under one gateway connection; ClientBeginZoning handler FUN_142d60340 /
  FUN_142cc6ed0 → FUN_142d58cd0 / FUN_142cbf940 (same-zone flag set in Zone_DispatchPacket).
- **Try next:** read FUN_142cbf940's same-zone / different-zone branches (entity teardown), test a re-zone with a
  changed zone name or world id on the test client; dev posts about zone crashes.
- **Answered for the restart case (2026-10-15)** from our own research and a test: docs/terrain.md "Long teleports"
  already had it — ClientBeginZoning on the same landscape builds a fresh terrain engine and drops every entity except
  the player (FUN_142ee4930); entities *streamed during the load* are kept (MODLOG 107 duplicate refusals), so the
  zone holds streams until ClientIsReady. Built on it: the gateway holds the connection, a restarted zone re-attaches
  it and re-zones the client (WorldSession.OnReattach); 0.695 test: zone container killed and started, the client's
  NetInfo.log shows OnChannelIsRoutable 0 → 1 and Begin Zoning, no disconnect, chat and mail work after. Still open:
  whether live moved players between zone *processes* (§3.6) without a reconnect.
- **2026-10-16 (names found):** the zone base registry (0.695 FUN_1434ba530 part_0107 ~8313-8420 / 0.589
  FUN_14340c950) names server-only transfer messages with no client code: TransferPlayerToServer 0x09,
  PlayerTransferServerRequest / Reply 0x0B / 0x0C, WorldInitiatedPlayerTransferServer 0x16, ZoneToZonePacket 0x18,
  NpcTransferServer* 0x50-0x52, ZoneLogin* 0x04 / 0x05 (live-server-architecture.md "0.695" §3). So the engine had a
  zone-to-zone player handover [I]; layouts and whether Landmark used it are still open. A multi-zone build uses these
  names (internal-messages.md §1).
- **CLOSED 2026-11-05 (client map):** Still CLOSED. The restart / re-attach case is built (WorldSession.OnReattach).
  The zone-to-zone transfer names (TransferPlayerToServer 0x09, ZoneToZonePacket 0x18, NpcTransferServer* and others)
  exist only in the opcode debug-name registry FUN_1434ba530. The client map finds no reader or handler for them, so
  the hand-over between zone processes is server-internal.

### L74. Gateway command list and live's gateway flood limits (gateway-service.md §3.9, §3.10)
- **CLOSED 2026-10-17 (pass 3, ADVANCED [P] → CLOSE-BY-DESIGN (limits)):** Client side of dynamic commands fully read: source 1 → sent on channel 0, 2 → channel 1, 3 → gateway opcode 9, any other source → nothing is sent; a name already registered by any source is ignored ("Duplicate command from server"). Live's flood limits can't be seen from the client Built: start-up duplicate check 88fa629. (trace/0695/agent-leads3-a.md)
- **Need:** which slash commands the gateway registered (CommandList source 3) besides `/gatewayprofiler`, the layout of
  GatewayProfilerRegistration 0x1E/0x4D7, and any per-connection rate limits live's gateway applied.
- **Searched:** client strings for flood / throttle / rate limit / "too many" (none for the gateway; only
  UdpParams.incomingLogicalPacketMax and the InRate / OutRate / LatencyMs config keys); DynamicCommands texts.
- **Try next:** forum / wiki for gateway or "/gatewayprofiler"; client logs from live players (DynamicCommands.log lines
  "command list from world with %d entries" quoted anywhere).
- **CLOSED 2026-11-05 (client map):** Still CLOSED. The client side of dynamic commands is fully read. Live's flood
  limits cannot be seen from the client: the client map has no throttle or rate-limit logic for the gateway.

### L75. Who relayed the channel-3 WorldEditing packets on live (trace/architecture/terrain-service.md §0, §3.3)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Client constraint only: 0x10C is accepted on any channel except 2. Which back end relays is our choice (the zone today) (trace/0695/agent-leads3-a.md)
- **Need:** which back end received channel 3 and sent other players' build cursors (WorldEditing 0x10C) back: the
  gateway (it sees every channel-2 position and sends PlayerUpdatePositionGatewayToClient itself), the voxel back end
  (Environment Server), or the zone.
- **Found so far:** all eight 0x10C senders use channel 3 (0.695 FUN_143086080 Clear, FUN_143085f20 Box, FUN_143086400
  Sphere, FUN_143086280 Shape, FUN_143086110 Selection, Preview / Fill per channels-695.tsv); the client accepts 0x10C on
  any channel except 2 (FUN_142d58570 → dispatch) and draws one effect per builder guid (FUN_142fe3ae0).
- **Searched:** the 0x10C send sites in decomp_all_695; channels-589 / 695.tsv; the gateway profiler strings (L8).
- **Try next:** the monitor's ApplicationPacketTracker header sizes (FUN_143c78d10: 2/6, 0x13/0xd, 7/0xc, 1/1 not decoded
  — one may be a gateway-side relay); forum posts on seeing other players' build cursors (lag, "ghost cursors").
- **CLOSED 2026-11-05 (client map):** Still CLOSED (close-by-design). The client accepts 0x10C on any channel except
  2, so which back end relays it is our choice (today the zone). Nothing new in the client map.

### L76. Environment Server: heal granularity, ruin layers, job types 4 / 5 / 6 / 17 (terrain-service.md §1.1, §4.3, §4.5)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN (a, c) / built (b)):** (a) heal rules from dev posts, built; (b) ruin layers = .cpa LayerInfo kind-2 [I strong], built behind RuinLayers; (c) → L128 (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — Heal rules from the dev posts (already built). Ruin layers ↔ .cpa LayerInfo [I strong] (trace/0695/agent-leads2-d1.md)
- **Need:** (a) how a pending heal was bounded (the destroyed volume, the cells, a box) and whether its due time was a
  fixed 20 min; (b) what a "ruin layer" index means (continent cave layer, tier, template set) and how live chose a
  ruin's cavern and desired count; (c) the work behind job types 4 Cell Temporary Modifications, 5 Cell Generation,
  6 Cell Composite Update Lod, 17 Misc Cell Ownership Reusable.
- **Found so far:** job names FUN_143c74ef0 / 0.589 FUN_143bb4ef0; page FUN_14320ea00 / FUN_143163fe0: per job type
  active / pending, total, per ruin layer {Desired, Active, Failed, Last ID} (16 bytes); dev post 27 Jul 2016 (pending
  heal with a desired time, not cancelled by a new destroy); forum 13 Apr 2016 "Chaos Caverns without ruins".
- **Searched:** the page drawer and the name function; design/forum for "ruin" (2016 threads 56105, 56109, 56901,
  57065); live-server-architecture.md dev posts.
- **Try next:** forum / wiki "Linking Area" destruction thread (27 Jul 2016) in full; Chaos Caverns feedback thread
  57065 replies; the .cpa LayerInfo / CavernInstanceData (L47) for per-layer ruin slots; ClientEnvironmentServerMetrics
  reader (none in retail, L4) in other builds.
- **CLOSED 2026-11-05 (client map):** Already closed: (a) and (b) are built, and (c) moved to L128
  (agent-leads3-a.md). The client map adds nothing about Environment Server job internals, which are server-only.

### L77. OffGridPasteClientRequest 0xF4/5: send site, channel and body (terrain-service.md §1.2)
- **CLOSED 2026-10-17:** std::function callback → FUN_14315f270 → Zone channel; writer FUN_14315b130; handled (admin2 off-grid paste). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — std::function callback → FUN_14315f270 → sent on Zone (channel 0); writer FUN_14315b130 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** where the off-grid paste request is finally sent, on which channel, and its body (for the zone's handler
  and OffGridPasteZoneRequest 0xF4/0x13).
- **Found so far:** ctor FUN_14315e5a0 / 0.589 FUN_1430b3c90, built in FUN_1431645b0 / FUN_1430b9970 (paste tool
  FUN_1436d00b0, branch when param_1[0x5d] is set) and handed to a deferred job (FUN_143159fe0 copies it,
  FUN_143160cf0 queues it); copy ctor FUN_14315e3e0. The emulator does not handle sub 5 (Building.Handle falls to
  "Unanswered").
- **Searched:** callers of FUN_14315e5a0 / FUN_14315e3e0 (FUN_143159f00 … FUN_14315d510, FUN_143159fe0), FUN_143160cf0
  (no send template call inside).
- **Try next:** the job's execute slot (the vtable FUN_143159fe0 installs) → send template and channel; the writer
  (BasePacket slot) for the body; runtime: paste a design off-grid on the test client and log the packet.
- **CLOSED 2026-11-05 (client map):** Already closed [P] (agent-leads-sweep.md). A std::function callback leads to
  FUN_14315f270, which sends on the Zone channel. The body writer is FUN_14315b130. The server handles it (admin2
  off-grid paste).

### L78. ResetAllCells / ResetTemporaryCells 0xEC/8 / 9: who sends them (terrain-service.md §1.2)
- **CLOSED 2026-10-17:** the sender FUN_143158bb0 is dead in 0.695. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — The sender FUN_143158bb0 is dead in 0.695 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what calls the sender FUN_143158bb0 / 0.589 FUN_1430ae050 (char param: 0 → ResetAllCells, else
  ResetTemporaryCells; channel 0) and what the server answered.
- **Searched:** decomp xrefs (none), ptrscan.py on the 0.695 exe (no 8-byte pointer; one 4-byte RVA in .rdata
  0x144e93df8, likely unwind data; .pdata), relscan.py (two non-call hits 0x142d3d903, 0x143123207), string search for
  a console command (none). trace/families/0009_TerrainCell.md lists it as "NOT HANDLED".
- **Try next:** what the .rdata RVA at 0x144e93df8 belongs to (unwind or a command table); the two rel32 hits'
  instructions; Lua natives / console commands near the voxel client (VoxelClientImpl vtable 14464c218).
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-17: the sender FUN_143158bb0 is dead in 0.695. The client map
  lists it only as an unnamed small wrapper, with no caller and no console or Lua binding.

### L79. TerrainCell MaterialChangeInfo 0xEC/6: field meanings and when live sent it (terrain-service.md §1.3)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: ADVANCED [P]** — A non-zero trailing u64 queues a client-local VoxelFarm::VoxelCellJobQueueHandler::CellGenerateMaterialsJob per cell (FUN_14408a770); the u64 is only a key handed back with the regenerated material data to VoxelCellBlockCacheImpl. No packet goes back. Server: keep u64 0 (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — Trailing u64: when it is non-zero, each listed cell is handed with it to FUN_14401ecf0 (sentinel DAT_14560bdc0 has no writer, so it is 0). The u16 is stored at VoxelClientBlockEvent +0x70 with no reader. Send u16 0, u64 0 (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED** — The u16 is stored at block-event +0x70 with the cell set; no reader near it (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the meaning of the leading u16 (material?) and the trailing u64 (block-event key), and which server event
  sent it (mining, explosions, heals).
- **Found so far:** client-handled (class TerrainCellPacketMaterialChangeInfo; reader FUN_1431468f0 / 0.589
  FUN_14309bfd0: u16, u32 n × {u64 cell, i32 min[3], i32 max[3], BoxPartialBitSet<40,40,40> (FUN_1431483c0)}, u64);
  handler: FUN_143f94230 → FUN_14401ecf0 per cell unless the u64 equals DAT_14560bdc0, then FUN_1436bb0e0 / 0.589
  FUN_143608360 (block-event map +0x98, shared with CellBlockDamage / ZoneProcessingComplete) → FUN_143667630(event, u16,
  map). Not in architecture-leads.md L8's server-only list after all (the id table spells it
  cTerrainCellPacketCellMaterialChangeInfo).
- **Searched:** the 0xEC dispatcher (part_0087 ~22230), the reader and handlers above, MODLOG 2026-10-08 notes.
- **Try next:** FUN_143667630 and FUN_14408d780 (what the u16 selects: a material, an effect); runtime test: send one
  with a transaction before a CellsUpdate on the test client and watch the effect.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (agent-leads3-a.md / agent-leads4.md). The client map
  only confirms the known classes: TerrainCellPacketMaterialChangeInfo slot FUN_14314eae0 and the local
  CellGenerateMaterialsJob FUN_14408a770 (VoxelCellMaterials::SetMaterials). No reply packet [P].
- **Server change:** none (keep u16 0, u64 0)

### L80. Manifest entry flag and the "set 1" layer codes (terrain-service.md §1.4)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN (runtime optional)):** Flag stored and copied, never read in the cache code (pass 2); 0 works on both clients (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — The only keyed lookup of the manifest (FUN_144014800) copies set and versions, never the flag. The other use is a whole-entry copy into the terrain ResetMemento. The client never seems to read the flag; 0 is safe (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED [P]** — Entry layout decoded (flag at entry +4); reader not found (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what the u8 flag of each ModifiedCellManifest / ModifiedCellManifestUpdate entry means, and what layer codes
  5-8 ("set 1") of ModifiedCellManifestUpdate are for.
- **Found so far:** the live manifest capture (PacketDumps/TerrainCellManifest.bin, parsed 2026-10-15): flag 1 on 34,157
  of 38,190 layer-0 entries, 9,039 of 11,162 layer-1, 387 of 125,246 layer-2; the server sends 0 everywhere and the
  client works. Codes 1-4 = set 0 layers 0-3 (docs/terrain.md).
- **Searched:** docs/terrain.md, trace/systems/terrain.md, the capture.
- **Try next:** HandleCellManifest FUN_144016680 / 0.589 FUN_143f529a0 and the manifest entry struct (CellBlockManifestEntry
  "set, flag, 4 layer versions" at impl +0x150): what reads the flag; ModifiedCellManifestUpdate reader FUN_143146ad0.
- **CLOSED 2026-11-05 (client map):** Closed by design (agent-leads2-a / 3-a): the manifest entry flag (entry +4) is
  stored and copied but never read. The only keyed lookup is FUN_144014800, and the other use is a whole-entry copy
  into ResetMemento. The client map's manifest summaries (FUN_14314eb10 etc.) show no other reader. Sending 0 works.

### L81. Live content and push trigger of InstancedGameAdminMonitorPacket 0x10D sub 2 (trace/architecture/admin-pages.md §2)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 2, 2026-10-17: UNCHANGED** — Nothing new beyond the client block (FUN_1434e65d0). (trace/0695/agent-leads2-d2.md)
- **Need:** which keys / values / indent levels live's server put in the page-29 tree, for which games, to whom, and
  what made it send (no page-29 request exists).
- **Found so far:** container only: `u32 n × {string key, string value, u32 indent}` (reader FUN_143427160 / FUN_1434d6be0),
  printed `"%*s%s %s"` with colour by indent % 6 (FUN_143164bd0 / FUN_14320f5f0); the page's update slot is empty
  (FUN_143171880 / FUN_14321c2a0), so the server pushed it. The client's own block (FUN_1434362a0 / FUN_1434e65d0:
  State, DesiredState, Authoring GameGuid, QueuePosition, QueueSize, GameEnabled …) shows the naming style only.
- **Searched:** both decompiles (no writer / builder of the packet; RTTI has the class and its KeyValue array only),
  re/out/strings.tsv, packet_ids.tsv (no instanced-game admin request id), the 0x10D dispatchers FUN_14343c3d0 /
  FUN_1434ee920.
- **Try next:** other / internal client builds (an admin build may build it), forum / dev posts on site-game admin
  tools (design/forum), runtime is impossible without a live server. Meanwhile ours: admin opt-in push (admin-pages.md §7).
- **2026-10-16:** ours built (admin-pages.md §11): pushed to admins on a site game with the setting AdminMonitorPush
  (default off), keys in the client block's style. Still open: live's keys and trigger.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (close-by-design). The client map shows only the destructors and
  the dispatch for InstancedGameAdminMonitorPacket (FUN_1434dedc0 / FUN_1434e05d0 / FUN_1434ee920). There is no
  builder and no request, so live's keys and trigger are not in the client. Ours is the AdminMonitorPush opt-in.

### L82. Page-28 fields without a proven meaning and live's procedural layer / node model (admin-pages.md §3)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Need:** what 0x10A's N (+0x28), P (+0x2C), F (+0x30), the entity leaf's first u32 (printed "%d" before the name),
  the two undrawn u32 and the bool, the biome f32 (plotted on the "%" / "Spawns" graphs) and the layer "queued" count
  were; what a "node" and a "layer" (LayerId) were on live's procedural spawner, and how they relate to the shipped
  ProceduralPlacementSet*.txt tables (sets per BIOME_ID with MAX_SPAWNS, respawn minutes) vs the server-only
  EntityLists / EntityListEntities (L2).
- **Found so far:** labels and colours (header `Zone Spawn Count: %d (%d%% of nodes)  F:%d  N:%d  P:%d`, graph series
  names, list / entity lines) from FUN_1431685b0 / FUN_1431682f0 / FUN_1431680f0 (0.695 FUN_143212fd0 / FUN_143212d10 /
  FUN_143212b10); graph value sources from disassembly (re/out/agent_l1/dis_1431685b0.txt).
- **Searched:** the three draw functions and the reader chain in both builds, ProceduralPlacementVoxelInterface RTTI,
  strings around the page, gameData ProceduralPlacementSet*.txt headers.
- **Try next:** any server-side spawner code compiled into the client (search RTTI / strings for "Placement", "Spawner",
  "LayerTier", "EntityList" users beyond the packet); forum / dev posts on resource and creature spawning per biome;
  the LAYER_TIER_WHITELIST_ID column's other users.
- **2026-10-16:** Domino's post (forum 55352) describes live's model: per layer and per biome, many possible
  locations (= nodes) per spawnable type, min / max per island, respawn below the minimum within ~20 min at a random
  free location. The server's set placements (ProceduralPlacement.Region: set / entity per biome type) can fill page 28's
  biome / entity-list / entity tree (procedural-placement-695.md §4).
- **2026-10-16:** built that way (Game/AdminMonitor.ProceduralBody, admin-pages.md §11): layer = PLACEMENT_DATA_GROUP_ID,
  biome = set BIOME_ID, list = set, entity = set entity; N / P / F, the undrawn u32 / bool sent as 0 / 0 / 1 — ours until
  this lead is answered.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 4). Page 28 is a debug view of live's server-side
  spawner. The client only draws the fields (FUN_143212fd0 / FUN_143212d10 / FUN_143212b10), and the client map shows
  no spawner logic compiled into the client. Our model follows Domino's post (forum 55352): layer =
  PLACEMENT_DATA_GROUP_ID, biome = set, list = set, entity = set entity. N / P / F and the undrawn fields are ours
  [I].

### L83. Storybricks monitor pages 30-31 on Landmark's server (admin-pages.md §4.1)
- **CLOSED 2026-10-17 (pass 3, CLOSE (FOUND negative)):** Pass 2 proved it; nothing new. Do not answer 0x4FC / 0x4FD (trace/0695/agent-leads3-a.md)
- **Need:** whether Landmark's live server answered 0x1E/0x4FC StorybricksRequestDiagnostics (and 0x4FD
  RequestDataErrors) and what the two text blobs (state +0x48 / +0x60) held.
- **Found so far:** the page (FUN_14316b340 / FUN_143215d60) draws "STORYBRICKS AI SUMMARY" / "… SELECTED CHARACTER
  DETAIL" and two server text blobs; the request (FUN_143171ee0 / FUN_14321c900) is sent only by an admin client
  (vtable +0xB0, always false in retail); ClientStorybricksDebugManager is a registered Command module whose handler
  returns 0 (architecture-leads.md L4). Forum hits for "Storybricks" are 2014 EQNext / Landmark plans, no shipped
  Landmark feature found yet.
- **Searched:** both decompiles (page, request, Command dispatcher, module registry), design/forum/all text search.
- **Try next:** wiki dump (design/wiki) and patch notes for any Storybricks-driven NPC in Landmark 2016; the
  ClientStorybricksDebugManager methods for what data it expected.
- **CLOSED 2026-11-05 (client map):** Closed, negative [P]. The map confirms StorybricksAiDataState (page
  FUN_143215d60; tick FUN_14321c900 sends RequestDiagnostics only 'when allowed', i.e. on an admin client).
  ClientStorybricksDebugManager (ctor FUN_14352c1e0) only holds local NPC debug lists. Do not answer 0x4FC / 0x4FD.

### L84. Mail reading window shows no attachment rows on the 0.695 client (Game/Mail.cs SendRead)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing)):** Runtime 2026-10-17: the rows show; no change. (trace/0695/agent-leads3-c.md)
- **FOUND 2026-10-17 (runtime, re/test/mail_probe.js):** opening a founder letter on 0.695 runs the read handler and the window fill, builds one row per attachment (items 435 / 436 / 437 / 441), and the window shows the four icons with Take All (screenshot). The data path works; the 10-15 empty strip was not a server or client-code problem. No change.
- **Sweep 2026-10-17: NEEDS-RUNTIME** — Window fill and item builder: same calls and keys as 0.589 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** why the 0.695 reading window (EmailMessageWindow) showed an empty attachment strip for a mail holding
  2 × item 231 plus cash on delivery 10, and for one holding 20 coins (2026-10-15, social test stack,
  scratchpad screenshots read695.png / cod695.png, taken with PrintWindow from the background window). Taking and
  paying still worked (client coins 47 → 67, 62 → 52, items in the bag), so the packet itself is read.
- **Found so far:** the same in both builds: ReadMessageResponse reader (0.589 FUN_1432c77e0 / 0.695 FUN_143374610),
  attachment reader (FUN_1432c6c60 / FUN_143373a90), the handler (FUN_14358a8f0 / FUN_14363d820) and the window fill
  (FUN_143587660 / FUN_14363a660: types 5 / 6 only set IsCashOnDelivery / CurrencyCount, other types become rows
  with AttachmentSlot / AttachmentType), and the UI files (EmailMessageWindow.swf / .lua / .xml identical md5).
  Changed: the item-to-UI builder (0.589 FUN_142e86b00, 213 lines → 0.695 FUN_142f258f0, 138 lines), which still
  fills ItemGUID / Quantity / ItemID / name / Description from the client's item definition table (DAT_145431a50
  +0xb8), with no early exit. 0.589 showed the rows on screen (MODLOG MAIL ATTACHMENTS 2026-10-10, focused window).
- **Searched:** the four function pairs above, the UI files.
- **Try next:** a focused screenshot (rendering of an unfocused Scaleform window), then the 0.695 FUN_142f235f0 /
  FUN_143636830 (attachment copy) against 0.589, and whether the row needs the item definition in the client
  table (definition 231 present?) — lualog of ReadEmailMessage arguments on 0.695.
- **CLOSED 2026-11-05 (client map):** Already closed by a runtime test on 2026-10-17 (re/test/mail_probe.js): the
  0.695 window shows the attachment rows. The earlier empty strip came from the unfocused-window screenshot.

### L85. LightweightToFullNpc field values for creatures (Network/Message/Model/PlayerUpdateLightweightToFullNpc.cs)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: ADVANCED [P]** — Packet +0x94 → entity +0x158c is an ActorCompositeEffect id that the actor plays once loaded (FUN_142eb12d0 ← FUN_142eb6a10). 0 = none, which is what we send. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED + server change** — The apply copies several fields unconditionally whose client defaults are not 0. We overwrite chat colours (0xFFFFFF / 0xD4E2F0 / 1) and the expected speed (8.0f) with 0 Built / done: client defaults sent (69bb053). (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED (existing)** — full-npc-695.md §4 has the layout and defaults; live values need a capture (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what live put in the 0x26/0x5C fields for a creature (attachments, the three strings, +0x90 / +0x94,
  +0xb4..+0xc0 incl. the name text id +0xbc, +0x208.. resource setup, +0x264 state, Target, effect / resource lists).
- **Found so far:** full layout and the apply function FUN_142cb9f50 (which entity field each one sets); the server
  sends the constructor's defaults (no capture of the packet exists in re/ or the PacketDumps).
- **Try next:** name the entity fields the apply function writes (ProxiedCharacter offsets +0x147c, +0x434*8, +0x219c,
  +0x494*8 ...) from their other readers; NpcDefinitions / creature tables for per-creature values; forum screenshots
  of creature nameplates.
- **CLOSED 2026-11-05 (client map):** Already CLOSED by design 2026-10-18 (agent-leads4.md). Layout and apply function
  FUN_142cb9f50 are known [P]. Packet +0x94 is an ActorCompositeEffect id (FUN_142eb12d0); the server sends 0, as it
  should. Client defaults are sent (69bb053). The client cannot show live's per-creature values. Only a capture or
  2016 creature-nameplate video frames (<tools folder> yt-dlp/ffmpeg) could refine them.

### L86. Build Site Expansion item definition (Game/Claims.cs MaxClaimsPerOwner; TASKS 3.5)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: ADVANCED (small)** — The Attached Build Site Expansion (texts 571177 / 571251, image set 10465) needs no item: attached sites were removed for the 2016 relaunch. The plain expansion is built. (trace/0695/agent-leads3-b.md)
- **Sweep 2026-10-17: ADVANCED** — Forum: consumed on use, tradable, sold in the Marketplace; item id still missing (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the item the 0.695 Site Management "Unlock More Build Sites" row leads to (OpenMarketplaceTagSearch("Site
  Expansion")): its item definition (id, icon, flags, use ability) so a player can raise PlayerMaxRootClaims by one up to
  eight (MaxRootClaimsAllowed). Texts exist: name 571204 / 571176 / 571246 / 571250 / 571254, description 571205, bundle
  571247 (0.695: "one Build Site Expansion ... Use your Site Management window to place new sites").
- **Found so far:** definitions come only from the live login definitions dump (ItemDefinitionManager), which has the
  Build Site Flag (105), Attached Build Site Flag (591) and the Inventory / Vault / Design expansions (3710-3712) but no
  Build Site Expansion (re/out/item_names.tsv). Wiki: gold flag icon with a "+", bought with Daybreak Cash, used from
  the bag to add a slot (design/wiki/pages/Build Site Expansion.wiki). Every player has 1 slot now.
- **Try next:** other packet dumps / captures for a definition with name text 571204; the image-set icon ids next to
  the Build Site Flag's; forum_raw 54424-8 / 54818-1 (mention the texts); Marketplace product lists in the dumps.
- **CLOSED 2026-11-05 (client map):** Closed by design on 2026-10-18 (agent-leads4.md). The Build Site Expansion item
  definition came only from the live login definitions dump, and our dump lacks it. The client map has no hard-coded
  item id: the Site Management row only calls OpenMarketplaceTagSearch("Site Expansion"). The plain expansion is built
  with our own id. Attached-site expansions are not needed (removed for the 2016 relaunch).

### L87. Wording of the 3-day upkeep reminder mail (Game/SiteUpkeep.cs MailWarning)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — — (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — No wording. In 2014 the reminder was its own Notification Window type (P1590). The wiki says the mail often failed to send. (trace/0695/agent-leads2-c.md)
- **Need:** live's subject and body for the reminder sent three days before a site expires (wiki Build Site
  Management; patch notes 7 Aug 2014 "an upkeep payment reminder sent out 3 days before a claim expires").
- **Found so far:** no client text for it (CodeStringMappings has only Claim.UpkeepMail.* expired, UpkeepMailMaxAdjusted
  and Claims.GaqExpiring, whose GAQ creator is never called); the server sends its own sentence in the style of the
  client's letters.
- **Try next:** forum_raw / archived threads quoting the mail ("will expire", "reminder"), screenshots of the inbox in
  forum posts and the wiki File: pages, captures.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (pass 4, close-by-design). The client has no text for
  the 3-day reminder: CodeStringMappings has only Claim.UpkeepMail.* expired / MaxAdjusted. GaqItemClaimExpiring
  (FUN_1433d7cd0, 'Claims.GaqExpiring' with an hours parameter) is created only by FUN_1433da3e0, which nothing calls.
  The server keeps its own sentence [I].

### L88. How much more frequent iron became (P5796, 7 Jun 2016)
- **CLOSED 2026-10-17:** user decision 2026-10-17: leave iron density unchanged (no source for a number; the vein files are identical in 0.589 and 0.695).
- **Pass 2, 2026-10-17: ADVANCED [P]** — All 88 ContinentVeinData*.vdt are byte-identical in 0.589 and 0.695, so the 7 Jun change was server-only data. The earlier step on 26 Apr is P4808. (trace/0695/agent-leads2-c.md)
- **Need:** live's new iron vein densities ("Iron should be a little more frequent underground and on the surface").
- **Found so far:** the client's ResourceVeins.txt is byte-identical in 0.589 and 0.695 (not in the 57 changed tables), so
  the change was in server-only data. Iron veins today use the client table's DENSITY_SURFACE / DENSITY_CAVE.
- **Try next:** forum posts / screenshots after 7 Jun 2016 comparing ore counts; the 2017 final CDN manifest for any
  server-side vein file; player gathering guides on the wiki dump.
- **CLOSED 2026-11-05 (client map):** Already closed by user decision 2026-10-17: iron stays unchanged. All 88
  ContinentVeinData*.vdt files and ResourceVeins.txt are byte-identical in 0.589 and 0.695 [P], so the change was
  server-only.

### L89. Temporary invisibility to creatures after a revive (P5832, 15 Jun 2016)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Already matches (5 s grace, dropped on attack). (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED [P]** — P4717 (26 Apr 2016) says "a few seconds to recover". A player (5 May) describes what ends it. The server's 5 s and drop-on-attack match. (trace/0695/agent-leads2-c.md)
- **Need:** how long a revived player is ignored by creatures and what counts as "entering combat" (live dropped it then).
- **Found so far:** no client data for it (Character.Revive.AbilityId 1170 is unused by the client; no stealth effect in
  the 0.695 tables); the server has no such rule yet.
- **Built 2026-10-15 (ours):** 5 s grace (Health.ReviveGrace), dropped when the player damages a creature.
- **Try next:** forum_raw threads about dying in caverns / chaos caverns (Jun 2016), patch notes before 15 Jun mentioning
  the invisibility's introduction, ability 1170 in any item / ability dump (gameData695\items_summary.tsv).
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 3, agent-leads3-b.md). The server's 5 s revive
  grace, dropped on attack, matches P4717 and the player reports. There is still no client data for it.

### L90. Gear passive numbers changed on 7 Jun 2016 (audit-equipment-goals-695.md U1)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** server-side numbers in no client table; the wiki pages (Reinforced Coat of Crashing Waves, Frenzied Slayer's Battle Axe) carry none. Ours are built and documented (passives d6005bd); re-open if a post with the numbers turns up. (agent-leads4.md §2)
- **Pass 3, 2026-10-17: UNCHANGED** — — (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — No numbers anywhere. (trace/0695/agent-leads2-c.md)
- **Need:** Frenzied Slayer's trigger chance before / after (P5747); Coat of Crashing Waves damage and radius (P5748).
- **Found so far:** server-side numbers, in no client table; the descriptions are unchanged between builds.
- **Try next:** forum threads after 7 Jun 2016 ("Frenzied", "Crashing Waves"), combat feedback posts, videos.
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 4, agent-leads4.md §2). The numbers are
  server-side and in no client table; ours are built (d6005bd). Re-open if a forum post with the numbers turns up.

### L91. Source of four weapon recipe items (U2)
- **CLOSED 2026-10-17 (pass 2):** The four weapons were never craftable on live. Their tracker goals 786 / 750 / 788 / 842 are missing from the capture, while all 13 sibling Replicator weapons have theirs. The "missing weapon recipes" notes of May / Jun 2016 name other weapons. Built: RetiredRecipeItems (01e6ad6). (trace/0695/agent-leads2-c.md)
- **Need:** where 3996 Katana of Crashing Waves, 3999 Desperado's Deadly Arsenal, 4000 Lightbringer's Justice, 4001 Silent
  Shadow's Condemnation came from ("missing weapon recipes", Jun 2016).
- **Found so far:** recipes 2450 / 2453-2455 have no station mapping in either build; VISIBILITY_REQUIREMENT 1303 / 1306-1308;
  likely weapon-kill tier goal rewards (L42).
- **Try next:** goal reward bundles in the achievement capture, wiki weapon pages, forum posts.
- **CLOSED 2026-11-05 (client map):** Already closed from capture data: the four weapons were never craftable on live
  (agent-leads2-c.md). RetiredRecipeItems is built. Client code is not involved.

### L92. Which tutorial step unlocks the modular castle design items 4098-4106 (U3)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED (+confirm)** — The wiki's Modular Thinking steps require Window / Long Room / Entry designs before the goal. This fits the built Building Block Basics reward. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED** — Dev: castle designs are earned "throughout the tutorial" (P5750) and "earn more through achievements" (P4224 block). There is still no per-goal list. (trace/0695/agent-leads2-c.md)
- **Found so far:** no goal in the Feb 2017 capture rewards them.
- **Try next:** wiki Getting Started pages, forum tutorial threads after 7 Jun 2016.
- **CLOSED 2026-11-05 (client map):** Closed by design (agent-leads4.md). The unlock goal is server tutorial data, not
  client code. The built Building Block Basics reward fits the wiki's Modular Thinking steps.

### L93. Were Getting Crafty / Building Block Basics / Modular Thinking retired on 7 Jun 2016? (U4)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** Modular Thinking still existed after 7 Jun 2016 (16 Jun post), so the chain is built from the wiki as it stood; record ids exist only in captures. Re-open path: a capture of a character past goal 685. (agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — — (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED [I]** — Modular Thinking still existed after the 7 Jun final pass (ginsann, 16 Jun 2016: players get stuck in it). (trace/0695/agent-leads2-c.md)
- **Found so far:** the captured player had 685 Becoming a Luminary in progress, so later chain goals don't show.
- **Try next:** wiki goal pages and their history, forum posts; affects TASKS 5.6.
- **CLOSED 2026-11-05 (client map):** Closed by design 2026-10-18 (agent-leads4.md). Modular Thinking still existed on
  16 Jun 2016, so the chain is built from the wiki. The goal ids are data from the captures, not client code; the
  client map cannot add to it. Re-open path unchanged: a capture of a character past goal 685.

### L94. Where a player can stand in an outpost placed in live's slots (Outposts.StandingSpot)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing)):** Runtime 2026-10-17. (trace/0695/agent-leads3-c.md)
- **FOUND 2026-10-17 [runtime, harness]:** `outpost 0` (Ahnzul Ancestralshrine, 406, cavern 457) teleported the test copy to <3025, 60.6, -1826.4> (StandingSpot + 1 m, ~913 m under the surface); after the load the player stood on the ruin's floor and was still there 15 s and 50 s later (dev `pos`; screenshot scratchpad l94-2.png) — no fall, no surface rescue. The earlier y −2000 falls were `tpo` teleports onto the cave-piece floor (L155), not the standing spot.
- **Sweep 2026-10-17: NEEDS-RUNTIME** — — (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** a teleport target inside a ruin stamped into a .cpa ruin slot that the 0.695 client accepts.
- **Found so far (2026-10-15):** slots start ~8 m under the cave-piece floor; outpost 0's template is solid from its
  bottom to ~32 m under the middle (plinth). Teleports to the cave floor there fell to y −2000; to the first template air
  above solid (StandingSpot, y 12) the client moved the player to the surface (its stuck-in-terrain rescue). Crystal
  trips therefore go to the cavern's cave-piece floor as before. Whether the client had the stamped cells when it
  checked is unknown.
- **Try next:** look at a ruin in game (user), log which overlay cells the client was sent before the teleport, check
  the client's teleport-into-solid test (FUN_? in the 0.695 teleport handler), compare with the old cell placement
  (worked: players stood inside cavern_ruins / first 0.695 stamps).
- **CLOSED 2026-11-05 (client map):** Closed by a runtime test, 2026-10-17. The test copy teleported to StandingSpot +
  1 m in outpost 0 and stood on the ruin floor for 50 s, with no fall and no surface rescue (agent-leads3-c.md,
  screenshot l94-2.png). The client map adds nothing that changes this.

### L95. Spawner row 40 "Spawn With Weapons Equipped" (577229; P6511)
- **2026-10-27 (feature/creature-weapons): capture-calibrated actors + quiver.** Courage `5IewoKPQE2BqKg6Q` EquipmentBase dumps → `NetworkCaptures/_research/combat-loot-probe/model-weapons.tsv`: live NPC bows = HorseBow (+ Halas quiver), staffs = Dwarf staff, plain 1H/2H = Blade1H/Blade2H Dwarf, dagger/Ogre 2H as named. Shared type defaults / Scalewind bows&staffs swapped off kobold [I]; affinity/epic kept where uncontradicted. Quiver recipe **(A)** proven: outer 2 + attach 11 + bool 1 after bow (`agent-creature-quiver.md`). Still open: per-prop uniqueness (capture is model+Wield only), NPC shields (none in dump), quiver art variants beyond Halas.
- **CLOSED 2026-10-26 (pe2-combat, best evidence; 9226d91):** weapon type per creature is client data [P], the actor is server-only (every pack / table / capture searched, phaseE2-combat.md L95); the off hand is solved: item definitions carry a second model (tail +0x80/+0xb0, FUN_142e43c70 "secondaryModelName") that the client attaches only in its previews, in SecondaryWeaponSlotName "Off Hand" = slot 11, and the in-world slot handler FUN_142e42da0 attaches only the packet's model [P] — so creatures now get a shield (Swordshield icons), the second dagger (Daggers) or the item's quiver (player bows) in slot 11. Bows / shields on creature bodies: in-game look only.
- **2026-10-18 (cweap 4aee43f): best guess built and ON by default.** Weapon type is client data [P]: each creature prop's palette icon names it (Barren_Sword_Fire, Edbonguard_Daggers_Earth, Giant_Club_Earth, Nothing; dev post 15 Mar 2016 "icons indicate the type of creature, and its weapon and damage types"). The actor is ours [I]/[W]. Still unproven: the exact actor and tint per creature, shields (off hand slot 11 not traced), how bows look on creature bodies. Try next: 2016 videos / screenshots of creatures (the 15 Mar 2016 post images, Chaos Caverns / Outposts streams), a capture of a live NPC full-data attachment list.
- **2026-10-18 (agent assets, dce93ea / merge 827fb93): sending side built** — Game/CreatureWeapons.cs puts a weapon model in a creature's main hand (slot packet after the full NPC data, again on Equip / Unequip), CREATURE_WEAPONS default false (the table is name-matched [I]: Scalewind Ranged → kobold bow, Caster → kobold staff); dev `creatureweapon <guid|near> <Wield_*.adr|off> [tint]`. [P anim data] the Barren skeleton set replaces the 1H-sword attacks. Still open: live's weapon per creature (Barren, Highfall, Ebonguard, NovaTech, Stoneskin, bosses) — server data; try next: forum / video stills of creatures' weapons (trace/0695/agent-assets.md).
- **2026-10-17 (agent storyhide, trace/0695/agent-storyhide.md):** lead 1 — both carriers proven (full NPC attachment list +0x28 / EquipmentSetCharacterEquipmentSlot → FUN_142ebd620); missing is the per-creature weapon data (server-only on live; every Barren shares model 1457). Lead 5 — Npc / Giant / Chomper animation networks have WeaponIdle conditions, so Equipped / Sheathed may show on non-bipeds [I weak]: test `storyweapons <guid> 1` on a Darkfang Specter. L20-e (prop +0x490) is a mover enable flag.
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Built as a drop-down; option values are the server's (see L18). (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED** — Only P6511. (trace/0695/agent-leads2-c.md)
- **Need:** the row's control type and values: EditableProperties 0.695 row 40 `npc_spawn_weapons_equipped` has VALUE_DEFAULT
  109, VALUE_MAX 0, VALUE_MIN 0, STEP 0 (unlike every slider / checkbox row), and what the creature does with it.
- **Found so far:** texts 577234 Weapon Visuals, 577235 Equipped, 577236 Sheathed (Story Node row 41, 2.23); creatures
  have no weapon equip / sheath support on the server yet.
- **Try next:** the settings window's row builder for a row with step 0 (FUN_142c15ee0 / FUN_142c1eae0), PropSettings
  records live sent (captures), RulesetObjectSettings / PropertyEditor ActionScript in re/as3_695.
- **2026-10-16 (TASKS 2.29 / 2.23 pass):** row 40's shape (VALUE_DEFAULT 109, MAX 0, MIN 0, STEP 0) is exactly that of
  the other drop-down rows (20 Mood 89, 21 Stance 81, 22 Emote 51, 25 Text Location 5: max / min / step 0, default =
  an option value of the unshipped EditablePropertyValues.txt, L18), so row 40 is a drop-down; its options are most
  likely the Weapon Visuals texts 577235 Equipped / 577236 Sheathed [I]. Row 41 `npc_weapon_visuals` (Story Node) is
  odd: default 106 but max 2, min 0, step 1 (a 0-2 slider shape). Still missing: the creature side. Searched: 0.695
  decompile strings (no "sheath", "holster", "WeaponDrawn"); AnimationSelectionVariables has selection 274 {Weapon 0,
  WeaponIdle 0, Class 0} (an unarmed state) and Weapon 1 / 2 rows with weapon classes 1010 / 1011 — candidates for
  sheathe / draw on a biped network [I, not proven]; the NPC full packet (LightweightToFullNpc +0x28) carries
  CharacterAttachmentData, the other candidate (weapon model attached or not). Spawner Links 577074 / 577075 "...Equip /
  Unequip weapon" (0.589) wait on the same answer. Not built: an option with no proven effect would be a dead setting.
- **CLOSED 2026-11-05 (client map):** Closed on best evidence (phaseE2-combat.md L95, 9226d91). The weapon type per
  creature is client data [P]. The off hand is slot 11, and the in-world slot handler FUN_142e42da0 attaches only the
  packet's model [P]. The actor model per creature is server data and is built from the capture calibration. The only
  thing left is the in-game look, which the client map cannot settle.

### L96. How live showed Story Node text over a creature (6.33 / 2.22)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing)):** Runtime + built (9fd07a0, a2f6ced). (trace/0695/agent-leads3-c.md)
- **FOUND 2026-10-17 [runtime, harness]:** `creature kobold 0 5` → the client sent FullCharacterDataRequest and got LightweightToFullNpc; then DisplayPropText mode 4 / 5 with the **kobold's guid** as speaker (dev `npctext`, 895a573) showed the bubble over the kobold's head (scratchpad bubble-1 / bubble-3). The 2026-10-15 failure was a lightweight creature. Built (9fd07a0): the server remembers per client which creatures it promoted (WorldSession.FullNpcs, by transient id) and story bubbles / announce lines are spoken by the creature for those clients, by the spawner prop for the rest. Route verified (a2f6ced, scratchpad route-1.png): with the player as fallback speaker and the kobold 5 m to the side, the bubble showed over the kobold.
- **Sweep 2026-10-17: NEEDS-RUNTIME** — Same +0x50 table as L30 and L58 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the packet / speaker live used so a story creature's text appeared in a bubble over the creature (and a
  question's Yes / No there).
- **Found so far [P]:** DisplayPropText's handler FUN_142f859b0 looks the speaker up only in the props' hash table
  (param_1 +0x50, 0x1003 buckets, key at entry +0x2b0); tested 2026-10-15: a story creature guid shows nothing, a prop
  guid shows the bubble. A chat Say line from the creature (Chat.NpcSay) showed no bubble either.
- **Interim (ours):** the bubble's speaker is the creature's spawner prop.
- **2026-10-16:** the chat line packet ChatPacketFromStringId (0.695 FUN_143364980 case 4) finds its [*speaker*] with
  FUN_142f85390, the same +0x50 table (key at +0x2b0) — and players are found there (the /sit relay works), so the table
  is not props-only: a story creature is missing from it, perhaps only until LightweightToFullNpc (built since 0cc86a8,
  L98) promotes it. Re-test DisplayPropText with the creature guid after a full-NPC promotion. Meanwhile the Story
  Node's "Announce Emotes in Chat" lines use the spawner prop as speaker too (StoryTools.AnnounceEmote).
- **Try next:** the chat packet's bubble flags (ChatDocumentClass / SpeechBubbleWidget callers for NPC speakers), the
  NPC actor's speech-bubble attach (FUN_142ebfcb0 callers other than DisplayPropText), patch notes on NPC speech bubbles.
- **CLOSED 2026-11-05 (client map):** Found by runtime test and built (9fd07a0, a2f6ced; agent-leads3-c.md).
  DisplayPropText with the creature's guid shows the bubble once the creature has been promoted by
  LightweightToFullNpc. The server tracks promoted creatures per client and falls back to the spawner prop.

### L97. Free-for-all PvP flag InstancedGames_PvPAllowed
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN):** 573081 "PvP Allowed" is only IgGeneralSetting 62 (setting 11, rule set 8, Adventure) [P]; our PvPAllowed for 2 / 5 / 7 matches IsGameFFA defaults (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — No new static path. The interim (PvPAllowed for 2 / 7) agrees with IsGameFFA defaults. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED [P]** — The client's hostility rule is confirmed. IsGameFFA (setting 7) defaults to 1 exactly for rule sets 2 and 7, which matches what we built. (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED** — IgRuleSets HAS_FFA_TEAM_BY_DEFAULT = 1 only for rule sets 2 and 7; setting 11 exists only for rule set 8 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether / when the live server set the game setting `InstancedGames_PvPAllowed` for free-for-all games: the
  0.695 client treats team-0 players as enemies of everyone only when it is set (FUN_142ea9630, FUN_1434ec610;
  trace/0695/hud-progress-695.md §5), otherwise as nobody's enemy.
- **Interim 2026-10-16 (ours):** rule sets 2 / 5 / 7 send PvPAllowed = 1 in GetConfigurationResponse (7fb8d67);
  IgGeneralSetting has the setting only for rule set 8 (Adventure, off).
- **Try next:** the IgGeneralSetting / IgRuleSets rows of the 0.695 tables for the Deathmatch rule set, the
  GetConfigurationResponse settings list the server sends, captures.
- **CLOSED 2026-11-05 (client map):** Closed by design [P data]. 573081 "PvP Allowed" is only IgGeneralSetting 62
  (setting 11, rule set 8, Adventure). IsGameFFA (setting 7) defaults to 1 for exactly rule sets 2 and 7, which
  matches our PvPAllowed for 2 / 5 / 7 (agent-leads4.md, agent-leads2-d2.md). Whether rule set 5 needs it is still
  ours [I].

### L99. Underground caverns under the Pioneer landscapes (TASKS 6.48 step 2)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN (built)):** Type-2 anchors in Pioneer.FindCavern (88fa629). MaxCavernDepth 180 m stays ours [I]; no client value exists (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED [P data]** — Pioneer Underground .cpa: one type-2 beginning location per isolated cavern (957 on 440 … 1007 on 442; each in its own connected cavern). Our FindCavern walks all 23,168 piece-104 middles instead. Built: type-2 anchors used 88fa629. (trace/0695/agent-leads3-c.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — The 0.589 caves folder (211 files) has none for 417-421 either (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** where the caverns under Pioneer lands 417-421 are, for new-player cave build sites (P4116 "Second
  priority places build sites in an underground cavern on a Pioneer Landscape"; P4361).
- **Searched 2026-10-16:** the 0.695 test copy's CommonData/Voxel/caves: ContinentCavePlacements[...]_Surface /
  _Underground.cpa exist only for the 28 classic continents (391-416, not 409), none for 417-421;
  VoxelContinentToLayerMapping gives only 417 an underground layer (495 "TEST_1Cavern", CAVE_DENSITY_PCT 0.0001);
  re/out/fileindex_695.tsv has no other 417-421 cave file.
- **Interim:** Pioneer.FindCavern reads the placement file when one exists (none today), so step 2 finds nothing and
  new characters fall through to a classic landscape (step 3).
- **Try next:** the 0.589 install's caves folder, the client's procedural cave generation for a layer without a .cpa
  (VoxelCaveTileSets / VoxelContinentCaveTileMapping readers in the 0.695 decompile), forum posts on Pioneer cave sites.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (built 88fa629, type-2 .cpa anchors; agent-leads4.md).
  The client map adds no cave-depth constant.

### L100. How much higher live raised the central Spires (TASKS 6.49)
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN (built) + runtime verify):** Spire.cs now stamps the floor on the median ground + `Raise` 0.8 m on the 0.4 m grid (Spire.cs:502-519). The raise is [I]; T2 confirms the client view (trace/0695/agent-leads4.md)
- **2026-10-17 (in-game T1 + agent spire):** confirmed: Spire 21 m low in a pit, players under the deck (lightweight props have no collision until the full prop arrives). Fix in progress on local/spire: floor on the median ground, 0.4 m grid, +0.8 m raise [I], full props sent at once, home Spire kept at (0, 0) with ground fill (user decision 2026-10-17).
- **Pass 3, 2026-10-17: ADVANCED (major) [P]** — Both Spire templates hold no solid voxel: an air box 124 × 68 × 124 m with a 0.4 m vertex-only floor. The Hub model's AABB is y −20.94 … +43.74 m, so its base sits on the template floor. The server stamps the floor ~21 m (±8 m from cell rounding) below the ground. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED [P chronology]** — base_portal_spire.otd (the server's) is the post-7 Jun template: it has the Parlor (P5725) and the Repair Station (P5409). portalspirebase.otd is pre-11 May. The raise was for grass. (trace/0695/agent-leads2-c.md)
- **Sweep 2026-10-17: ADVANCED** — Two Spire templates; every prop is 0.8 m higher in portalspirebase.otd (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the offset behind P5647 (25 May 2016) "Central spires are now raised slightly higher out of the ground".
- **Found so far:** base_portal_spire.otd is the only Spire template in either client; Spire.cs stands its Spire prop
  on the ground (no offset). No client table names a per-landscape Spire position (StaticZoneData gives all landscapes
  one GEOMETRY_OFFSET; the centre is local (0, 0)).
- **Try next:** screenshots / videos of a Spire after 25 May 2016 (platform height above the grass), portalspirebase.otd
  (compare with base_portal_spire.otd), the server-side placement in any captured zone data.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (pass 4, close-by-design, built). Spire.cs puts the
  floor on the median ground plus a Raise of 0.8 m on the 0.4 m grid (Spire.cs:502-519). The 0.8 m matches the
  per-prop difference between portalspirebase.otd and base_portal_spire.otd [P data]; the raise itself is ours [I]. No
  client code places Spires.

### L101. Which client code reads item flag byte 2 bit 7 (UniqueEquip) (TASKS 6.54)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN [P]):** The client shows "Unique Equipped" only from tooltip flag 0x02 (0.695 FUN_1435176a0, caller FUN_143768e20 reads tooltip +0x1c8) and refuses only on TransferItemResponse 0x22. No code reads definition +0xe. The rule is the server's, as built. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: UNCHANGED (neg, wider)** — The item data source exposes NoTrade (+0xc bit 7) and IsEquippable (+0xd bit 5) but no unique key. No code tests +0xe bit 7. (trace/0695/agent-leads2-b.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — No code tests definition +0xe & 0x80 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** proof that definition +0x0E bit 7 is UNIQUE_EQUIP.
- **Found 2026-10-16:** the bit is set on exactly the 21 equipment-slot-3 "Accessory" items of the dump and on nothing
  else; the client's unique-equip dialog FUN_142f1eb90 opens from TransferItemResponse reason 0x22 (FUN_142f202e0).
  Built on that (ItemDefinition.UniqueEquip, Inventory.DuplicatesUnique, tooltip bit 2).
- **Try next:** the 0.695 Lua item binding (ItemDefinition accessors next to NoTrade) and code testing +0xe & 0x80.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 [P] (agent-leads3-b.md). The client map's only
  unique-equip function is the dialog FUN_142f1eb90 ('Equip.UniqueEquip'). No code reads definition +0xe bit 7.

### L102. Outposts as build sites (the name banner on entry)
- **CLOSED 2026-10-17:** built (9a5894e, OutpostSites.cs): outposts go to the client as client-only site records, so its own walk-on banner shows the name and "Created by", without owners, upkeep or Site Management (agent-outposts.md). In-game look in TESTING-NEEDED.
- **Need:** whether to register each outpost as a site record so the client shows its own entry banner ("The name of the
  Outpost appears in white text, along with the date it was created", wiki Outposts) and the builder, as live's
  player-built outposts were build sites. Today Outposts.cs sends a chat line "Outpost: <name>".
- **Risk:** site records drive build permissions, upkeep, the Site Management window and the map; an outpost site
  would need an owner nobody can use and must stay out of the owner lists.
- **Try next:** the client's claim-entry banner path (OnEnterClaim → HudStateManager, FUN_142dc7540 area) for which
  record fields it shows; then decide (user).
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (built 9a5894e, OutpostSites.cs). Outposts go to the
  client as client-only site records, so its own walk-on banner shows the name and 'Created by' (agent-outposts.md).
  The in-game look is in TESTING-NEEDED.

### L103. Colours of outfit tint aliases (TASKS 4.17, trace/0695/cosmetics-695.md §1-2)
- **CLOSED 2026-10-17:** every alias's colour is in ArtTints (agent-leads2-b.md); all built outfits were worn and match their icons; the 2016 Green / Blue sweaters use GreenGreen00 / Colony_Light_09 (worn: all green / navy blue, ada7c10). Their icons stay placeholders (no new icon in 0.695).
- **Pass 2, 2026-10-17: FOUND (colour source) / Green-Blue sweater ADVANCED** — Every alias's RGB is in the ArtData that the server sends (ArtTints.json, a live capture). All runtime screenshots match it. Live had no 4th or 5th Holiday alias. Built / done: 2016 Green / Blue sweaters = GreenGreen00 / Colony_Light_09, worn-tested (ada7c10). (trace/0695/agent-leads2-b.md)
- **ADVANCED 2026-10-17 [runtime, harness screenshots]:** worn on the test copy and compared with the icons: Skeleton_Light_00..05 = White, Pink, Orange, Cyan, Green, Red (text order confirmed); Holiday_Light_00 / 02 / 03 = Green & Tan, Red & Brown, Brown & Green (confirmed); Colony_Heavy_05 silver and _02 green confirmed, but **_03 shows dark navy (not red) and _04 black / white (not blue)**; Founder_01 red / grey, Founder_00 blue, and the placeholder **Founder_08 is orange / black** (matches the Orange icon). Year Zero 00..03 unclear from behind. Dev `weartint <alias>` added (1b55bcf); the sweep of all 15 Colony_Heavy aliases on the flight suit found 13 deep red and 12 blue, now used for Merry Red / Festive Blue (cosmetics-695.md §6). Left open: which alias live used for the 2016 Green / Blue sweaters (no 4th / 5th Holiday alias exists; placeholders stay).
- **Sweep 2026-10-17: NEEDS-RUNTIME** — — (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** which ArtTints alias gives which colour, to pick the tint of each built outfit (Skeletal Bodysuits
  Skeleton_Light_00..06, Holiday Sweaters Holiday_Light_00/02/03, Year Zero Anniversary_00..03, Tech gear Founder_*),
  and which existing alias / icon live reused for the 2016 Holiday Sweater (Green) / (Blue) and Tech Sergeant's Gear
  (Orange). Today: [I] picks (mesh default, text order, Battle Armor names of the shared Colony_Heavy aliases).
- **Searched (2026-10-16):** all 0.695 packs (8.2 GB) and loose files for the alias strings (only ArtTints.txt), the
  .adr / .dma of the Holiday mesh (hashed DMAT params; no Jenkins OAAT / lookup2 / CRC-32 match of the alias names),
  AlexTestTintSemanticTables.txt (format only), decompile strings "TintSemantic" / "ArtTint" (none; only
  "BadTintAliasHashes.txt"), 0.695 ImageSets (no new outfit icons).
- **Try next:** wear each built outfit in game and compare with its icon (cosmetics-695.md §6); the client's tint
  loading path (reader of ArtTints.txt, writer of BadTintAliasHashes.txt) for the colour source.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17: the colours come from ArtTints (agent-leads2-b.md,
  worn-tested, ada7c10). Nothing new in the client map.

### L104. Player waypoints on the server (admin /goto waypoint, 0x1E / 0x430)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** The personal waypoint never reaches the server (L136). /goto waypoint answers with an error line. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED [P]** — The only waypoints the server holds are the zone "HUB / WARP" waypoints (0x32/0x14 ZoneWaypoint, 0x13 Cooldown). /goto waypoint has no player data to use. (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED** — The map waypoint is client-only (see L136) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** where the client keeps the map waypoint a player places (world map "PlaceWaypoint", FUN_143054920 area)
  and whether any packet carries it to the server: live's /goto waypoint [name] (AdminCommandPacketGotoWaypointRequest,
  trace/0695/admin-commands-695.md) warped an admin to a player's waypoint, so the zone server knew it.
- **Searched (2026-10-16):** the server has no waypoint store; the admin command functions only send the target guid /
  name. Not yet: the world-map Lua/AS3 (re/as3, UI scripts) for the waypoint setter, the PlayerUpdate / ClientUpdate
  subs for a waypoint field, SendSelf for a saved waypoint.
- **Try next:** grep the decompile for "Waypoint" writers (FUN_142d... PlaceWaypoint path) and the map UI's data source;
  a runtime capture while placing a waypoint on the map.
- **CLOSED 2026-11-05 (client map):** Already CLOSED by design 2026-10-17 [P]. The map waypoint is client-only (L136).
  The only waypoints the server holds are the zone HUB/WARP ones (0x32/0x14, 0x13). /goto waypoint answers with an
  error line (agent-leads2-d2.md, agent-leads3-c.md).

### L105. The invalid-guid global and the default run speed constant (admin commands)
- **CLOSED 2026-10-17:** DAT_145462af8 = 0; DAT_144c410f0 = 1.0f; "default" sends 0.0; built (/run). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — DAT_145462af8 = 0; DAT_144c410f0 = 1.0f; "default" sends 0.0 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the value of `DAT_145462af8` (the client's "no guid", compared everywhere a guid may be unset; the admin
  commands send it when the admin typed a name) and of `DAT_144c410f0` (/runspeed "default" and the inc/dec floor,
  metres per second). The server treats 0 and 0xFFFFFFFFFFFFFFFF as "no guid" and maps /runspeed onto stat 5
  (default 12) meanwhile (trace/0695/admin-commands-695.md).
- **Searched (2026-10-16):** re/decomp_all_695 text has no initialiser for DAT_145462af8 and no literal for
  DAT_144c410f0 (both are data; the decompile shows only their uses).
- **Try next:** read the two addresses from the exe's .data / .rdata (re/tools or Ghidra MCP read_bytes: DAT_144c410f0
  is a float in .rdata; DAT_145462af8 is set by a static initialiser — find the CRT init entry that stores to it).
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 [P]. DAT_145462af8 = 0 and DAT_144c410f0 = 1.0f;
  /runspeed 'default' sends 0.0. Built (/run) (agent-leads-sweep.md).

### L106. ClientTime receive handler cases (0x1E / 0x42A, FUN_1433ba260; 0.589 FUN_14330d470)
- **CLOSED 2026-10-17:** all 7 cases decoded from the jump table; built (/clienttime). (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — All 7 cases decoded from the jump table (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what the client does with each mode 1-7 of a server-sent AdminCommandPacketClientTime (set, hour, pause,
  sync, warp, advance, reverse): the handler is a 7-way jump table (DAT_1433ba644) the decompiler left as an indirect
  call in both builds. The server echoes the admin's own packet back on the assumption that live's zone server relayed
  it to the client's clock.
- **Try next:** Ghidra MCP: disassemble the jump table targets at 0x1433ba644 + 4 × (mode − 1) and decompile each
  case block (they are inside FUN_1433ba260's range); or read them with re/tools from the raw bytes.
- **CLOSED 2026-11-05 (client map):** Already closed [P]. All 7 ClientTime cases were decoded from the jump table
  (agent-leads-sweep.md) and /clienttime is built.

### L107. Systems behind the logged-only admin subs (vehicles, set model, ammo, weapon sets, placed effects, free-fly hide, job profiles)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** User decision (no vehicle / weapon / ammo data, PlacedEffect is a debug tool). Nothing new in the client. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED [P]** — Vehicles.txt has 0 rows, so vehicles can't be used. PlacedEffect Create plays an effect and prints a debug line; its Destroy does nothing. The SetModel path exists. (trace/0695/agent-leads2-d2.md)
- **Need:** for each decoded-but-unbuilt admin packet (trace/0695/admin-commands-695.md: 0x49C SpawnVehicle, 0x4F0
  SetModel, 0x499 AddAmmo, 0x4EE WeaponSet, 0x4EF PlacedEffect, 0x4F1 FreeFlyHide, 0x3EC Profile*) the client system it
  drives and the packets live sent back: the Vehicle family (mount / dismount, "You must exit your vehicle to use the
  /goto command."), the player model override (PlayerUpdate temporary appearance, cf. /profile select's
  PlayerUpdatePacketRemoveTemporaryAppearance 0x26 / 10), ammo slots on weapons, weapon-set profiles
  ("/weaponset profile <profileDefinitionId>"), placed effects, free-fly visibility bit 35 of entity +0xa20, and job
  profiles (ranks, job experience). Live's game at launch had none of these exposed to players except vehicles' absence.
- **Try next:** per system, the family trace (trace/families) for the S→C packets the client reads, then decide with
  the user which are part of the launch-era game.
- **CLOSED 2026-11-05 (client map):** Closed by design 2026-10-17 (user decision; Vehicles.txt has 0 rows;
  PlacedEffect is a debug tool). The client map shows nothing new for these admin subs. Weapon handler FUN_142ce7600
  (0xBA subs 9/10 AddAmmo/SetAmmo) exists, but there is no weapon or ammo data to drive it.

### L108. Where four weapon recipe items came from (item-sources-audit-695.md §3.4)
- **CLOSED 2026-10-17 (pass 2):** The four weapons were never craftable on live. Their tracker goals 786 / 750 / 788 / 842 are missing from the capture, while all 13 sibling Replicator weapons have theirs. The "missing weapon recipes" notes of May / Jun 2016 name other weapons. Built: RetiredRecipeItems (01e6ad6). (trace/0695/agent-leads2-c.md)
- **Need:** the live source of 3996 "Recipe: Katana of Crashing Waves", 3999 "Recipe: Desperado's Deadly Arsenal",
  4000 "Recipe: Lightbringer's Justice", 4001 "Recipe: Silent Shadow's Condemnation" (teach Replicator recipes 2429 /
  2432-2434). Their own recipes 2450 / 2453-2455 are default-learned, CAN_CRAFT_WITHOUT_STATION 1 and have **no**
  CraftingStationRecipeMappings row in 0.695 — the same shape as the retired wisp recipes (2394-2397, 2416; wisps
  removed 26 Apr 2016, P4704) and Colonist's Patrol Armor 5111 / 5112 (Lumen mapping removed in 0.695) — so the
  Lumen Station did not sell them. The weapon lines match the 500-kill armour goal rewards (Water / Affliction /
  Radiance / Shadow), which hints at goal rewards [I], but no goal in the capture or on the wiki gives them.
- **Searched:** gameData695 Recipes / RecipeComponents / CraftingStationRecipeMappings, the item list grantIds, the
  goal capture reward bundles, Achievements.Tiers.cs (wiki goal pages), the wiki dump (no pages for the four weapons),
  patchnotes.tsv (no hits).
- **Meanwhile:** the server keeps them as random finds (RecipeBook.RandomUnknownRecipeItem), so they stay obtainable.
- **Try next:** forum posts / videos naming these weapons, the 1000-kill or later goal tiers, other item captures.
- **CLOSED 2026-11-05 (client map):** Already closed (pass 2, agent-leads2-c.md): the four weapons were never
  craftable on live, because their tracker goals 786 / 750 / 788 / 842 are missing from the capture. Built as
  RetiredRecipeItems (01e6ad6).

### L109. The "Events" world's id and name text (TASKS 3.19, trace/0695/event-islands-695.md §6)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — Teleport.Worlds columns {Name, GUID, Claims, ClaimCapacity, CurrentWorld}, sorted by Name string (TeleportSpireWidget.as:32, :120). No id. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED [I]** — The Events world was reached via the teleport menu and was not in the login world list (58006 #3). (trace/0695/agent-leads2-c.md)
- **Sweep 2026-10-17: ADVANCED [P]** — The world list name is a text id, so 567016 "Events" is the only candidate (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the world id and name text id live's Locations list (TeleportBase sub 3) and zone details used for the
  "Events" world (forum 58006, 3 Oct 2016).
- **Found so far:** the only client text "Events" is 567016 (0.589 and 0.695); its one code use is a list-section
  header in 0.695 part_0081 ~4217 (written next to 567017 "Actions"), not a world list. The server uses world id 3
  (ours) and 567016 [I]. The live server-list world names are 560911-560926; no "Events" / "Museum" world name exists
  near them.
- **Searched:** re/out/text_695.tsv, text_589.tsv, the 0.695 decompile for 0x8a6e8, gameData695 tables, design/forum.
- **Try next:** screenshots of the 2016 teleport menu (forum 58006 image, YouTube "Halloween Party Island" tour, wiki);
  the client's Teleport.Worlds data source / TeleportWindow ActionScript (re/as3_695) for how a world without a server
  list entry is shown; a text id whose data-source name mentions events.
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 4, agent-leads4.md). The client map has no
  world-id source: TeleportManager ctor FUN_14316fe50 only sets up the Teleport.Worlds data source (Name / GUID /
  Claims...). 567016 'Events' stays the only text candidate.

### L110. Event island content and rules (TASKS 3.19)
- **CLOSED 2026-10-17 (built e08249f behind EVENT_ISLAND_EXPIRE_ON_CLOSE, default off):** closed-island sites expire through Claims.Expire; letter wording [I].
- **Pass 4, 2026-10-17: BUILD (setting, default off)** — Live expired left-over sites when an event island closed (forum 55925 #1, 58077) [P]; ours keeps them. Spec B3, destructive → user's switch (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: UNCHANGED** — Expiry is the user's decision. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED [I, 2 reports]** — The event island had a Spire: "Kylen's build next to the spire" and "far from the spires" (58006 #11, #12). (trace/0695/agent-leads2-c.md)
- **Need:** whether sites on the event islands counted toward the player's site limit / needed a flag, had upkeep, or
  were free; whether the islands had a Spire; the developers' own party builds on them ("Tons of fun stuff to see",
  forum 58077); and the expiry of left-over sites when an island closed (58077: "Any build sites that were left behind
  on the halloween island will be expired this morning").
- **Found so far:** the server applies the normal site rules there, stamps a Spire once the island has baked heights
  (as on every island), and keeps sites on a closed island (no expiry built). No .otd template with a seasonal name
  ships in 0.695 (terrain-695.md §1.1), so the party builds are not in client files.
- **Searched:** design/forum (57978, 57987, 57999, 58006, 58077, 58108, 2015 55778 / 55919), terrain-695.md.
- **Try next:** forum / wiki / YouTube tour of the islands (site counts, a Spire in screenshots); 2015 holiday notes
  (55919 / 55925) for the beta rules on the Museum world; then decide with the user whether to expire sites at the switch.
- **Found 2026-10-16:** forum 55925 (hotfix notes 10 Dec 2015): "the Halloween Party island will close next week. You don't have to do anything, though feel free to remove your builds early if you wish to use the claim flags or materials" — island sites used normal claim flags and the server cleared them at the close; 55919 (9 Dec 2015): the winter island was made to "allow claims to be placed"; with 58077 (Nov 2016, sites left behind "will be expired this morning") live expired left-over sites when an island closed. Whether to do the same here (it deletes players' builds) stays the user's decision (TESTING-NEEDED decisions).
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-17. Built e08249f behind EVENT_ISLAND_EXPIRE_ON_CLOSE (default
  off), from forum 55925 / 58077 [P]. Island rules are server-side and the client holds no island-specific data
  (terrain-695.md §1.1), so the client map cannot add to it.

### L111. Landmarks of Landmark: live's exact placement, the award model, and the banner's wording (TASKS 3.20)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — Depends on L100: landmarks are placed beside the Spire. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED** — Dev: banner sites can be edited by staff only, and landmarks were "placed by hubs" on slopes. A player: a 25-voxel levelling base, left sticking up on flat ground (this matches our rule). Banner label format "<name> by <creator>". (trace/0695/agent-leads2-c.md)
- **Sweep 2026-10-17: ADVANCED** — Forum 57555 (not searched before): placement beside each spire; older winners fill the extra landscapes (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** (1) where exactly live put each landmark beside its Spire and at what height (built: nearest dry, level spot
  beside the Spire, the build's lowest solid layer on the lowest ground under it [I]); (2) whether the award model
  `Theme_Awards_Showcases_LandmarkOfLandmarks01` (PropDefs 1735 "Landmarks of Landmark Winner") stood beside each one
  (built: yes, 3 m outside the site on the Spire's side [I]); (3) which of the client's two Willows End templates live
  placed for Liberation / Endless River (`willows_end_castle` chosen; `nevrai_willows_end` unused); (4) how the two
  entries "combined on 1 claim" were laid out (Overland Express + passenger + sleeper car; Landmark Boy + Landmark Girl:
  built in a row along +x [I]); (5) the banner's description and date strings (record strings 3 and 4: ours) and whether
  live used contributor format 1 (`name^guid^voxels`, links to the Showcase, P1387) instead of format 0 (names only).
- **Searched (2026-10-16):** forum 57799 (all 7 posts), 57814 (wrap-up), patch notes P1385-P1388, wiki "Landmarks of
  Landmark" + "A-Z (List)", the 0.695 client (templates, record reader FUN_142da1a50 / FUN_142db5ca0, walk-on
  FUN_142dc7540, contributors FUN_142db82e0, AS3 ClaimWalkOnTextWindow); trace/0695/landmarks-of-landmark-695.md.
- **Try next:** screenshots / videos of the spires after 3 Aug 2016 (the wiki's Facebook winner albums, archive.org
  captures of the forum's image links, Twitch / YouTube "Landmark" streams of Aug - Dec 2016), later forum threads naming
  a landmark's location ("next to the spire on ..."); for (5) the 2014 / 2016 contest announcement threads (wiki links:
  "landmarks-of-landmark-2016-winners.56134", "landmarks-of-landmark-all-winning-entries-june-4.37542") for the dates and
  descriptions.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (agent-leads4.md). The placement, award model and
  banner strings were server or live data. The client map adds only the known readers: contributor list FUN_14356ecb0
  (StationId / Author / Voxels) and AppClaimWebData writer FUN_14356f820.

### L112. The three tutorial goals' live records (TASKS 6.57, goals-audit-695.md "Tutorial goals built from the wiki")
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — — (trace/0695/agent-leads3-b.md)
- **Need:** live's own record data for Getting Crafty / Building Block Basics / Modular Thinking (built as 9001-9003
  with ids, icons and sort indices of ours): (1) achievement and objective ids, icons; (2) that they followed 685
  Becoming a Luminary (built [I]; the 25 May 2016 rearrangement P5541 may have moved them); (3) whether the objectives
  came one at a time and in which order (built: steps, order in goals-audit-695.md [I]); (4) the reward items: which
  goal gave the Modular Castle designs 4098-4106 (built: Building Block Basics, 8 items with a file [I]; this also
  answers spec-design-categories.md U-DC3 only by inference) and the exact Architecture Tools set of Modular Thinking
  (built: 4358 / 4359 / 4391 / 4392 / 1742 / 4393 from Domino's list and P5544); 4106 Modular Castle Window with Wall
  has no client .otd; (5) how live counted the Blocks tab, Selection tool, Paint and the three Fine Tuning paste steps
  (built: UI events 12 / 17 / 18 / 19, tool switches 10 / 6 / 2, operation kind 6, paste mode fields) and whether a
  crafted "Smelted Copper (3)" counted crafts or items (built: crafts, one craft makes 150).
- **Found so far:** texts in both clients (576237-576292, 577049); the wiki pages; patch notes P4787, P4788, P4815,
  P4984, P4994, P5324, P5361, P5541, P5544, P5750; forum 57063 (Domino's starter-design list), 57064 #138, a player ("multiple steps
  which follow each other"), 57451 ("players keep getting stuck in modular thinking"); the capture's Getting Started
  records (h3[6] predecessor, h3[9] sort 1001-1005, bundle 1051).
- **Searched:** the Feb 2017 capture (no record, no reward bundle with 4098-4106 / 4358-4393 / 1742), re/out/achievements.tsv,
  design/wiki pages (Getting Crafty, Building Block Basics, Modular Thinking, Getting Started = deleted page),
  design/forum/all (56999, 57023, 57063, 57064, 57105, 57170, 57451), trace/0695/patchnotes.tsv, gameData695 Recipes,
  items.json, re/as3 TweakMode / BuildModeWidget, 0.589 decompile (paste writer, Paint cursor).
- **Try next:** YouTube / Twitch new-player videos of May - Jun 2016 and early 2017 that show the Journal's Getting
  Started page (objective order, rewards shown, icons); archive.org captures of the wiki pages' images
  (Getting_crafty.png, Building_block_basics.png, Modular_thinking.png show the Journal entry); a packet capture or log
  of a character past 685; forum threads after 7 Jun 2016 about the tutorial ("Modular Thinking stuck").
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 4). Tutorial goal records are server data.
  Nothing on the client side can show live's ids, icons or reward bundles, and the client map adds no goal table. A
  2016 new-player video (<tools folder> yt-dlp + ffmpeg) of the Journal's Getting Started page remains the only way to
  refine the [I] numbers.

### L113. Procedural placement: launch-era sets, column units, and live's spawn model (TASKS §7 Procedural placement, procedural-placement-695.md)
- **CLOSED 2026-10-18 (built):** min/max respawn model built (3c8f9c4); launch-era sets server-only (alpha sets ship).
- **Pass 3, 2026-10-17: ADVANCED (proposal)** — As L2: concrete min / max / respawn-elsewhere default. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED [P forum]** — A Dec 2015 player post shows server-placed "environmental props" (huge boulders) inside claims that could not be deleted. (trace/0695/agent-leads2-d2.md)
- **Need:** (1) the placement sets for the launch surface biomes 47-52 (the shipped ProceduralPlacementSets name only
  the alpha-era biomes 18-31; the server bridges by BIOME_TYPE_ID and shared ground materials [I]); (2) how the
  ProceduralPlacementTool mapped a MASK onto the world (built: pixel = (local + 4000 m) × MASK_SCALE, wrapping [I]),
  the unit of ProceduralPlacementSetEntities OFFSET_X/Y/Z (built: centimetres [I]; OFFSET_Y reaches -50), the exact
  meaning of AVERAGE_DISTANCE (built: one jittered candidate per AVERAGE_DISTANCE cell [I]), ENCROACHMENT_PRIORITY
  (built: higher places first, footprints may not overlap [I]), SOIL_SUITABILITY (all 1) and PLACEMENT_DATA_GROUP_ID
  (built: all groups of a biome together, 17 / 18 left out as tests [I]); (3) whether live's launch landscapes showed
  server-placed rocks / bushes / flowers (the sets' decoration; built behind ProceduralPlacementDecor, default off);
  (4) live's respawn model in numbers: per-zone minimum / maximum per entity and respawn at another free node of the
  biome (Domino, forum 55352; built: regrow in place after MIN..MAX_RESPAWN_MINUTES) — the rows of L2.
- **Found so far:** sets / entities / materials decoded (PROP_ID = PropDefs, MATERIAL_ID = VoxelMaterials whose
  ARRAY_INDEX is the baked grid's surface code [P]); altitude 3000-4000 = global metres (local + 2000) [I, fits sea
  level]; masks' coverage and tiling (DualForests tile seamlessly; Forest / Clumps 4096² do not); the dev post on spawns.
- **Searched:** 0.695 decompile and exe strings (no loader, no column names), both installs' CommonData
  (ProceduralPlacementTool holds only Masks and CaveMeshes; HowToGenerateVeins.txt names Continent_XXX.ini /
  .bat under EQNext\Dev\Runtime\Tools\ProceduralPlacementTool, not shipped), gameData VoxelWorldSettingBiomes (alpha vs
  OpenBeta world settings), design/forum/all (55352, 57252 "trees not respawning"), design/wiki (Striped Wood).
- **Try next:** screenshots / videos of the launch continents (2016) for rocks and bushes as separate props (props are
  selectable / outlined, voxel rocks are not) and for tree density per biome; forum threads on "tree respawn" after
  Jun 2015 and on Old Growth / Tundra tree counts; any EQN / Landmark dev build or archive with Continent_*.ini; the
  CaveMeshes folder's naming for the tool's coordinate conventions.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (built 3c8f9c4). The client map adds nothing on placement sets: the
  exe has no loader for them, as found before.

### L114. FOUND 2026-10-16 (B.10) — How a world change reached another world's servers; the scope of a live gateway (live-server-architecture.md "0.695" §3, architecture/recreation-design.md)
- **CLOSED 2026-10-17 (pass 3, CLOSE (FOUND 2026-10-16)):** No new work; B.10 built on it (trace/0695/agent-leads3-a.md)
- **Need:** what the server did when a player picked another world in the teleport window (TeleportRequest {u32 world,
  u32 zone}, writer FUN_1430c8600) or a Lost Crystal sent them to another world (P5734): a transfer under the same
  gateway connection (one gateway for several worlds, or a hand-over between gateways), or a trip through the login
  server (CharacterTransferServerRequest / Reply, Login 0x12 / 0x13, reader FUN_143a54ad0 / FUN_14399cbf0).
- **Found so far:** the client connects to a gateway only in run state 0xA (FUN_142d53aa0 / FUN_142cba700) and does not
  reconnect on ClientBeginZoning; ClientBeginZoning carries the world id (+0xa8) and a different world is handled like a
  different zone (event-islands-695.md §6); server-only ids TransferPlayerToServer 0x09, PlayerTransferServerRequest /
  Reply 0x0B / 0x0C, WorldInitiatedPlayerTransferServer 0x16 (zone base registry FUN_1434ba530 / FUN_14340c950, no
  client code). Groups, friends, guilds and custom chat channels worked across worlds (P4905-P4907, P5841).
- **Searched:** 0.695 decompile for the registry names (part_0107 only), trace/families/Login_protocol.md (0x12 / 0x13
  layout, no trigger), trace/systems/session.md, gateway-service.md, patchnotes.tsv (world / server / transfer).
- **Found 2026-10-16:** the client never sends CharacterTransferServerRequest. In the 0.695 exe its sender FUN_143a5cc50, the wrapper FUN_143a5cd10, the login connection's generic send FUN_143a53090 / FUN_143a530e0 and the cast helper at 0x143a53960 (null check, rcx − 0xd60, jmp into FUN_143a53100) have no pointer anywhere in the file and no call / jmp from other code (scratchpad vascan.py / relscan.py: every 8-byte VA and every E8 / E9 rel32). The only callers of FUN_143a53100 are those dead paths. So a world change never went through the login server from the client: it is a re-zone on the same gateway connection (ClientBeginZoning with the other world id, no reconnect — above). On live, that means the gateway, or a hand-over between gateways, moved the connection to the other world's zone. Ours: the gateway routing table is already keyed by (world, channel) (B.2), so B.10 is a gateway re-route plus ClientBeginZoning, with both worlds' zones registered on one gateway.
- **Try next:** callers of the CharacterTransferServerRequest builder (0.695 FUN_143a53100 / 0.589 FUN_14399b220) and
  of the Login connection after character select (is the login link kept open in play?); the client's handling of
  ClientBeginZoning when the world id changes (FUN_142d58cd0 / FUN_142cbf940 branches); NetInfo.log / LoginClient.log
  lines a live player posted after changing world (forum, YouTube); the EU worlds (Satisfaction, Understanding) as a
  hint that worlds ran in other data centres (different gateway addresses).
- **CLOSED 2026-11-05 (client map):** Found 2026-10-16 [P] and built as B.10. The client never sends
  CharacterTransferServerRequest: sender FUN_143a5cc50 and its wrappers have no pointer or call anywhere. A world
  change is a re-zone on the same gateway connection (ClientBeginZoning with the other world id, no reconnect).
  Already built (agent-leads3-a.md).

### L115. World list history: merges and closures 2015-2016 (live-server-architecture.md "0.695" §2)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** History; the server list is configurable (WORLD_NAME_ID, .env) and the 2016 five + Events are known (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED [P]** — Apr 2015: 10 worlds. 7 May 2015: 4 worlds. 21 Mar 2016: Museum islands closed (P4235), EU worlds gone (I). Aug 2016: 5 worlds. (trace/0695/agent-leads2-c.md)
- **Need:** which worlds were live when (the client ships 15 world names, 560911-560926), when and how worlds were
  closed or merged between 2014 and the launch list of five (Courage, Determination, Liberation, Rebellion, Serenity;
  forum 57799), what happened to characters and claims on a closed world, and whether the EU worlds and the Foundation
  Museum world still ran at launch.
- **Found so far:** P0010 (Feb 2014 more worlds), P1455 (Jul 2014 Foundation Museums world), P3478 (May 2015 "multiple
  worlds as before", names unchanged), forum 55218 (Jun 2015 player: "removing the plethora of servers"), wiki Servers
  and Landscapes (closed-beta list of five incl. museum and EU), P6529 / P6560 (Events world 2016), P3966 (Foundation
  Museum worlds bounced on their own, Dec 2015).
- **Searched:** trace/0695/patchnotes.tsv (merge / consolidat / new world / world names), design/forum (server merge,
  world merge, consolidating worlds, closing / fewer servers), design/wiki (Servers and Landscapes, Spire).
- **Try next:** forum threads around the May 2015 wipe and the Mar / Jun 2016 wipes (server list announcements),
  archive.org captures of the launcher / server status pages, YouTube character-select screenshots (world list with
  population), the Login ServerListReply fields (population, locked, EU flag) for what live reported per world.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (close-by-design). This is world-list history; the server list is
  configurable. It is not a client-code question.

### L116. Moving the player a short way without a loading screen (user request 2026-10-16; Game/Teleport.cs)

- **CLOSED 2026-10-18 (FOUND [P/I strong], fixed 6f277fe, default 60 m 3f600a2):** the freeze came from TeleportToLocation +0x30 = zero facing vector (identity quaternion) → NaN player visibility boxes → octree double link → QSV cycle (agent-visibility-analysis.md). Round 83: 32 plain hops 2-45 m, no freeze.
- **REOPENED 2026-10-18 (user request):** agent-short-teleport.md — octree + client remove bug; round 77: 12 hops ≤9 m fine, the 13th (7 m, 25 s after a re-zone) froze the client. Next: Frida visibility hooks (re/hooks/visibility) to find the racing thread / path; then a server rule (e.g. short moves only when the client's streaming is idle) or none.
- **CLOSED 2026-10-17:** root cause found (QuerySimpleVisibility list cycle in the client); the server cannot fix it — teleports keep the loading screen. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND (existing)** — Root cause in OPEN-LEADS "Found" (QuerySimpleVisibility list cycle); the server cannot fix it (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** a same-landscape teleport that just moves the character (no ClientBeginZoning, no loading screen) without
  ever hanging the 0.695 client.
- **Found so far:** the 0.695 TeleportToLocation handler (FUN_142d59f30) moves the player (FUN_142d5ce80 + vtable +0x418,
  called twice) and re-centres the terrain engine (FUN_1431589a0, +0x970d1) only when the destination is not covered
  (FUN_143155b40) or, with no engine, farther than VoxelFarm setting 0x2c55a58 (FUN_143152c40, default 80 m:
  DAT_144714810). Test 2026-10-16 on the test copy (ShortTeleportDistance 60): hops of 3, 20, 45 m went without a
  loading screen; the 4th (3 m back) hung the client at once with nothing else in the burst (server sent only
  ClientUpdate 0xC; the client sent Synchronization, KeepAlive, a Command packet, then stopped). A server position
  update for the player's own entity is ignored: FUN_142ce6340 (PlayClient vtable +0x208, the 0x7F handler) returns
  when the entity is in the locally controlled set (+0x32f68). Default back to 0 (85b793d).
- **Try next:** Frida on the test copy during short hops (never detached while hooked): which branch of FUN_142d59f30
  ran on the hanging hop (FUN_143155b40 result, whether FUN_1431589a0 was called) and the call stack of the hang
  (QuerySimpleVisibility FUN_144009a40?); if the re-centre is the cause, send short moves only when the destination is
  inside what the engine has loaded (the client's own cell requests show its loaded set) or with flag +0x41 (0.695's
  FUN_142d5ce80 stores the new position first, unlike 0.589 — the "Waiting for Teleport..." screen may now end at the
  right place; it is still a loading screen, but shorter than a re-zone).
- **CLOSED 2026-11-05 (client map):** Closed on 2026-10-18 [P/I strong], fixed in 6f277fe, default 60 m in 3f600a2.
  The freeze came from TeleportToLocation +0x30 being sent as a zero facing vector. That gave NaN visibility boxes, a
  double link in the octree and a QuerySimpleVisibility cycle (agent-visibility-analysis.md). Round 83 made 32 hops of
  2-45 m with no freeze.

### L117. Story Node mood / stance / emote on creatures that are not player-like bipeds (TASKS 2.23; PropSettings.DropDowns)
- **CLOSED 2026-10-17 (pass 3, FOUND (pass 2)):** Emote / stance / mood play only on player-network actors. Skipping the send for other models is optional. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED** — No creature network has an Emote_Index or Stance_Index switch or any emote clip. The player network drives kobolds, lesser giants, goblins, slaug, void goliaths, skeletons, ogres, dark elves, kerra, dwarves and Iksar. (trace/0695/agent-leads2-b.md)
- **Need:** whether the Story Node's Mood / Stance / Emote selections play on every story creature, and which network
  each creature model uses; live's option values (EditablePropertyValues.txt, L18) if they were not AnimationSelection ids.
- **Found so far [P]:** the 0.695 lists (4 moods, 8 stances, 29 emotes) all resolve to AnimationSelection rows of the
  **player** network PlayerAnimationNetwork64.mrn (decoded 2026-10-16 with the switch NodeDef layout of
  trace/systems/social.md; scratch script switch.py): StanceSwitch|Switch1 (node 14546) = Stand, Kneel, Placeholder,
  Dance, Sit_Chair, Laydown, AFK_States (Stance_Index 0-6; Sitting 351, Lying Down 480); outer StanceSwitch (14556) =
  Switch1, Drunk, Skip, Skip1, Sneak (101-104); Emotes_SingleShot|Nuetral Switch3 (11868) = UsePotion, Call, Cough, Flex,
  Give, Sneeze, Thanks, Welcome, Yawn, Come_Here (Emote_Index 22-31), Switch4 (11880) = Stretch, Hug (32-33). [I, strong]
  Beckon = Come_Here 455, Yell = Call 450 (the nine extra Story Node emotes match the nine EmoteSingle rows 449-456 / 817;
  the lines 572119 "beckons everyone closer", 572114 "yells loudly").
- **Not known yet:** the creature models' own networks (Barren / Scalewind / kobold / slaug...): only the player network
  is extracted (re/out/anim). A creature whose network lacks Stance_Index / Emote_Index shows nothing.
- **Try next:** list the .mrn files in the packs (re/tools/packfind.py "\.mrn$") and map each creature model
  (Models.txt → ArtSourceActors / adr) to its network; decode their Emote_Index / Stance_Index switches the same way;
  runtime check: `propset` a Story Node's emote to 449 (Cough) on a Barren spawner and watch.
- **Found 2026-10-16:** the 0.695 networks' string tables (read from the test copy's packs by fileindex_695 offsets; scratchpad mrn_scan.py): Emote_Index is in PlayerAnimationNetwork64, NpcAnimationNetwork64, GiantAnimationNetwork64 and PetAnimationNetwork64 only; Stance_Index also in ChomperAnimationNetwork64 and LargeBipedAnimationNetwork64; Kobold, Boss, Amorphous, FieryFungi, ScorpionBush, WarMachine, Flinger have neither. So a Story Node emote / stance can only show on creatures driven by the Npc / Giant (stances also LargeBiped / Chomper) networks; on the others the client has no control to set and shows nothing — the server sends the same either way. Still open: whether the Npc / Giant networks' index values are the player network's (decode their switches like the player's), and which network each creature model uses (Models → ArtSourceActors).
- **CLOSED 2026-11-05 (client map):** Closed (agent-leads2-b / 3-c): Emote_Index exists only in the Player, Npc, Giant
  and Pet networks; Stance_Index also in Chomper and LargeBiped. On other creature networks a Story Node emote or
  stance shows nothing on the client. The server sends the same packet either way. Skipping the send for those models
  is optional.

### L118. FOUND 2026-10-16 — Facing on arrival at a Starting Location / Respawn Point (TASKS 2.16, 2.24; P5825)
- **CLOSED 2026-10-17 (pass 3, FOUND (existing)):** 2026-10-16. (trace/0695/agent-leads3-c.md)
- **Need:** how the live server made a player arriving at a Starting Location (travel, respawn) or a Respawn Point face
  the prop's direction ("The Starting Location prop now has a directional arrow to show which way the arriving player
  will face. You can rotate the prop", 16 Jun 2016, P5825; wiki: facing = prop rotation).
- **Found so far:** the arrow is the prop's model (client side). Our arrivals re-zone (Teleport.Rezone →
  ClientBeginZoning, rotation field +0x70 of the 0.695 packet object, reader FUN_142c23310) or move
  (TeleportToLocation vec4 rotation), both sent with the identity rotation; whether the client turns the character to
  either rotation is not traced (the 0.695 zoning handler was not found under the 0.589 address FUN_142cbf940).
- **Try next:** the 0.695 handler of PacketClientBeginZoning (dispatcher case 0x23) and of TeleportToLocation
  (FUN_142d59f30): follow packet +0x70 / the vec4 rotation into the player actor (heading field); then send the prop's
  rotation from StoryTools.RespawnSite / Graveyards (Starting Location) through Teleport.ToZone.
- **CLOSED 2026-11-05 (client map):** Found 2026-10-16, re-confirmed with the client map [P]. FUN_142d58cd0 (begin
  zone load) passes ClientBeginZoning's rotation to FUN_142ec4d70. That function normalises all four components (a
  quaternion) and writes it into the actor's transform. Teleport.Rezone already sends the Starting Location's rotation
  as the facing. The arrow-vs-facing check stays in TESTING-NEEDED.

### L119. Highfall Catapult numbers and the gear-recipe day (TASKS 3.13, 6.3)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — — (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED (small)** — A player measured the rock's flight to a wall as about 1 s. "1 armor or 1 weapon" is read as "one of each" by a player. A pre-cap player data set gives daily recipe totals. No hour for the daily reset. (trace/0695/agent-leads2-c.md)
- **Need:** the catapult's field of fire (cone width, minimum and maximum range), rate of fire, rock flight speed, blast
  radius, damage and health; whether its forward axis is the prop's +Z; which of the five AnimationSelection rows with
  MESSAGE "Activate_01" (272, 283, 346, 404, 410) live sent, and whether the animation's own CompositeEffectEvents
  track already plays the release (Creatures.ThinkSiege also plays 12825). For P4438 ("only 1 armor or 1 weapon recipe
  per day"): one of each or one in total, and the hour the day turned over.
- **Found so far:** P5728 (one facing, distant targets only), wiki "Highfall Catapult" (Elite, Fire, ~60 blocks, AoE +
  knock-down; a block = one 0.4 m voxel, so ~24 m [I]); the .mrn messages Activate_01 / Ouch / Death; composites 12825 /
  12826. No ability rows for NPCs in the client tables (server data). Ours: cone ±30°, 10-28 m, every 5 s, 16 m/s, 4 m,
  1600 hp / 120 per rock; recipes: one armour + one weapon per UTC day (Pacing).
- **Searched:** gameData695 AnimationSelection / Models, the catapult .adr and WarMachineAnimationNetwork64.mrn (pack
  strings), composite_effects.tsv, wiki pages Highfall Catapult / Creature Prop, patchnotes.tsv ("catapult", "per day").
- **Try next:** forum / video footage of a catapult build (July 2016 dungeon-crawl threads, design/forum/all
  2016-07-08-57649), Morpheme .mrn event tracks (what fires on Activate_01), dev posts about the 1 Apr recipe limits.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 4). NPC abilities and catapult numbers are server data;
  the client tables have no NPC ability rows. Our values (±30° cone, 10-28 m, every 5 s, 16 m/s, 4 m blast, 1600 hp,
  120 per rock) stay [I]. The recipe day stays one armour plus one weapon per UTC day. To refine later: frames from
  July 2016 dungeon-crawl videos (<tools folder> yt-dlp/ffmpeg).

### L120. Chaos Cavern resource drops and creature healers (TASKS 6.16, 6.21)
- **Note 2026-10-30:** cavern resource rolls and creature/chest loot tables moved to host-editable
  `Resources/Content/loot/` + `/data/content/loot/` (`ContentTables`, AGENTS #22). Rates still ours `[I]`; Courage
  bag-preview outcomes + forum loot-chat soft-nudged humanoid kills and chest item mix
  (`NetworkCaptures/_research/combat-loot-probe/loot-outcomes.md`, `forum-loot.md`). Still need inventory-after-pickup
  combat capture and clean chest-open capture for full bag inventories.
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 3, 2026-10-17: UNCHANGED** — Only the Barren Lightbringer has a heal (wiki "Ability 1: Rejuvenate"). It is already built. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED (small)** — P4696: healers chase enemies when they are not healing. The wiki ties healer/support to Radiance. No rates. (trace/0695/agent-leads2-c.md)
- **Need:** which resources cavern NPCs dropped (P4353 "random resource rewards"), which counted as "rare" (P4536) and
  at what rates; which creatures were healers (P4696), how much and how often they healed, and their heal effect.
- **Found so far:** underground resources per the wiki "Resources" table (Iron, Silver, Gold, Obsidian, Alabaster; Ruby,
  Emerald, Diamond). Healer candidates from the prop dump: the radiance minions Scalewind Shaman (2465 / 2777), Ebonguard
  Priestess (2521 / 2817), Stoneskin Riftmender (2606 / 2850); their wiki pages are empty templates. Composites 12571 /
  12572 PFX_Combat_Radiance_Heal_Impact / Release exist. Ours: gems 8 % per roll, else 1-3 of an uncommon resource; heal
  15 % of life every 4 s to the most hurt of its side below 75 % within 15 m.
- **Try next:** forum posts on cavern loot (Apr 2016), videos of outposts with Priestess / Shaman spawners, the 0.589
  pack strings for NPC ability names, L19 (NPC ability sets).
- **CLOSED 2026-11-05 (client map):** Already CLOSED by design 2026-10-18 (agent-leads4.md); tables are host-editable
  since 2026-10-30 (Resources/Content/loot). Cavern drop rates and healer numbers live only on the server, so the
  client map cannot show them. The only client-side fact stays: heal composites 12571/12572 exist, and the Barren
  Lightbringer's Rejuvenate is built. The remaining refinements need a combat capture (inventory after pickup, clean
  chest-open) or 2016 cavern videos (<tools folder> yt-dlp/ffmpeg).

### L121. Whether the movement body's state word carries jumping / falling (TASKS 6.19)
- **CLOSED 2026-10-17 (pass 2, FOUND):** Writer BaseClient::BroadcastLocalPlayerMovement FUN_142ca4ce0. Every bit is mapped to a player flag. The animation-parameter hashes name most of them. 0x10 = jumping, 0x20 = falling, 0x400 = landed, 0x1000 = gliding, 0x40 = not moving. 0x10000000 adds a support-entity tail. Built / done: Airborne uses the state word; bit table in docs/protocol.md 4.3 (fdd43b1). (trace/0695/agent-leads2-b.md)
- **ADVANCED 2026-10-17 [runtime, harness]:** the server now logs each change of the state word (6a6072e). Test copy, `tpo 0 15 0 nosnap` / `tpo 0 40 0 nosnap` over open ground: the word was 0x10000441 standing on the ground, dropped to **0x441** right after each teleport into the air and returned to 0x10000441 about 3 s later (the fall time plus the teleport); at login 0x441 → 0x41 (type 1, briefly) → 0x441 → 0x10000441 on landing. So bit **0x10000000 = on the ground / supported** [I: timing, 2 falls + login]. Still open: walking (0x401 vs 0x10000401 — needs real input), a jump, and the client writer of the word. Until walking is seen the server keeps the vertical-speed test (Consumables.Airborne). Second run (`tpclaim`): 0x441 → 0x41 → **0x21** (type 0, vy −3.1 m/s, falling) → 0x401 → 0x441 → 0x10000441 — so 0x20 shows up while falling and 0x400 / 0x40 look like movement / standing-still bits [I].
- **Sweep 2026-10-17: NEEDS-RUNTIME (+ADV)** — The client airborne test has no ability or item-use caller (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** how the server can tell a player is jumping or falling (P4702: the Cozy Campfire is "no longer castable while
  jumping or falling").
- **Found so far:** the client keeps the flags at player entity +0x1450 (0x20 jumping, set by FUN_142ec3460; 0x40
  falling, FUN_142ec17a0; debug names "Player IsJumping" / "Player IsFalling", part_0066 ~5039). Its cast errors have no
  airborne case (strings.tsv FUN_14351ebd0) and no client Requirement tests it, so the refusal was server-side. The
  movement body's state uint (type 0 tail, type 1 alone) is 0x401 moving / 0x441 standing (docs/protocol.md 4.3); its
  other bits are not decoded. Meanwhile Consumables.Airborne reads the vertical speed of the latest movement update
  (|vy| > 2.5 m/s within 0.75 s, ours).
- **Try next:** log the state uint of type 0 / type 1 bodies while jumping and falling in the 0.695 test copy (server log
  only, no Frida); trace the client's movement-body writer to see where the state word comes from.
- **CLOSED 2026-11-05 (client map):** Already closed (pass 2) [P]. The writer of the state word is
  BaseClient::BroadcastLocalPlayerMovement FUN_142ca4ce0. Bits: 0x10 jumping, 0x20 falling, 0x400 landed, 0x1000
  gliding, 0x40 not moving; 0x10000000 adds the support-entity tail (on the ground). Airborne uses it, and the bit
  table is in docs/protocol.md 4.3 (fdd43b1).

### L122. Group members on other worlds and between worlds: party-frame fields, logout, content trips (TASKS B.9; social-service.md §10)
- **CLOSED 2026-10-17 (pass 3, ADVANCED [P] → CLOSE-BY-DESIGN):** 0.695 FUN_142df41b0 / FUN_142df4460: IsInZone needs both +0x100 and +0x108 equal to the viewer's; +0x10c is a text id (DAT_145431178 +0x10, "InvalidWorld" on a miss). Our Groups.cs already matches; group lifetime across worlds is server-internal (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED (built)** — The name-text fix is in (Groups.cs:544-547). The rest is unchanged. (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED [P]** — +0x10c and +0x104 are name TEXT ids; linkdead null = 0; bonus range is 200 (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what live put in a group member record for a member on another world or logging out — the u32 at +0x100
  (compared with the viewer's own for "IsInZone", FUN_142d560a0), the u32 at +0x10c (looked up as a world for
  "WorldNameId", FUN_142d56350; we write 0), the link id at +0xf8 ("IsLinkdead" when not the client's null value
  DAT_14535d490) and whether positions were sent across worlds; whether a group survived a logout / world change and
  for how long; whether a Chaos Cavern group trip offer (InviteToGroupContent 0x24) reached members on other worlds.
- **Found so far:** P4906 (26 Apr 2016) proves groups spanned worlds; the client side above (0.589 row fillers; GroupsBase
  "same" in 0.695). Ours meanwhile: the zone writes +0x100 = 1 and +0x10c = 0 as before; the social service sends a
  member on another world with +0x100 = 0 and the position zeroed, marks a member in the 30 s presence grace linkdead
  (+0xf8 = 1) and removes them after it; cave trips go to members on the same world only.
- **Searched:** trace/0695/patchnotes.tsv ("group", "party", "same world"), coverage-695.md §0x2B, the 0.589 decompile of
  FUN_142d56350 / FUN_142d560a0 / FUN_142d3ebe0.
- **Try next:** the DAT_145351bf8 vtable +0x10 lookup (world id or name text id?) and DAT_14535d490's value in the
  0.695 decompile; what the client's own member record (+0x100 / +0x108) is compared against when the viewer changes
  world; forum / wiki "party" / "group" posts from 2016 (linkdead, "offline" in the party window, groups after
  relogging); a capture of two grouped clients on one world (our server) to see the client's reaction to world 0.
- **CLOSED 2026-11-05 (client map):** Closed by design [P]. In 0.695, FUN_142df41b0 / FUN_142df4460 (IsInZone) need
  both +0x100 and +0x108 to equal the viewer's values. +0x10c is a world-name text id: DAT_145431178 +0x10, with
  "InvalidWorld" on a miss. Groups.cs already matches (agent-leads3-a.md). How long a group lasts across worlds is
  server-internal [I].

### L123. Player Studio follow and recommendations (InGamePurchase 0x34 / 0x35 / 0x37 → 0x39 / 0x3A; TASKS B.4 step 8)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Follow built; Recommendations has no reply class and no shipped caller (pass 2) (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED [P layout / I reply]** — The Recommendations request body is {u32 100, u32 5}. It has no reply class, so the likely answer is StoreBundleSearchResults. (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED [P]** — AddFollowing reply layout and Lua event decoded (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what the server answered to CommerceFollowCreator 0x34 / UnFollowCreator 0x35 (0.695 0x35 / 0x36) and
  CommerceRecommendations 0x37 (0.695 0x38): the layouts of CommerceAddFollowing 0x39 / RemoveFollowing 0x3A (readers
  FUN_143182fc0 / FUN_143183390; 0.695 FUN_14322da80 / FUN_14322de50, "renumbered", bodies same) and whether a
  recommendations reply exists; what a "follow" was keyed by (account or character; across worlds) and where the
  client shows it (AccountStore's first string list = followings, Commerce.SendAccountStore).
- **Found so far:** the send sites (world-channel-service.md §3.1: FUN_1431a2390, FUN_1431c55e0 / FUN_14324d270,
  FUN_1432706c0; 0x37 FUN_1431a5ea0); no Recommendations reply class in either RTTI; the spec's `following` table is
  not created by the commerce service (built 2026-10-16) and the requests stay unanswered as in-process.
- **Searched:** world-channel-service.md §3.1, trace/families/0045, coverage-695.md §0x45, docs/commerce.md.
- **Try next:** decompile FUN_143182fc0 / FUN_143183390 and their handlers in FUN_1431adf70 (what they fill, which
  data source); the 0.589 / 0.695 UI ActionScript for a Follow button (re/as3, 0.695 export) and the Lua bindings
  (luabind.tsv "Follow"); forum / wiki "Player Studio follow".
- **CLOSED 2026-11-05 (client map):** Already closed by design (pass 3, agent-leads3-a.md). The client map agrees:
  AddFollowing 0x3a handler FUN_143251c60; the Recommendations sender FUN_143250d70 sends {100, 5}; there is no
  Recommendations reply handler in the map.

### L124. Commerce service behaviour that is inferred, not proven (TASKS B.4 step 8; world-channel-service.md §6.3 / §7)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** (a) no consumer of OnReceiveServerStatus; (b) / (c) answered; (d) web pages (L137) (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED [P]** — (b) The Contest window closes at once on submit, with no wait and no timeout. (c) Creator character names are shown (hotfix 1 Apr 2016). (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — OnReceiveServerStatus has no consumer in any 0.695 UI, Lua or pack (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** (a) what live's ServerStatusResponse 0x0E bool meant (the service answers true while up, the world false
  while it is unreachable; FUN_1431ab880 only hands it to Lua OnReceiveServerStatus, which no 0.589 UI script uses);
  (b) what the client does when SubmitContestEntry gets no answer (the world now answers ContestEntryResults false
  while the service is away); (c) whether live's Player Studio products, reviews and portraits were per account,
  per character or per server (we key rows by (world, character) and match a player's own rows on the realm = the
  character database the worlds share); (d) whether the Showcase pages were one site for all servers (they stay per
  world here, spec §6.6 option) and how a design bought on another server got its screenshots (a design taken from
  another realm gets no images: only the voxel snapshot travels).
- **Found so far:** FUN_1431ab880 (0.589): reads one byte, nothing after it, calls OnReceiveServerStatus(bool); no
  "store unavailable" text in either build (spec §7); wiki Player Studio / Showcase: sold for Daybreak Cash
  (account-wide currency); docs/showcase.md: pages on store*.landmarkthegame.com.
- **Searched:** the spec's sources (§2), coverage-695.md §0x45 / §0x98, the 0.589 decompile of FUN_1431ab880 and
  FUN_14319fc60.
- **Try next:** 0.695 UI Lua / ActionScript for OnReceiveServerStatus and the Contest window's timeout; the forum
  archive (design/forum/all) for "Player Studio" + "server" / "character"; the 0.695 Lua for portrait use
  (BindPlayerPortrait); a client test of the Contest window with the service stopped (TESTING-NEEDED 2026-10-16).
- **CLOSED 2026-11-05 (client map):** Already closed (pass 3, agent-leads3-a.md). (a) OnReceiveServerStatus has no
  consumer; (b) the Contest window closes at once on submit [P]; (c) creator character names are shown [P]; (d) the
  web pages are covered by L137.

### L125. How live's zone handed a build edit to the Environment Server (TASKS B.3; terrain-service.md §5.5)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN):** Id table fits forwarding ApplyDiff unchanged (pass 2); internal layouts are ours (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED [P ids]** — In the VoxelConstruction id table, the client requests are 1-9 and the zone↔Env twins start at 0xF. ApplyDiff has no twin, and 0x12 ZoneRequestFailedCellList is the Env→zone reply. Both fit forwarding the request unchanged. (trace/0695/agent-leads2-d2.md)
- **Need:** whether live's zone forwarded ApplyDiffRequest 0xF4/1 itself to the Environment Server or applied it
  against its own copy; the internal layouts of the Env Server messages (with L48).
- **Found so far:** the client's id table pairs the other client requests with zone-side names (ClientSelectionAreaRequest
  0x2 → ZoneSelectionAreaRequest 0xF; OffGridPasteClientRequest 0x5 → OffGridPasteZoneRequest 0x13; ClientUndoRedoRequest
  0x3 → UndoRedoRequest 0x10) but has **no zone-side twin of ApplyDiffRequest** — so live may have forwarded the client's
  ApplyDiffRequest unchanged (as ours now does, with our own envelope), or the zone applied it. EnvServerResponse 0xF4/0x15
  and ZoneRequestFailedCellList 0x12 are the Env → zone names. Ours (2026-10-16): no voxel copy in the zone, every write a
  transaction in the service, budget and filters sent as data (§5.5).
- **Searched:** trace/0695/architecture-leads.md L8 (server-only ids), re/out/agent_arch/serveronly_695.tsv,
  terrain-service.md §1.3.
- **Try next:** strings / RTTI near cVoxelConstructionPacketId* in both exes for a "Zone" ApplyDiff name; the 0.695
  admin monitor page 33 drawer for per-job fields that name the zone; dev posts on the voxel database / Environment
  Server (design/forum/all: "environment server", "voxel database", "apply diff").
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17 (agent-leads2-d2.md id table; agent-leads3-a.md). The
  zone-to-Env layouts are server-only. The client map has no zone-side ApplyDiff name.

### L126. ZoneDisplayNotification 0xF4/0x1B: when live sent it, which texts, and the bool (TASKS B.3; terrain-service.md §6)
- **CLOSED 2026-10-17 (pass 3, CLOSE-BY-DESIGN (use rule)):** Both bool paths proven; which texts live sent is server-internal. No packet dump with 0xF4/0x1B exists (Resources/PacketDumps: 8 files, none VoxelConstruction). Text ids beside 562155 are unrelated (ids are allocated by date) (trace/0695/agent-leads3-a.md)
- **Pass 2, 2026-10-17: ADVANCED** — Server-only text keys found: 1,906 CodeStringMappings keys appear in no client code, Lua, UI or AS3. The parameter-free ones (231) are the candidates for a bare text-id packet, e.g. Claim.SetTime.Error 577525 and Harvest.Fail.* (trace/0695/agent-leads2-a.md)
- **Sweep 2026-10-17: ADVANCED [P]** — 562155 is the text of Claim.LostClaimServerConnection (L142) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** what live used VoxelConstruction ZoneDisplayNotification for, which text ids, and the meaning of the bool.
- **Found so far [P]:** reader 0.695 FUN_14315b9d0 (0.589 FUN_1430b1310): u32 text id at +0x18, bool at +0x1c (default
  1 when absent); handler FUN_1431614a0 (0.589 FUN_1430b6880): text looked up through DAT_145431178 vtable +0x10; bool
  set → BaseClient::ShowSystemMessage (FUN_142d56570, named by its own profiler string); bool clear → DAT_145431a10
  vtable +0x28, the call that also prints "You have been invited to join group..." [I: the chat window]. We send text
  562155 "Unable to process the request. Connection to the Build SiteServer is unavailable." (same in 0.589 / 0.695)
  with the bool set when a remote Environment Server is away (Building, BuildingClipboard).
- **Searched:** the 0.695 decompile around FUN_143161530 (the dispatcher case), re/out/text_589.tsv / text_695.tsv.
- **Try next:** other text ids whose string table row sits beside 562155 (Construction.* / Claim.* server texts); the
  packet captures (Resources/PacketDumps) for a 0xF4 sub 0x1B; a client test of both bool values.
- **CLOSED 2026-11-05 (client map):** Closed by design (agent-leads3-a.md): reader FUN_14315b9d0 and handler
  FUN_1431614a0 prove both bool paths [P]. Bool set goes to ShowSystemMessage; bool clear goes to the chat-line path.
  Dispatcher FUN_143162830 case 0x1b confirms it. Which texts live sent is server-internal, and no 0xF4/0x1B capture
  exists. We keep 562155 with the bool set.

### L127. Ruin layers and outpost placement in the Environment Server (TASKS B.3; terrain-service.md §4.5, L76)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 2, 2026-10-17: ADVANCED [P]** — The page prints a ruin layer only by its list index. The record has no layer id or landscape field. (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED** — TerrainObjectDeploymentGroups.txt is the engine's terrain-object (DPO) system, not ruin layers (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** live's ruin-layer rule — what a layer is, what Desired counted, when a placement Failed — so placement can
  move from the zone (Game/Outposts.cs ChooseSlots / FillCaverns) into the service, and the zone's placement markers
  (outposts695d.txt, spire_base*.txt, landmarks_of_landmark.txt) become the service's records.
- **Found so far:** the monitor page's "Ruin Layer Info" record (Desired +0, Active +4, Failed +8, Last ID +0xC; spec
  §1.1); forum "Chaos Caverns without ruins/lost crystals" (2016-04-12). Built 2026-10-16 behind RuinLayers (off): one
  layer per landscape, every ruin_* / cavern_ruins_* stamp one instance (ruins.tsv), Failed always 0, reverted
  instances not removed; the zone's markers stay authoritative (copied into ruins.tsv / stamps.tsv at the import).
- **Searched:** terrain-service.md §1.1 / §4.5, trace/0695/ruin-stamping.md, terrain-695.md §4.
- **Try next:** the 0.695 drawer FUN_143163fe0 for the layer ids it prints; TerrainObjectDeploymentGroups.txt (server-only
  table, loader FUN_143be10a0) — whether it names ruin layers; dev posts on Chaos Cavern ruin counts.
- **CLOSED 2026-11-05 (client map):** Closed by design 2026-10-18 (agent-leads4.md). The monitor page prints a ruin
  layer only by its list index (drawer FUN_143163fe0). TerrainObjectDeploymentGroups is the DPO system. Live's
  ruin-layer rule is Environment Server logic and is not in the client.

### L128. Which Environment Server operations live counted under job types 4, 5, 6 and 17 (TASKS B.3; spec §1.1, L76)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Need:** the meaning of "Cell Temporary Modifications" (4), "Cell Generation" (5), "Cell Composite Update Lod" (6)
  and "Misc Cell Ownership Reusable" (17), and whether Total Jobs counted finished or current jobs.
- **Found so far:** only the names (FUN_143c74ef0 / FUN_143bb4ef0) and the page layout. Ours [I] (JobCounters.cs): digs
  and heals → 4; nothing → 5 (no server-side generation); cell body fetches → 6; owned-by lists and censuses → 17; the
  Heal tool and dev reads / writes → 7; Total = finished since start.
- **Searched:** terrain-service.md §1.1, re/out/agent_terrainsvc/envmon_695.c.
- **Try next:** the 0.695 decompile around FUN_143c74ef0's callers (any other user of the job-type enum, e.g. a
  per-type priority or a debug command); the client's EnvironmentServer* strings.
- **CLOSED 2026-11-05 (client map):** Closed by design on 2026-10-18 (agent-leads4.md). The client map confirms the
  client has only the job-type names (FUN_143c74ef0) and the monitor page (EnvironmentServerMonitorState
  FUN_14320ea00, page 0x21). No other client code uses the job-type enum, so which operations live counted under types
  4, 5, 6 and 17 is server-only. Our mapping stays as documented in JobCounters.cs [I].

### L129. How live picked the landscape and cavern of an Underground Adventure / Lost Crystal trip (TASKS 3.14 F2)
- **CLOSED 2026-10-17 (pass 4, CLOSE (built)):** Caves.TravelRandom rolls the type-3 beginning locations (Caves.cs:28-34, :414-430), the client's own server-half roll. Entry is stale (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED [P mechanism, I use]** — The server-half GetRandomCaveBeginningLocation ("Player attempting to roll random cave") rolls among the type-3 cavern-graveyard pieces, never the current one. It returns the piece's global position and cave id. (trace/0695/agent-leads3-c.md)
- **Pass 2, 2026-10-17: ADVANCED [I, 3 reports]** — Before 7 Jun, trips stayed on the same landscape and repeated the same caverns. P5734 answers that ("other worlds and biomes each time"). P5927 then extends it to the button. Built: NextCave prefers another landscape and cave biome (01e6ad6). (trace/0695/agent-leads2-c.md)
- **Need:** live's rule for "Chaos Caverns in any zone" (P5927, 30 Jun 2016) and "other worlds and biomes" (P5734):
  uniform over landscapes or caverns, weighted by players / biome, the player's own landscape left out or preferred,
  and whether every landscape's outposts existed at once or were filled by the Environment Server's ruin-layer jobs.
- **Found so far:** the client sends no destination (TeleportBase 0xFC sub 0x0B / 0x0D, "same" in 0.695); the server
  half of the pick is compiled into the client but never called: VoxelFarm::CaveManager GetRandomCaveBeginningLocation
  (0.695 FUN_143f84420) picks a cave index other than the current one, optionally filtered by node +0x60 (L51). Ours
  (Game/Caves.TravelRandom, Outposts.NextCave, 2026-10-16) [I]: a landscape at random, then a cavern; a landscape whose
  outposts aren't stamped yet is queued and the trip goes to a ready one; the crystal picks any placed outpost not
  locked out, and each use queues one random unplaced landscape.
- **Searched:** trace/0695/audit-outposts-695.md, architecture-leads.md (CaveManager), design/forum (Chaos Caverns
  threads), patch notes P5734 / P5927 / P5928 / P6092.
- **Try next:** the CaveManager's load path (who fills +0xd78 / +0x1480 / +0x14b8, L47 / L51) for a per-continent
  list; dev posts or streams on where trips landed after 30 Jun 2016; TerrainObjectDeploymentGroups.txt (L127).
- **CLOSED 2026-11-05 (client map):** Already CLOSED (built) 2026-10-17. The server half
  GetRandomCaveBeginningLocation (FUN_143f84420) rolls among the type-3 cavern-graveyard pieces, never the current one
  [P]. Caves.TravelRandom does the same (Caves.cs, agent-leads3-c.md / agent-leads4.md).

### L130. The Spire's Local Travel underground portal crystals on the other landscapes (Game/WarpNetwork.cs; TASKS 3.14 F2)
- **CLOSED 2026-10-17 (pass 4, CLOSE (built)):** Per-landscape crystals (WarpNetwork.Prepare / NodesFor), client confirm cost (CostOf :363-374). Discovery: the client keeps no state [P pass 3]; ours "all open" stays a choice (trace/0695/agent-leads4.md)
- **Pass 3, 2026-10-17: ADVANCED [P]** — Node +0x24 is not a discovered flag. It is the node's location key, compared from-vs-to for HubCost. The client has no discovery state; the +0x248 default (11674) has no reader. Cost bug: the client shows hub → crystal = 1 Lumen, but the server charges 2. Built: warp cost fixed 88fa629. (trace/0695/agent-leads3-c.md)
- **ADVANCED 2026-10-17 (design + client):** every island [I]: the 17 Dec 2014 notes describe a leyline hub on each
  underground level through Local Travel, and a player that day complained no island (of any) showed the layers.
  **Discovery [P, 2015]:** the 5 May 2015 notes say leyline crystals (surface and caves) "can be teleported to using the
  Local Travel option" once discovered — ours opens every node. The 0.695 warp manager's constructor (FUN_1435031a0,
  part_0108 ~13700) stores the cost item 1579 and composite 11674 (the "Leyline discovery" fanfare) among its defaults;
  the node record (reader FUN_143502390) is {u64 node, u32 type, u32 biome, u64 cell, f32 x, y, z, u32 +0x24} — the
  trailing u32 is unread by us and may be the per-player discovered flag [I]. Try next: the reader of node +0x24 and
  of manager +0x248 (the fanfare) to prove a discovery mechanic, then build per-character discovered crystals.
- **ADVANCED 2026-10-17 [runtime, harness]:** on landscape 391 (Arid Thicket) the server sent "warp network 91/391: 82 node(s) in 2 layer(s)"; `terminal hub 1` opened Local Travel and `luacode Teleport.SetCurrentLayer(1)` showed 391's underground crystal markers (scratchpad l130c-391-l1.png; layer 0 the hub, layer 2 none). So the client takes and draws a network for a non-home landscape. Note for tests: 391 loads slowly the first time (stuck ~50 % for minutes, allocator slots) — wait for "loading screen is now hidden". Whether live listed crystals off the home landscape stays [I].
- **Sweep 2026-10-17: NEEDS-RUNTIME** — — (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether live's warp network (WarpNetworkZoneNetwork 0x113 sub 2) listed underground portal crystals on
  every island, and which hub each used; today the server sends them for the home continent only (NodesFor:
  OnHomeContinent), while every landscape now has Chaos Caverns, outposts and treasure chests.
- **Found so far:** the packet carries (world, zone) and the client files networks per landscape (FUN_143454ec0); every
  island's Underground .cpa has exactly 81 Graveyard01 pieces (tile 111), as 406 (counted 2026-10-16 over the 39-byte
  tile records); Spire.HubGuidOn(zone) exists per landscape.
  Not built: per-landscape nodes and crystals (guid space per landscape, Enter on re-zone).
- **Searched:** Game/WarpNetwork.cs class notes, coverage-695.md 0x113 (both subs "same").
- **Try next:** check the client's Local Travel map on another island with a network sent (test copy); then build
  per-landscape nodes (crystal guid = landscape base + n, as the outposts).
- **CLOSED 2026-11-05 (client map):** Already CLOSED (built) 2026-10-17. Crystals are per landscape
  (WarpNetwork.Prepare / NodesFor), and the confirm cost now matches the client (88fa629). Node +0x24 is the location
  key, not a discovered flag, and the client keeps no discovery state [P, agent-leads3-c.md]. Our 'all crystals open'
  is a choice. Per-character discovery (5 May 2015 notes) would be a server-only option.

### L131. Lost Crystal trips to "other worlds" (P5734, 7 Jun 2016)
- **CLOSED 2026-10-18 (built 7e9af69, two-world harness verified):** "other worlds" = servers; trips hand over to another world of the gateway (client showed Courage); CAVERN_TRIPS_OTHER_WORLDS default true. [I]: even world weighting, no return trip.
- **Pass 3, 2026-10-17: UNCHANGED** — No post-7 Jun report of a trip landing on another world. (trace/0695/agent-leads3-b.md)
- **Pass 2, 2026-10-17: ADVANCED (reverses the sweep) [I strong]** — 2016 dev notes always use "world" for the server ("between landscapes or worlds", "same world to remove a group member", "on a new world called Events"). P5734 most likely means other worlds (servers), not only landscapes. Built: NextCave prefers another landscape and cave biome (01e6ad6). (trace/0695/agent-leads2-c.md)
- **Sweep 2026-10-17: ADVANCED** — The game's own "other worlds" means the Travel window's Other Worlds button → landscapes (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether a Lost Crystal could send a player to another world server (live had several per region) or the
  note means other landscapes; and if so, how the handover looked (the client's NextUndergroundReply has only a u64).
- **Found so far:** our world servers can hand players over (CrossWorld.Travel, TASKS B.10) but a crystal trip stays on
  this world's landscapes (Outposts.NextCave). The audit read "other worlds" as out of scope while one world runs.
- **Searched:** audit-outposts-695.md (P5734 row), patch notes, Travel.cs.
- **Try next:** forum / Reddit posts after 7 Jun 2016 describing crystal trips (world name in chat after a trip); the
  client's handling of a ClientBeginZoning carrying another world id after a NextUndergroundReply.
- **CLOSED 2026-11-05 (client map):** Built 7e9af69 and verified on the two-world harness. "Other worlds" means world
  servers. A trip hands the player over to another world on the same gateway (the client showed Courage).
  CAVERN_TRIPS_OTHER_WORLDS defaults to true. Even weighting between worlds and no return trip are ours [I]. Nothing
  in the client code can say more: NextUndergroundReply carries only a u64.

### L132. Live's navigation mesh: format, parameters and what page 32 counted (TASKS 6.61)
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client-side or archived source can show more; the server's current behaviour is documented per lead in trace/0695/agent-leads4.md (numbers ours [I] where noted).
- **Pass 2, 2026-10-17: ADVANCED [P RTTI + forum]** — There is no DebugPathQueryResponse class. Players' 2016 reports describe a voxel-aware navmesh that was rebuilt on edits and built lazily. (trace/0695/agent-leads2-d2.md)
- **Sweep 2026-10-17: ADVANCED (neg)** — No navmesh library in the 0.695 RTTI (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** how live's zone pathing built its navigation meshes (cell size, agent radius / height, climb, how voxel
  sections were "stitched", what "dynamic silhouettes" and "avoidance obstacles" were — props and creatures? P5781 says
  props' collision areas blocked creatures), the 0x1E / 0x4AA PathingDataMonitorUpdateResponse layout that fed page 32,
  and the 0x4A7 / 0x4A8 DebugPathQuery pair (request = two points + a byte from a two-click debug state, FUN_1436e3780).
- **Found so far:** page 32's field names and offsets (admin-pages.md), the request's channel string "Pathing" (not
  "ZoneCommand": a separate pathing back end?), the registry names 0x4A2-0x4AA, the Storybricks per-character
  "Pathing: %s" debug line and the `sb_pathing` draw toggle (pages 30 / 31). Ours is a column grid with our own numbers
  (trace/architecture/pathing.md §2-3, [I]).
- **Searched:** re/decomp_all_695 strings (navmesh, NavMesh, Pathing, Silhouette, Avoidance, hkai: no Havok AI names),
  coverage-695.md, families/001E_Command.md, the fileindex of both installs (no navmesh files by name), patch notes
  (P0805, P4225, P4266-P4267, P5265, P5781, P5924, P5979).
- **Try next:** the 0.695 exe's statically linked libraries for a navmesh library (RTTI / class names around the
  Storybricks code); the 0x4A8 response's reader if any (pkt.py on the registry entry); dev streams of the creature
  pathing demo (P4321, 22 Mar 2016 livestream) for what creatures did on build sites and around props.
- **CLOSED 2026-11-05 (client map):** Closed by design (agent-leads4.md); the client map confirms the client side.
  FUN_1432124f0 (PathingMonitorState page) only prints the server's counters: navmesh cells, stitch sections,
  characters, obstacles, job counts. FUN_14321c770 sends PathingDataMonitorUpdateRequest (admin "Pathing").
  FUN_14379b600 sends DebugPathQueryRequest 0x1E/0x4A7 (start, end, flag) after two clicks. There is no navmesh
  library and no 0x4A8 reader [P negative]. The build parameters were server-side. The only other source is the
  creature-pathing demo in the 22 Mar 2016 livestream (P4321), watched as frames with yt-dlp + ffmpeg (<tools folder>).

### L133. Player-edited terrain and props in creature navigation (TASKS 6.61)
- **CLOSED 2026-10-17 (built 73dc97c, harness round 60):** site solidity grid + prop footprints; story creatures path around player builds. Still [I]: live's use of PATH_BLOCK_RADIUS, crates not blocking.
- **Pass 4, 2026-10-17: BUILD (behaviour [P forum], mechanism ours)** — Story creatures keep a straight step on build sites (Creatures.NavMode returns null for `c.Story`), so they walk through player walls; live's pathed around walls / props (P5781, 2016 reports). Spec B1: a build-site solidity grid from the Environment Server + prop footprints (trace/0695/agent-leads4.md)
- **Pass 2, 2026-10-17: ADVANCED [forum]** — On live, creatures pathed around player walls and doorways and broke when a floor material changed, so edits did reach the navmesh. (trace/0695/agent-leads2-d2.md)
- **Need:** a cheap way for the creature navigation to see player edits — dug tunnels / filled holes in the Chaos
  Caverns, builds and dug ground on build sites (story creatures), and placed props as obstacles (live: P5781).
- **Found so far:** the grid reads only the generated world (cave pieces, baked surface heights) and the stamped ruins;
  story creatures on build sites therefore keep the old straight step, and cavern creatures don't see player digging.
  Reading edited cells per column would expand them (~0.4 MB each) or ask the Environment Server per step (latency).
- **Searched:** Game/Pathing.cs design notes; TerrainEdits / EnvironmentServer APIs (no coarse solidity summary).
- **Try next:** a coarse solidity summary per edited cell kept by the Environment Server (1.2 m blocks, like Sight's
  ruin grids) and pushed with its CellVersionsChanged, so the zone can drop and rebuild the nav tiles of changed cells;
  prop footprints (Game/ModelFootprints) as blocked columns on build sites.
- **CLOSED 2026-11-05 (client map):** Already closed: built in 73dc97c (site solidity grid plus prop footprints) and
  checked in harness round 60. What remains is [I] server behaviour (PATH_BLOCK_RADIUS, crates). Creature pathing runs
  on the server, so the client map cannot answer it.

### L163. Desperado's Deadly Arsenal (3038): which button ran each of its three named attacks
- **CLOSED 2026-10-17 (built 80a386c):** Desperado three-attack kit from input group 78 and rows 703-711 [I timings].
- **Pass 4, 2026-10-17: BUILD (optional, lowest) + FOUND [P]** — Desperado's input group 78 has three casts: LMB 793, RMB 794, E 795 [P]. The four "never craftable" weapons (3028, 3029, 3038, 3039) are exactly the launch weapons with an E cast [P] → a 3-attack generation that never went live [I strong]. Its attack damage formulas are client rows 703-711 [P]. Spec B4 (trace/0695/agent-leads4.md)
- **Need:** the slot (Basic / Power / Special E) of 573167 "Run n' Gun" (desc 573170: revolver shot, 25 % chance of
  Dirty Fighting 573184 for 4 s; params 703 / 706), 573168 "Get 'em Good" (573171: shank stab, Dirty Fighting = bleed
  3 × over 3 s; 704 / 707) and 573169 "All or Nothin'" (573172: dive forward with a mid-air burst, then a shank hit;
  710 / 708 / 711 / 709). Every other kit has two named attacks (Basic + Power; WeaponCombat.Kits), so this weapon used
  the Special (E) slot too, or a combo [I].
- **Searched (2026-10-17):** client tables (no row names 573167-573172), the wiki dump (no page for the weapon) and the
  forum scrape (no hit for its name or attack names); its recipe 3999 is retired (RecipeBook.RetiredRecipeItems).
- **Server today:** GenericKit ("Basic Attack" / "Power Attack", Affliction).
- **Try next:** the weapon's model → WeaponAnimationClasses → InputActionGroupEntries for that class (does it have an E
  cast?), AbilityParameterDefinitions rows 703-711 (which are DoT vs hit), videos / dev posts of the weapon.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-17, built 80a386c: input group 78 maps LMB 793 / RMB 794
  / E 795 [P]. Rows 703-711 come from the client tables.

### L164. RequestPlayerPositions (Command 0x1E sub 0x24 → 0x25): flags, element bools, who called it
- **CLOSED 2026-10-17 (pass 4, CLOSE-BY-DESIGN [P neg]):** No `RequestPlayerPositions` string in 0.589 UI/ScriptsBase.bin, UI/Admin (DebugAIWindow, DebugStateMachineWindow, TemplateView), UI/TestMod, nor in the 0.695 UI folder. No shipped caller in either build, so the flags / bools never reach a live player (trace/0695/agent-leads4.md)
- **Need:** the meaning of the request's two u8 flags (sender FUN_1435d3cb0 writes 1, 1), each PlayerPosition's three
  bools and four u32 (FUN_143385790; we write x, y, z, 1 as floats [I]), and who called `Ui.RequestPlayerPositions`
  (FUN_1435c8060) on live — no shipped 0.695 script does; the client's case 0x25 reads and frees the list.
- **Searched (2026-10-17, agent chat5):** UI/Default and Resources/Scripts Lua, UI/ScriptsBase.bin, re/as3, re/as3_695.
- **Try next:** the 0.589 ScriptsBase.bin and UI Lua; a Frida log of the native if a caller turns up.
- **CLOSED 2026-11-05 (client map):** Closed by design (pass 4) [P neg]. No shipped script in either build calls
  Ui.RequestPlayerPositions (FUN_1435c8060). The flags and bools never reach a live player; the client only reads and
  frees the 0x25 list.

### L165. Outpost rotation: live's period, share and trigger
- **CLOSED 2026-10-18 (pass 4, CLOSE-BY-DESIGN):** no client source for live's period; P5830 (16 Jun 2016) shows live placed outposts at run time [P], already followed. Rotation is a setting (OUTPOST_ROTATION_HOURS, default off = live's "at all times" placement, P4808). (agent-leads4.md §2)
- **Need:** how often live moved outposts between ruin slots and how many at a time (built behind OUTPOST_ROTATION_HOURS,
  default off, 779229a). Sources so far: help page ChaosCavern_2Outpost_FTE.html "change regularly" (may mean garrison
  state), P4808 "at all times", May 2016 players asking to "cycle them with each server reset".
- **Try next:** forum threads after June 2016 on outposts moving; the Environment Server page's Desired / Active /
  Failed / Last ID counters per ruin layer (admin page 33) in any capture; DespawnExportedTemplateRequest 0xF4/0x19 use.
- **CLOSED 2026-11-05 (client map):** Closed by design (agent-leads4.md §2). The client has no outpost rotation
  period. P5830 shows live placed outposts at run time, and the server follows that: OUTPOST_ROTATION_HOURS defaults
  to off, matching live's "at all times" (P4808).

### L166. HeroicMovement 0x0105 sub 3 from the 0.695 client is unreadable to the server
- **CLOSED 2026-10-17 (fixed 158ff76):** HeroicMovement {u16, u8 sub, u64 entity}; sub 3 SwimmingUpdate; relay restored (regression since b653b73).
- **Need:** the layout of the client's HeroicMovement (0x0105) packet, sub 3 (body seen: 03 01 00 00 00 00 00 00 00 00
  00 00 00 00), sent once around zone-in; the server logs "unreadable" (seen before and after 2026-10-17's numbering
  change, so not caused by it).
- **Try next:** the 0.695 writer of HeroicMovement (grep the decompile for the class name), then a server model.
- **CLOSED 2026-11-05 (client map):** Already closed (fixed 158ff76). HeroicMovement layout is {u16, u8 sub, u64
  entity}; sub 3 is SwimmingUpdate; the relay is restored.

### L167. Swimmers' state for players who come into range later
- **CLOSED 2026-10-18 (built ac6ecf8):** the client keeps the last SwimmingUpdate per character and has no full-state path on entity add, so the server now queues the swimmer's current state after AddLightweightPc (HeroicMovement.IntroduceSwimmer from PlayerManager.Introduce; dive flag set when under the surface [I]).
- **Need:** whether live sent a swimmer's current SwimmingUpdate (HeroicMovement sub 3) to a player arriving in range;
  the relay (158ff76) only forwards changes.
- **Try next:** the client's swim receiver for a full-state path on entity add; forum reports of swimmers shown standing.
- **CLOSED 2026-11-05 (client map):** Built ac6ecf8. The client map agrees: FUN_142cdc570 handles HeroicMovement 0x105
  sub 3 SwimmingUpdate for other entities and applies it to the actor. No full-state path on entity add appears in the
  summaries. The server therefore queues the swimmer's current state after AddLightweightPc
  (HeroicMovement.IntroduceSwimmer).

### L168. Live's movement-effect rows for sprint / boots / glide (follow-up of L160)
- **CLOSED 2026-10-26 (pe2-combat, best evidence; de3e79e):** semantics proven and built; 2016 magnitudes are server-only (every forum thread, patch note and boot wiki page searched) — the 2014 post's numbers stay [P 2014, I 2016]. Dash Soles / Roll Wraps found: each cast id is a direction (groups 82 / 153 modifiers 1 F / 2 B / 7 L / 8 R; no modifier = back) and the network's Evade_Roll switches on AbilityIndex (0-7 Roll, 10-17 Sidestep, 20-27 Translations_only, order F R L B FR FL BR BL) [P]; built: CastSuccess AnimationId = Roll set (415/465-467/474-477) for Roll Wraps, the slide (593-600) for Dash Soles [I which set], also to watchers. Runtime check: does the root motion move the player.
- **Need:** live's AbilityParameterDefinitions rows and durations per ability, hold / channel semantics (TRIGGER_ON 2 →
  CancelCast [I]), Dash Soles / Roll Wraps movement, Leaper's take-off damage (row 429?).
- **Built so far:** Game/MovementEffects.cs with shapes from the 14 Oct 2014 dev post [I].
- **Try next:** forum / video measurements of sprint speed and jump heights; the boots' wiki pages; a capture.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 (pe2-combat, de3e79e): the semantics are proven and built,
  including the Dash Soles / Roll Wraps direction ids and the Evade_Roll AbilityIndex sets [P]. The 2016 magnitudes
  are server-only, so the 2014 numbers stay [P 2014, I 2016]. The client map gives no new parameter table. One runtime
  check stays optional: does the root motion move the player.

### L169. PurchaseBundleWithInGameCurrency 0xD0: meaning of Lua args 1 / 3 and the 0x4B result fields
- **CLOSED 2026-10-26 (pe2-packets, best evidence):** the caller was live's web store page: the in-game browser's JS bridge SOEInGame.EvalLUA (BrowserCefChildProcess64.exe, store*.landmarkthegame.com / eqnlandmark.com hosts only; Landmark64 FUN_143b5bb70 ProcessEvalLuaMessage) ran the InGamePurchaseStoreScreen natives, so the argument order lived in Daybreak's page JS (no archive.org captures of store.landmarkthegame.com, L137). The 0x4B result is dropped by the client [P]. Server accepts both orders (StoreBundles.HandlePurchase); no change. (trace/0695/phaseE2-packets.md)
- **Need:** which argument is the bundle and which the quantity (arg 2 is checked but not sent); what the 0x4B u32s mean.
- **Searched:** luabind_695, b695 UI natives, lua_all, as3 / as3_695, decompile callers (no shipped caller).
- **Try next:** other client builds' scripts; runtime capture if a caller turns up.
- **CLOSED 2026-11-05 (client map):** Closed on best evidence (phaseE2-packets.md). The caller was live's web store JS
  through SOEInGame.EvalLUA (ProcessEvalLuaMessage FUN_143b5bb70), and the client drops the 0x4B result [P]. The
  client map has no in-client caller. The server accepts both argument orders.

### L170. Did live melee use server-started targeters (PlayerUpdate 0x27/9)? (from L140)
- **CLOSED 2026-10-26 (pe2-combat, best evidence):** mechanism and both follow-ups proven and built (no attackable test in the Sweep, our creatures have bodies, MaxTargets 0; bit 45 + Block effect = BlockStance) [P]; only live's per-weapon sweep numbers and the Block arc / height remain, server-only ability data (tables stripped, no capture) — ours = the server cone's Range / Size and the clip's AttackTime [I].
- **2026-10-18 FOUND [P] + BUILT (2fc0c49 / merge d11cead):** CasterInfoReply +0x118 targeter list (entry: u32 id, u32 type ^0xA142E048, u32 origin, u32 follow, f32 delay, u32 max targets, f32 duration, f32 start / end angle, f32 re-hit s, f32 radius, shapes); melee Cone swings send a Sweep; FindTarget 0x27/0x24 {u64 hit, u64 cast guid, u32 cast hash, u32 targeter, 16 × 0} checked against the server cone; ClientTargeterEnd 0x27/0x23 closes; no report → server resolves after the window (MELEE_TARGETERS=true). Block = attacker's 'was I blocked' check, not sent. Open: our creatures passing the client's attackable check, live's bit-45 / block component, sweep numbers.
- **Need:** whether ClientTargeterEnd / FindTarget were reachable on live (only after the server starts a targeter).
- **Searched:** the client's ability table is stripped (agent-l140.md).
- **Try next:** forum / video descriptions of melee targeting; patch notes on 'targeting'.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-26 (pe2-combat), proven [P] and built (2fc0c49 /
  d11cead): the CasterInfoReply +0x118 targeter list, the FindTarget 0x27/0x24 check and ClientTargeterEnd 0x27/0x23.
  Live's per-weapon sweep numbers and the Block arc are server ability data the client does not have (its ability
  tables are stripped). Ours come from the server cone and the clip's AttackTime [I].

### L171. BaseBroadcastPacket 0x4F: an operator "system broadcast" (agent-s2c-sweep.md §5 S2C-a)
- **CLOSED 2026-10-18 (7a12d42; verified 2026-10-26 pe2-packets) [P]:** layout i16 kind, name block {u32×3, first, last}, StringFixed<256> message, u32 text id (FUN_142c17410 / FUN_142cd9130); no *BroadcastFormat keys in 0.695, so "System Broadcast: %s". No client sender, no live mention: sent only on operator request (Game/Broadcasts.cs, dev "broadcast", admin page); ShutdownBroadcasts default false = live.
- **Need:** the exact body of 0x4F and whether live ever sent it; if wanted, an operator broadcast from the web admin
  (live default: not sent; a toggle per the live-default rule).
- **Known [P]:** handler FUN_142cd9130 prints "System Broadcast: %s" / "Broadcast from %s: %s" (System / Zone / World
  formats, Global.Text.%d ids) in chat and queues the `BroadcastMessage` on-screen notification (NotificationManager
  defines it). The client has no sender: AdminCommandPacketBroadcast* exist only as id-table names, no compiled class.
  Proposed body {u16 kind (0 player / 1 system …), u32 text id or 0, str sender, str message} [I].
- **Searched (2026-10-18, s2c sweep):** callgraph walk of every never-sent S→C handler in re/decomp_all_695 (Lua /
  notification / chat / system-message sinks); design/ wiki and forum (no live mention).
- **Try next:** pkt.py on FUN_142c17410 for the layout; forum / patch notes for broadcast or maintenance messages;
  ask the user whether an ops broadcast is wanted.
- **CLOSED 2026-11-05 (client map):** Still CLOSED [P]. The client map confirms the handler FUN_142cd9130 (Player /
  System Zone / World formats) and the reader FUN_142c24fd0. No client sender exists. Built in 7a12d42 and sent on
  operator request only.

### L172. PacketClientPendingKickFromServer 0x65: countdown kick warning (agent-s2c-sweep.md §5 S2C-b)
- **CLOSED 2026-10-18 (7a12d42; verified 2026-10-26 pe2-packets) [P]:** {StringFixed<128> message, u32 seconds} (case 0x2b, FUN_142c4a0d0); KickedFromServerTimedMessage missing from CodeStringMappings so the line is empty. No live trigger in any source: sent with the admin kick (Game/Kicks.cs) and at ≤ 30 s of a shutdown.
- **Need:** whether and when live sent it (admin kick, shutdown, idle kick) and its body (the seconds).
- **Known [P]:** zone dispatcher case 0x2b → ShowSystemMessage `KickedFromServerTimedMessage` with a seconds
  countdown. No live trigger found. Related: L68 (0x4C shutdown is only a chat line).
- **Searched (2026-10-18, s2c sweep):** the handler's sinks; design/ (no kick / maintenance warning found).
- **Try next:** the forum for kick or maintenance warnings ("disconnected in …"); the handler's reader for the field
  layout; it could front `/kick` or the shutdown notice.
- **CLOSED 2026-11-05 (client map):** Already closed [P] (7a12d42; checked 2026-10-26 in pe2-packets). The body is
  {StringFixed<128> message, u32 seconds}, handled in case 0x2b by FUN_142c4a0d0. It is sent with the admin kick and
  at <= 30 s before a shutdown.

### L173. WeaponHitFeedbackPacket 0x32/0x10: a hit-confirm sound (agent-s2c-sweep.md §5 S2C-c)
- **CLOSED 2026-10-18 (leadsfix, FOUND [P]):** the 12-byte WeaponHitFeedback layout has no effect on 0.695 (ReticleHandler is missing; the sound data has no GLOBAL_HUD). No server change.
- **Need:** whether live sent it on each hit (an audible hit confirmation) and its body.
- **Known [P]:** case 0x10 → FUN_1433ff920: ReticleHandler:OnEnemyHit / OnAllyHit (undefined in 0.695) **and**
  FUN_1431f8000 (SoundPlayer DAT_145431358) picks a sound from its ActorSoundEmitter config (+0x3d0) and plays it
  (FUN_143db04a0). The visual hit marker comes from health updates (Health.cs). re/tools/verdicts.tsv: parked.
- **Searched (2026-10-18, s2c sweep):** handler sinks; wiki / forum / notes (no "hit sound").
- **Try next:** read the SoundPlayer config at +0x3d0 (hash 0xcfd6cc9b, FUN_1431f76a0): if it names Landmark combat
  sounds, live used it; then the body layout (pkt.py) and a live-default toggle.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (leadsfix, [P]). Case 0x10 goes to FUN_1433ff920. It
  calls ReticleHandler OnEnemyHit / OnAllyHit, which 0.695 does not define, and the SoundPlayer path, whose sound data
  has no GLOBAL_HUD entry. So the 12-byte WeaponHitFeedback has no effect on 0.695 and there is nothing to send.

### L174. Guild invitations list, News row removal, full guild data (agent-s2c-sweep.md §5 S2C-d)
- **CLOSED 2026-10-18 (da8feb2; verified 2026-10-26 pe2-packets) [P]:** 0x14 at every world entry (client queues the invite popup itself for type-1 invitations), empty 0x12 for a player in no guild, 0x1B when the News cap drops rows; zone Guilds.cs and SocialServer GuildService.cs the same.
- **Need:** whether live sent GuildInvitationsPacket 0x83/0x14 (pending invites, e.g. to players who were offline),
  GuildRemoveLogUpdatePacket 0x83/0x1B (removing a News row) and GuildDataFullPacket 0x83/0x12, and what the 0.695
  guild window shows for each.
- **Known [P]:** FUN_142ef25f0 fills the client's pending-invite list (+ FUN_1433da9d0); no Lua / notification sink
  for the three. Server today: invites re-offered after a relog within 5 minutes, News rows (GuildLogEntries).
- **Searched (2026-10-18, s2c sweep):** handler sinks in re/decomp_all_695.
- **Try next:** the 0.695 GuildWindow AS3 data sources for invitations and news; the forum on whether invites survived
  logout; GuildUpdateAppData against the server's AppDataFieldSub.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (da8feb2; verified 2026-10-26 pe2-packets) [P].

### L175. PacketTargetClientNotOnline 0x1A: which live path sent it (agent-s2c-sweep.md §5 S2C-e; follows L67 d)
- **CLOSED 2026-10-26 (pe2-packets, best evidence; built d69050d):** {u64, StringFixed<32>} (FUN_142c4af20); the client's PlayerNotOnline fills [*player*] with the local player (FUN_142fdd650 → FUN_142fdd4b0), and 0x19 has no client sender, so live's triggers were server-internal routing with no record (forum / wiki searched). Server: same text via ShowSystemMessage with the target's name; TargetNotOnlinePacket (default false) sends 0x1A.
- **Need:** the live path that produced it (the world wrapping a client message for a target,
  ClientToTargetClientsZoneWrapped 0x19), so the server knows when to send it.
- **Known [P]:** {StringFixed<32> name}, zone case 6, chat line PlayerNotOnline = text 560709 (L67 d,
  agent-leads2-d1.md). No 0x19 client sender exists. Whisper to an offline player is already answered as PacketChat
  kind 3 (Chat.cs:261).
- **Searched (2026-10-18, s2c sweep):** handler sinks; the client's senders (none for 0x19).
- **Try next:** which client messages the world wraps with a target; candidate use: tells / guild lines when the
  social back end is down.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 on best evidence [P layout]. The packet is {u64,
  StringFixed<32>} (FUN_142c4af20). The client's PlayerNotOnline fills [*player*] with the local player (FUN_142fdd650
  → FUN_142fdd4b0). The client has no sender for 0x19, so live's trigger was internal server routing. Built in d69050d
  (TargetNotOnlinePacket toggle).

### L176. InstancedGamePlayerRemovalPacket 0x10D/0x14: side effects our removal may miss (agent-s2c-sweep.md §5 S2C-f)
- **CLOSED 2026-10-18 (e0c161c; verified 2026-10-26 pe2-packets) [P]:** FUN_1434e8cd0 = the shared reset FUN_1434e2330 + leave camera mode 0x20 (FUN_142d4eaa0); the server now sends the removal after its sequence and ends observers' watch when a game goes.
- **Need:** whether our removal sequence (Membership(false) + State 0 + ObserverRegistration 0, InstancedGames.cs:1045)
  leaves chat channel 0x11 or observer camera mode 0x20 set on the client, which live's removal packet resets.
- **Known [P]:** case 0x12 → FUN_1434e8cd0 → FUN_1434e2330 clears game / observer (+0x38 / +0x40), runs
  CloseEndGameScoreboard (global.lua) and OnCloseGameInProgressDialog, and resets chat channel 0x11 (FUN_14336f480).
- **Searched (2026-10-18, s2c sweep):** handler sinks only.
- **Try next:** read FUN_14336f480(…, 0x11) and FUN_142d4eaa0; a harness check after leaving a site game (chat
  channels, camera); or send 0x10D/0x14 after our sequence and compare.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 [P] and verified 2026-10-26. FUN_1434e8cd0 = shared
  reset FUN_1434e2330 + leaving camera mode 0x20 (FUN_142d4eaa0). The server sends 0x10D/0x14 after its sequence and
  ends observers' watch (e0c161c).

### L177. Recipe cooldowns and closing the crafting window (agent-s2c-sweep.md §5 S2C-g)
- **CLOSED 2026-10-26 (pe2-packets; built 471aa71) [P]:** server closes a station window its player left (0x42/0x24 bool 0; the client has no distance close), default CraftingWindowCloseAway=true is live: Update Notes 02.20.14 "The crafting window will now close automatically when you move away from the crafting station." No recipe cooldowns (COOLDOWN_TIME 0 in all 2,363 rows). Citation added in local/pe2-packets 43987ab.
- **Need:** whether live sent PlayerRecipeDataUpdatePacket 0x42/0x1E (data names CooldownRemaining / CooldownTotal:
  recipe cooldowns) and RecipePacketZoneCraftingWindow 0x42/0x24 to close the station window when the player walked
  away.
- **Known [P]:** ZoneCraftingWindow {u32, u32, bool}: bool 0 closes, 1 refreshes (L143; FUN_142f39870 → FUN_142f381b0 /
  FUN_142f3c630(…, 1)). Both are data-driven or a window close, so the sink scan does not cover them.
- **Searched (2026-10-18, s2c sweep):** handler sinks.
- **Try next:** the CraftingWidget AS3 for CooldownRemaining; recipe / station tables for cooldown columns; the forum
  for the crafting window closing when walking away.
- **CLOSED 2026-11-05 (client map):** Closed on 2026-10-26 [P], built in 471aa71. The server closes a station window
  the player has left with 0x42/0x24 bool 0, because the client has no distance close of its own. Update Notes
  02.20.14 confirm live did this. There are no recipe cooldowns: COOLDOWN_TIME is 0 in all 2,363 rows.

### L178. How a ProxiedProp's model actor gets its motion state (agent-platform-collision.md §8.5 L-pad-actor)
- **CLOSED 2026-10-18 (leadsfix, FOUND [P]):** FUN_142eb1950 C14 pushes the interpolated pose into actor +0x6E0's graphics object (vfunc +0x40); gated only by the 0x4D local-management release (round 88).
- **Need:** the writer of actor +0x2D8 (the actor's motion state) for a ProxiedProp, so the visible Magical Platform
  model follows the 0x7F records.
- **Known [P]:** writers seen so far: actor vfunc +0x100 FUN_143d0cf70, called directly only by FUN_142ec0000
  (projectile physics), and the entity +0x240 handle path FUN_143501530. Round 81: pad spawned with mode 2 and owner 0,
  records every 500 ms, the model still looks static, the rider sends ~33 updates/s.
- **Searched (2026-10-18):** the whole 0x7F → SetTransform path gate by gate, statically (agent-platform-collision.md §8).
- **Try next:** the round-82 hook (hook_platform.js, §8.4): if `moved` > 0 with a static model, trace ProxiedProp's
  actor creation (vfunc +0x58 by +0x1EB0, DAT_145431080).
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 (leadsfix, [P]). FUN_142eb1950 (C14) pushes the
  interpolated pose into the graphics object at actor +0x6E0 (vfunc +0x40). The only gate is the 0x4D local-management
  release, verified in round 88.

### L179. The rider's ~33/s movement bodies on a moving pad (agent-platform-collision.md §8.5 L-pad-rider-bodies)
- **CLOSED 2026-10-18 (leadsfix, FOUND [P layout]):** the platform block travels only in type 0 bodies and the relay forwards it unchanged. Built: time-ordered flush per mover (a68c880, MovementFanout.InTimeOrder). Runtime split of body types: hook_leadsB.
- **Need:** a server-side log of the rider's movement bodies while on the pad (flag 0x10000000, +0x80 platform
  transient id, +0x70 offset): it tells whether the client already treats the pad as moving (gap actor-only, L178).
- **Known [I]:** FUN_142ecc7f0 adds flag 0x10000000 and the platform transient id at +0x80 when the rider's ground
  object is a moving entity (agent-e3-platform.md §2.3).
- **Searched (2026-10-18):** static only (agent-platform-collision.md §8.1 point 5).
- **Try next:** a debug log of those bodies in the world's movement handler; check that the positions travel along the
  pad's leg.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (FOUND [P layout]). The platform block travels only in type 0
  bodies, and the relay forwards it unchanged. Built: MovementFanout.InTimeOrder.

### L180. New-player site slate slab (audit-wiki-gaps.md gap 12)
- **REBUILT 2026-11-01 (pioneer-slab-live.md):** the 2016 videos and the wiki's 1 Jul 2016 screenshot show a full 210 m square, not claim3x3: PioneerSlab "site" (default) builds it voxel by voxel; claim3x3 / claim1x1 stay selectable. What is still open: L260.
- **PARTLY CLOSED 2026-10-26 (phaseE2-social, best evidence; phaseE3-stale.md §3):** the claim*.otd slabs are server-side assets (no client code loads them); no material table makes index 53 a slate (0.589/0.695 VoxelMaterials, VoxelMaterials1.xml id 53 = Biome_Everfrost_Snow02, no remap), so live's slate, template and height were server data. Built as claim3x3 / material 26 behind PIONEER_SLAB / PIONEER_SLAB_MATERIAL. Visual check of live's slab: new lead (archive image / video, Wayback blocked). Still open: what live's slab looked like (template, height) — new lead L210.
- **Built 2026-10-18 (leadsfix 40ebd6d):** claim3x3 template (525x5x524, 763,000 solid voxels) stamped solid-only under new Pioneer surface sites, material PIONEER_SLAB_MATERIAL (26), top layer on the ground voxel, 40 m Starting Location corner left as ground; PIONEER_SLAB claim3x3|claim1x1|off; dev `pioneerslab`. **Still open:** which template live used and its exact height. Try next: wiki image Landmark-pioneer-landscape.jpg, Verlin EQL's Pioneer video, an older VoxelMaterials table (was index 53 ever a slate?).
- **Need:** the shape, material and placement of the "slate slab" on new players' automatically placed sites.
- **Known:** update notes 30 Jun 2016 (design/forum/patches/2016-06-29-57596): "Corrected some issues with the slate
  slab placement on new player claims." [P]; probably a floor under the Starting Location [I]. Server today: the new
  Pioneer site gets only the Starting Location (Pioneer.cs Place; Claims.EnsureStartingLocation).
- **Searched (2026-10-18, wiki-gaps audit):** the 2016 patch notes and developer posts.
- **Try next:** Daybreak / starter designs, ExportedTemplates, the tutorial goals ("Your Home is Your Castle",
  Building Block Basics); forum threads around 29 Jun 2016 on new-player claims; then stamp it under the Starting
  Location on new Pioneer sites.
- **CLOSED 2026-11-05 (client map):** Rebuilt 2026-11-01 (pioneer-slab-live.md); what is left is tracked in L260 (size
  and height after the 30 Jun 2016 fix, exact material). The client map confirms the slab templates are server-side:
  no client function names claim3x3 / claim1x1 / .otd slab assets. So nothing about live's slab is in client code;
  L260's sources are the 2016 videos and the wiki screenshots.
- **Server change:** none (remaining work under L260)

### L181. Voice chat (Vivox, Voice 0xB9): what live sent, and a clean "unavailable" answer (audit-wiki-gaps.md gap 13)
- **PARTLY CLOSED 2026-10-26 (phaseE2-social, best evidence; phaseE3-stale.md §3):** live's Vivox account names, URL and channel URIs were server-only (the client takes URIs and display names verbatim, parses nothing; only a debug host "enlp.vivox.com" is built in). Live behaviour recorded from the 2014-15 notes (off by default; Proximity 20 m, guild channel named after the guild, party channel; push-to-talk). Server sends no 0xB9 = the client's clean voice-off state. Self-hosted voice: new lead. Still open: a voice service for self-hosted servers — new lead L211.
- **Layout documented 2026-10-18 (leadsfix ac7d358):** VoiceLogin / JoinChannel field roles and channel types in VoiceHandler comments and docs/protocol.md; the server sends no 0xB9 (the clean "unavailable" state). **Still open:** live's Vivox account naming, URL and channel URIs; self-hosted voice.
- **Need:** the 0xB9 layouts, what live sent (Vivox account / channel URIs for the Local and Guild channels), and
  whether the client survives a "voice unavailable" answer.
- **Known:** wiki Chat: voice Local / Guild channels, push-to-talk [W]; client VivoxWrapper and VoiceChatWidget
  (trace/UI-AUDIT.md:881-888) [P]. Earlier notes wrote it off (trace/systems/social.md:45 "not needed",
  social-service.md:168 "out of scope"); reopened here (nothing is written off). Server today: Telemetry.cs:94 only
  logs VoiceChatEvent.
- **Searched (2026-10-18, wiki-gaps audit):** wiki Chat, the client UI audit.
- **Try next:** the 0xB9 family readers and the VoiceJoinChannel sender in re/decomp_all_695; answer VoiceJoinChannel
  cleanly so the widget does not wait [I]; self-hosted voice stays a later option.
- **CLOSED 2026-11-05 (client map):** Closed for the client side (phaseE2-social.md, phaseE3-stale.md section 3).
  Live's Vivox URIs and account names were server-only; the client takes them verbatim [P]. Sending no 0xB9 is the
  client's clean voice-off state. Self-hosted voice is tracked as L211.

### L182. Travel to Friend cooldown (audit-wiki-gaps.md gap 15)
- **CLOSED 2026-10-18 (leadsfix, FOUND [P], built 6031b28):** 2016 had no cooldown (removed 5 May 2015); default 0. A non-zero FriendTeleportCooldownSeconds goes into 187's caster info +0x70 (→ record +0x14c, timer keyed by +0x7c, started on CastSuccess when +0x80 set) and the client refuses with 562080 itself. Stat 53 has no client reader. Follow-up: L188 (185 / 186).
- **Need:** the cooldown length of Travel to Friend (ability 187) and the meaning of calculated stat 53
  cStatTeleportCooldown.
- **Known:** wiki Chests: "There is a 'cool down' period for traveling instantly, so teleport to friend may not work if
  it was used recently." [W]. Server today: never refuses a repeat; stat 53 is sent as 0 (Abilities.cs:442-470,
  DefaultCalculatedStats.cs).
- **Searched (2026-10-18, wiki-gaps audit):** wiki rule pages.
- **Try next:** the ability record / CasterInfoReply for 187 (cooldown field); the client's readers of stat 53 (a
  hotbar cooldown?); the forum. Then a server setting, off until a source-backed default exists.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-18 [P], built 6031b28: no cooldown in 2016, caster info
  +0x70 path. Follow-up is L188.

### L183. Mail attachment stack cap of 9,000 (audit-wiki-gaps.md gap 16)
- **CLOSED 2026-10-18 (leadsfix):** the 9,000 cap is server-side; the client has no cap. Already built (Mail.cs OverStackCap). Only source the wiki [W].
- **Need:** whether live capped a mailed stack at 9,000, and whether the client or the server enforced it.
- **Known:** wiki Trading: "The largest stack of gathered materials … that can be sent at once it 9,000." [W]. Mail.cs
  has no cap.
- **Searched (2026-10-18, wiki-gaps audit):** wiki Trading; Mail.cs attachment checks.
- **Try next:** the client's mail compose / attach path for a limit; if there is none, a server cap with result 5
  ("attachment is invalid").
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-18. The client's mail attach path has no stack cap; the 9,000
  limit was server-side [W wiki Trading]. Already built (Mail.cs OverStackCap).

### L184. Live's trade delay on store purchases (audit-wiki-gaps.md gap 7)
- **CLOSED 2026-10-18 (leadsfix, built e225311):** 12 h [P dev, forum 2014-03-26-26036]; STORE_TRADE_WAIT_HOURS default 12; tooltip reply u64 at item record +0x120 = TradeableAfter Unix seconds → Lua FraudTimer → "UI.TradableInWithTime". Open sub-point: whether ClientItem add / update packets also carry the timer.
- **Need:** the waiting period before Marketplace purchases became tradeable, and whether the client's item record
  carries the time.
- **Known:** client text 577356 (Fantasy Parlor Pack): "there is a waiting period before purchased items become
  tradable" [P]; wiki Trading "12-24 hours", wiki Pocket "after a time limit" [W]. Server today: store items are
  tradeable at once (Store.cs:485). Proposed: TradeableAfter + STORE_TRADE_DELAY_HOURS, default 24 [I]
  (audit-wiki-gaps.md §2 item 6).
- **Searched (2026-10-18, wiki-gaps audit):** wiki Trading / Pocket, client texts.
- **Try next:** dev posts and patch notes for the exact period; the item record / tooltip readers for a
  tradeable-after time.
- **CLOSED 2026-11-05 (client map):** Open sub-point now answered [P]. The only reader of the 400-byte item record
  that holds +0x120 FraudTimer is FUN_142f17a30. It is called from FUN_142f17070 / FUN_142f18450, which are reached
  only through the Inventory 0x2D dispatcher FUN_142f202e0 (sub 0x12 ItemTooltipReply). The ClientItem add / update
  path uses its own ClientItem readers (e.g. FUN_142e46670) and no FraudTimer. So the tooltip reply is the only
  carrier of the trade timer. The 12 h period is already built (e225311).
- **Server change:** none (TradeableAfter in InventoryTooltipReply +0x120 is the only place needed)

### L186. How far GetStateAtTime extrapolates past the newest 0x7F record (audit-bandwidth-2026-10-18.md R7 d)
- **CLOSED 2026-10-18 (leadsfix, FOUND [P], built 6fdcf7f):** the extrapolation limit is +infinity (agent-leadsB); straight legs (|Quaternion.Dot| > 0.99999) at 1000 ms, turning legs 500 ms.
- **Need:** the extrapolation limit K: how far (time) control-mode-2 playback (FUN_1435a53e0) runs along the record's
  velocity (+0x1F0) past the newest record before it holds.
- **Why:** R7(d) (1000 ms records on platform legs with no turn: ~50 % less moving-platform traffic, about 126 → 63 B/s
  per viewer) is safe only if the client extrapolates at least that far; otherwise the platform moves in steps. Until
  then the 500 ms rate stays.
- **Known [P]:** it picks the two records around the render time and blends them; it "extrapolates a little past the
  newest and then holds" (agent-platform-collision.md §8.2 C11). The tail of the function has not been read.
- **Try next:** read the tail of FUN_1435a53e0 in re/decomp_all_695 for the clamp; the history and render times in
  the hook_platform.js log.
- **CLOSED 2026-11-05 (client map):** Already closed [P] and built in 6fdcf7f: there is no extrapolation limit
  (agent-leadsB). The map summary of FUN_1435a53e0 (picks the two samples around the render time and interpolates) is
  consistent with that.

### L187. Control mode 2 render delay (agent-platform-collision.md §8.3; audit-bandwidth-2026-10-18.md §2.2)
- **CLOSED 2026-10-18 (leadsfix, FOUND [P]):** render delay = max(age, 0.15 s); the pad model, its collision and a rider share it. No server change.
- **Need:** the delay the client really uses for mode-2 playback, whether the visible pad then lags its collision body
  and rider by that delay, and what live's clock sync gave for it.
- **Known [P]:** age at arrival = entity +0x1684; delay +0x48AC = max(age, 0.15 s); render time = clock − delay;
  GetStateAtTime works within the last ≥ 1 s of records. A wrong clock offset only shifts or flattens playback (our
  records carry ServerClock.Milliseconds; Synchronization 0xC3 answers with the same clock).
- **Try next:** the hook's age1684 and render times against the server's send times; compare the rider's positions
  (L179) with the pad's records.
- **CLOSED 2026-11-05 (client map):** Still CLOSED (FOUND [P]): render delay = max(age, 0.15 s). The pad model, its
  collision and the rider share it.

### L188. Spire / My Site travel cooldown (abilities 185 / 186) (leadsfix 2026-10-18, follows L182)
- **CLOSED 2026-10-26 (pe2-combat, best evidence; 813ca1a):** the old 60 s was the Cozy Campfire capture (ability 1098) the travel bodies were copied from, not travel data [P]; live dropped the Stone of Recall's cooldown on 5 May 2015 and the 21 Mar 2016 Teleport menu replaced it, no later source names one [P notes, I 2016]. Default now 0; setting TravelCooldownSeconds (TRAVEL_COOLDOWN_SECONDS) sends a value in 185 / 186's caster info +0x70 and the server checks it.
- **Need:** live 2016's cooldown, if any, on Travel to Spire (185) and Travel to My Site (186).
- **Known [P]:** both still use the 1098 capture's caster info: +0x70 = 60 s with +0xa4 = 1, so the client enforces a
  60 s cooldown itself (same path as L182: record +0x14c, CastSuccess starts the timer). Whether live 2016 sent that
  is unknown; the capture is from the 0.589-era build.
- **Try next:** 2015-2016 patch notes and dev posts on travel cooldowns (design/forum, design/wiki Travel / Spire
  pages); then a setting per ability (live default once a source exists).
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-26 (pe2-combat; 813ca1a). The old 60 s cooldown came from
  the Cozy Campfire capture (ability 1098) [P]. Live dropped the recall cooldown on 5 May 2015, and the 21 Mar 2016
  Teleport menu replaced it. The default is now 0, with an optional TRAVEL_COOLDOWN_SECONDS sent in caster info +0x70.

### L189. SendSelf CastKeySeed (+0x753f0) (ss4 2026-10-18)
- **CLOSED 2026-10-26 (pe2-packets, best evidence):** the seed makes the CastAttempt cast hash ((counter +0x753f4 & 0xff) ^ seed) * 0x502c3f11 (FUN_142e0f810; hash +0x20, counter +0x28), the cast identity every answer echoes [P]. Live's seed policy / check was server-only (one capture, 0x5BB9EB0B). Server: random non-zero seed per session, hash checked and mismatches only logged (local/pe2-packets 43987ab).
- **Need:** whether live randomised the seed per login, and what the server did with the per-cast key it feeds.
- **Known [P]:** FUN_142e0f810 ("send cast to zone") mixes it into a per-cast value (→ FUN_142e04a90); the only live
  capture sent 0x5BB9EB0B. The server sends 0 and never checks the cast key.
- **Searched:** 0.695 decompile users of +0x753f0; server code.
- **Try next:** the cast request's field that carries the mixed value and whether any server reply echoes it; a second
  capture (other session) to compare the seed.
- **CLOSED 2026-11-05 (client map):** Closed on 2026-10-26 [P]. The seed feeds the CastAttempt hash, ((counter
  +0x753f4 & 0xff) ^ seed) * 0x502c3f11, in FUN_142e0f810, and every answer echoes it. Live's seed policy was
  server-only (one capture: 0x5BB9EB0B). The server now sends a random non-zero seed per session and only logs
  mismatches.

### L190. CurrentAdventureId (+0x114) and PlayerUpdate 0x36 SetCurrentAdventure (ss4 2026-10-18)
- **CLOSED 2026-10-26 (pe2-packets, best evidence):** layout {u64 player, u32 adventure, list<u32>, list<u32>, list<bool>} [P]; stored at pcdata +0x114/+0x118/+0x130/+0x148 and handed to the quest manager's (+0x268b0) hook FUN_142f2dd50, an empty function in 0.695 and 0.589; no reader, Lua, AS3 or table; AdventureAdd / SetPhase only as id names. EQN adventure system with no Landmark use; server sends 0 / nothing (matches the capture).
- **Need:** the meaning of SetCurrentAdventure's payload and the +0x118 / +0x130 / +0x148 arrays.
- **Known [P]:** only PlayerUpdate 0x36 (dispatcher FUN_142cdfa60 case 0x35, reader FUN_142c2b4b0) writes them; no
  client reader of the stored values found. Live sent 0.
- **Searched:** player-global, +0xf18 and ClientPcData-method accesses.
- **Try next:** Lua / AS3 names with "Adventure" (re/as3_695, UI scripts); the 2016 Adventure (game) system docs in
  design/wiki; xrefs from the GameFinder / instanced-game code.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 (pe2-packets): PlayerUpdate 0x36 layout is {u64, u32,
  list<u32>, list<u32>, list<bool>} [P]. It is stored at pcdata +0x114..+0x148 and handed to the quest manager hook
  FUN_142f2dd50, which is empty in 0.695. It is unused EQN adventure code. The server sends nothing, which matches the
  capture.

### L191. February 2017 build: strong fingerprints of Landmark64.exe, Locale\en_us_data.dat / .dir — **done 2026-10-20**
- **Had:** SHA-256 of the three Feb 2017 files so LaunchPad can verify that build fully.
- **Resolved:** genuine copies matched Daybreak size+CRC32; pinned in `landmark-0695-files-sha256.csv`. Exe build
  string is `0.699.1.132863` (January's is `0.695.1.132647`); pack version stays `0.695.1.132647`.
  - `Landmark64.exe` 91222528 / ED231C3C → `84D465705AEAA98E9D176DE5EAF02BD17649133FBC411001553D64B38B22CBF5`
  - `Locale\en_us_data.dat` 1394363 / 10E110DF → `C455D39621241D8FAF66DC223C55F7837C09A46CB7796F4FCDEC4B7169753527`
  - `Locale\en_us_data.dir` 636374 / 7C48670B → `08B9EA2A8C902AA14B381C15A81E47D5CBB269616C618E5A7C037E414A18180A`
- **Prior notes kept:** CDN blob path still can't reconstruct hashes without Daybreak's key; AllowFebruaryWeak is now a
  no-op on current LaunchPad.
- **CLOSED 2026-11-05 (client map):** Done 2026-10-20: the Feb 2017 SHA-256 values are pinned in
  landmark-0695-files-sha256.csv after a Daybreak size + CRC32 match.

### L192. Emote / animation details not provable without a live capture (animaudit 2026-10-18)
- **CLOSED 2026-10-26 (pe2-combat; 9226d91, 813ca1a, de3e79e):** (a) ChatPacketFromStringId is the client's only [*speaker*]/[*target*] path — matches [P]; (b) EmoteLoop lasts through walking (locomotion SM 206: 1408 in, 1415/1416 out only on EmoteLoop < 0.5) [P] — loops now remembered like moods; (c) zone commands replace the client's chat commands (FUN_142dd7560), the client's own word 570042 + lines → /yell is the emote (setting YellIsEmote, default on) [I strong]; (d) /emote /em /me are the client's free-text emote (FUN_14336e150 0x37) — our "emote" hid it, now /emoteclip [P]; (e) the caster plays CastSuccess +0x3c / CastContinue +0x48 — matches [P]; (f) UsePotion 287 and the Class 7 throw 41/42 are the network's only clips — built [P clips, I choice]; (g) re-zone keeps the player entity (FUN_142d60340) — consistent [P]; (h) revive = 840 ReviveAlly / 841 / 837 — built; no selection exists for a build pose (new lead N2); (i) off hand slot 11 built (F2).
- **Need:** (a) the live packet for emote chat lines (we send them like /playdead's); (b) whether /talking ends on move
  (then remember it like a stance); (c) /yell vs the client's shout command; (d) "/emote" free-text vs our "/emote <n>";
  (e) whether the six-shooter shooter's own client animates its shots; (f) which clip live played for potions (UsePotion
  287?) and dynamite on watchers; (g) stance / mood on the player's own client across a cross-landscape re-zone;
  (h) building pose and revive as seen by watchers; (i) shields (off hand slot 11) on players / creatures.
- **Try next:** client tests for (b) (c) (d) (e) (g); 2016 videos for (f) (h); decompile for (c) (d).
- **CLOSED 2026-11-05 (client map):** Already closed (pe2-combat; 9226d91, 813ca1a, de3e79e): items (a)-(i) are
  answered. The build-pose part (h) moved to L204, which this pass answers from the client: watchers do animate a
  builder, driven by the WorldEditing 0x10C stream (see L204).

### L193. Hotbar placement on the active bar (invequip 2026-10-18)
- **CLOSED 2026-10-26 (pe2-building, phaseE2-building.md L193):** the client never sends the active bar. Ui.SetActiveActionBar → FUN_14344eaa0 only stores +0x78. Hotkey use and every 0x9A request name their own bar, and 0x2D/6 is unused. So bar 0 first is the only rule a server could apply, and it matches the client routine for every player who never switched bars. A2 cannot happen: the server never refuses a main-hand right-click equip. A3: a definition slot counts when the item does not stack (FUN_14344daa0, +0xe4 == 1); the server now checks that (a9f8d95). Tool 7 = ToolLocation, the client's tool reset when the held item changes (FUN_143458f20). (a9f8d95 is on HEAD as d400254; phaseE3-stale §3.)
- **2026-10-21 (auditshift, docs/client-to-server-shifts.md Shift-A1..A3):** 0.589 preferred the bar on screen (action bar manager +0x78); 0.695 never sends the active bar (Ui.SetActiveActionBar FUN_1435c8290 sends nothing). Also open: whether live placed the slot when the equip was refused, and whether a default (type 1) slot holding the item counted as "already on the bar". Next: a runtime capture of 0.695 switching bars.
- **Need:** which bar live placed a right-clicked tool on (the client never tells the server the active bar; ours
  starts at bar 0), and what ToolBase "switched build tool to Location (7)" right after an equip means.
- **Try next:** client's active-bar index in the ActionManager data source / Lua; the ToolBase sender after equips.
- **CLOSED 2026-11-05 (client map):** Already closed (2026-10-26, phaseE2-building.md L193): the client never sends
  the active bar; Ui.SetActiveActionBar only stores +0x78. Bar 0 first is the only rule a server can apply. Tool 7 =
  ToolLocation reset (FUN_143458f20); fix a9f8d95 / d400254.

### L194. Weapon channel limits, charged follow-ups, Recon volley numbers (weaponinput 2026-10-18)
- **CLOSED 2026-10-26 (pe2-combat, best evidence; de3e79e):** channel holds / ticks, charged follow-ups and the Recon volley's numbers are server-only (AbilityEx empty, no weapon cast captured; texts / wiki / 2016 notes give shapes and costs only) — ours stay, documented. The follow-up clip found: SwordUser AttackIndex 1 = Sword1H_DashAttack_01 (switch 4942) [P], the user's "charge"; both sword Basic Attacks only swing in front, the dash is Overrun's → the sword's basic combo now skips index 1.
- **Need:** live's longest hold / per-hit numbers for the channel attacks (ours: 3-5 hits, the 2 s block), whether a
  charged Basic's follow-up (1045, 1057, 825, 822, 826, 816, 1164) was charged too (inferred from the longer follow-up
  windows only), the Recon volley's reach / arc / shot count / spacing / 6 Energy cost (ours), and which animation index
  the left-click follow-up played (sword index 1 = 316/317 lunges forward — the user saw it as "a charge").
- **Searched:** AbilityEx (empty), AbilityParameterDefinitions, wiki weapon pages, patch notes, the live SendSelf
  loadout (zeros), PacketDumps (no weapon ability-info replies).
- **Try next:** a live 0x27 capture (cast-continue / cast-success timing), 2016 combat videos, the animation network's
  index conditions for the combo step.
- **CLOSED 2026-11-05 (client map):** Closed on 2026-10-26 (best evidence, de3e79e). Channel holds, charged follow-ups
  and the Recon volley's numbers were server-only: AbilityEx is empty and no weapon cast was captured. SwordUser
  AttackIndex 1 = Sword1H_DashAttack_01 [P], and the sword combo now skips it. Our numbers are documented [I].

### L197. Request-variant leftovers (auditcallers 2026-10-21; docs/request-variants.md)
- **CLOSED 2026-10-26 (phaseE2-social):** transfer only from the rank right under the leader (FUN_142ef91f0 checks the next rank is the leader rank), so ours = live [P]; RankSetDescription sends exactly SetDescription's packet and has no caller [P]; contest feedback mail: characters are global (shared lmemu_character) [P]; vendor ListItem = (bag slot, count) per UI/TestMod/TestGrid.lua [P], BySlot has no caller and rows carry no slot (booths decorative since P4378); right-click rows: server-only, kept (best evidence).
- **Need:** the old leader's rank after a leadership transfer [I] (ours: the new leader's former rank); which
  right-click rows live showed per target [I]; Guild.RankSetDescription (FUN_1435b8b10) sends the same packet as
  Guild.SetDescription with nothing naming the rank; LuaClaimVendor.SetItemPriceBySlot "slot" meaning; feedback mail to
  a contest winner on another world (guid looked up in this world's DB only).
- **Try next:** live captures / dev posts for the guild items; a 0.695 window calling RankSetDescription.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 [P]: - Leadership transfer: FUN_142ef91f0 allows it only from
  the rank right under the leader, so ours matches live. - RankSetDescription sends exactly SetDescription's packet
  and has no caller. - Contest mail: characters are global. - Vendor ListItem = (bag slot, count). The right-click
  rows are server-only and kept as they are.

### L198. Allocator slots on many-core PCs beyond DirectThreadCount (castleprefab 2026-10-21)
- **CLOSED 2026-10-26 (pe2-building, phaseE2-building.md L198; docs 8b88c5e):** the two pools size themselves from GetSystemInfo (FUN_142b4e800). An affinity mask or a job object does not change that (measured: 12 under affinity 0x3 and under a 0x3 job). No key or cvar sets it. Only Windows' processor count / groupsize, BIOS SMT / E-cores, or the designed client patch (user decision) help. Pool workers claim at their first job (30/53 measured). Each design preview gets a new thread, joined and released by FUN_143f93c90 when done. MaxVoxelsForPreview is never read in 0.695. Server: the stream hold.
- **Need:** a way (without modifying the client) to keep threads within the 64 allocator slots on 16+ thread CPUs:
  the Resource::Manager Decompression (FUN_143a8d560) and TaskManagerJob (FUN_143a98090) pools start one thread per
  logical processor, uncapped; the design preview thread (FUN_143f99120) starts late and likely gets none. Also open:
  where the finished preview thread is released; whether MaxVoxelsForPreview (default 41,500, FUN_14219be10) is read
  in 0.695; whether every pool thread takes a slot (inferred).
- **Try next:** ClientConfig / UserOptions keys those pool constructors read (thread-count overrides?); launching the
  client with a processor affinity mask from LaunchPad (no game-file change) and measuring slots with re/tools/slots.py.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-26 (phaseE2-building.md L198; docs 8b88c5e): the pools
  take their size from GetSystemInfo FUN_142b4e800 and no key overrides it [P, measured].

### L199. Paste area vs the client's preview (placeoffset 2026-10-21)
- **CLOSED 2026-10-25 (Frida + server log):** Identity: area vs packet = `(1,1,1)` → −1 on each axis. Turned: client
  folds min-corner shift into the packet on flipped axes and skips that +1 there (yaw90: packet−area =
  `(−sizeZ,+1,+1)`; blanket −1 put flipped axis one low vs area/preview). Server: `PasteOriginAdjust = -1` only where
  `shift[i]==0`; `Dot` matches preview `Σ s_j·row_j`. Confirmed in-game 2026-10-25.
- **2026-10-26 (pe2-building, phaseE2-building.md L199):** the cursor's margins and rounding are traced (FUN_1436cd920 + FUN_143c1a8a0: request origin = area corner + 1). The server used the paste matrix column-wise and aligned grid points instead of cubes, so 90° / 270° turns were half-turned and flipped axes one voxel low. It is fixed to the client's own turn (FUN_143c6eb20, a9f8d95), and every turn now lands at one offset from the preview. Left: one unturned in-game paste decides whether that offset is 0 or (1, 1, 1). **Correction (phaseE3-stale §3 / N-S2):** the paste-turn half of a9f8d95 is not on HEAD; the org's #12 (b3fccd0) replaced that paste matrix code. Its cube alignment (FUN_143c6eb20: grid size + 1 − s, cubes size − s) is new lead L219; NL-2 / NL-3 are L206 / L207.
- **Was:** turn-dependent manual nudges; size-margin guess (out — identity `area−copy 0,0,0`).
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-25 with Frida, the server log and an in-game check.
  PasteOriginAdjust = -1 applies only where shift[i] == 0, and turned pastes match the preview. The later notes point
  the remaining cube-alignment question to its own lead, L219 (FUN_143c6eb20), so nothing is left under L199.

### L200. Client calls the server could make for the slot problem (2026-10-21; trace/0695/client-commands-for-slots.md)
- **CLOSED 2026-10-26 (pe2-building, phaseE2-building.md L200; docs 8b88c5e):** claim-wide LOD only widens the finest clipmap ring to the claim (FUN_142ae6c50 → FUN_142b1ced0). Render distance / TerrainQuality don't touch terrain cells: the clipmap radii are a fixed preset (0x14499d2c0) and its setter FUN_142d51820 is unreferenced. UseCachedMeshes has no reader. No CEF / voice thread held a slot (slotmap 10-21). SetMTR(0) frees at most one slot, too few for 16+ threads. No client call is used; the server's part is the stream hold.
- **Known [P]:** no reachable client call resizes the Decompression / TaskManagerJob pools; DirectThreadCount is read
  once at start-up; ~632 of ~694 console variables are developer-only and hidden in retail (FUN_142bfbdc0(1) in
  FUN_142ce9580); no server packet pushes graphics settings. GameSettings.SetMTR(0) stops the render worker thread
  (frees ~1 slot [I], costs FPS, never re-enable with SetMTR(1)).
- **Try next:** slotmap.py before / after SetMTR(0) on a full table; who reads the claim-wide LOD flag; whether render
  distance limits terrain cell loading; whether cached meshes skip contouring; whether CEF / voice threads use the game
  allocator.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 (phaseE2-building.md L200): no reachable client call frees
  allocator slots. Claim-wide LOD only widens the finest clipmap ring. The clipmap radii preset 0x14499d2c0 has a
  setter (FUN_142d51820) that nothing references. UseCachedMeshes has no reader. SetMTR(0) frees at most one slot. The
  server's part is the stream hold.

### L201. The client's ~1.1 s emote blind spot after a held item is removed (EmoteHolster 2026-10-21)
- **PARTLY CLOSED 2026-10-26 (pe2-combat; phaseE3-stale.md §3):** StandPoses (node 10128) runs 15157 Idle_Stand_2 → WeaponSwitchCombo on WeaponEnd (msg 75) with Class / WeaponIdle < 0.5 (0.6 s blend) then 15153 back on WeaponIdle < 0.5 (0.5 s) = 1.1 s, the measured edge [P transitions / durations, decoder re/out/pe2_combat/sm.py]; no emote state is active meanwhile, so the request is lost. Animation time, not frames. Server keeps the fixed 1.5 s lead (setting off by default). Stance-in-window detail → new lead (phaseE2-combat.md N1). Still open: why a stance sent inside the window never shows — new lead L203.
- **Known [P]:** after EquipmentUnsetCharacterEquipmentSlot (handler FUN_142e43550) the client takes a
  RequestAnimationSelection (case 100 → FUN_142dfc010 → FUN_143d95d40 return true) for ~1.1 s but never shows it, a
  stance (Stance_Index, a lasting variable) included; a second selection in that time returns false, is queued
  (FUN_142e977b0) and dropped after ~70 ms of retries. 0.8-1.1 s: not shown; 1.2 s and later: shown (user's PC,
  re/test/emote_trace.js + dev emotelead). The server waits 1.5 s (EmoteHolster.PutAwayLead).
- **Need:** what runs during that second — a Weapon1 → Stand blend in PlayerAnimationNetwork64 (node 10129 switch
  WeaponIdle) or the character's animation set / network being rebuilt for the new attachments — so the wait can be
  tied to the client's own state instead of a fixed time; whether it is frame-rate or PC dependent.
- **Try next:** the transition / blend durations out of node 10129's NodeDef in the .mrn; hook FUN_142e43550's vtable
  +0x498 call and time the network's WeaponIdle control parameter read.
- **CLOSED 2026-11-05 (client map):** The blind spot is answered (phaseE3-stale.md §3) [P]. StandPoses node 10128 runs
  Idle_Stand_2 to WeaponSwitchCombo on WeaponEnd with a 0.6 s blend, then back with a 0.5 s blend: 1.1 s of animation
  time, not frames. During that time no emote state is active, so the request is lost. The remaining question (a
  stance sent inside the window never shows) was split into L203. L201 itself needs nothing more.
- **Server change:** none (the 1.5 s EmoteHolster lead stays; follow L203)

### L202. Claims 0xF9 sub 0xE3 in the dev world's opcode_stats (phaseE2-packets.md)
- **RESOLVED 2026-10-26 (pe2-packets) [P]:** PlayerEnteredClaim 0x63 renumbered by our own gateway translation (ClientWire695, 723cc6c, internal 0x80 | sub) before the 0xE3 handler existed (3211881); raw "F9 00 E3 4A" = claim 74. No 0.695 builder sends 0xE3 (Claims sub is one byte, FUN_142d9e650; all 71 base-0xF9 builders use constant subs). Comment fixed in local/pe2-packets 43987ab.
- **CLOSED 2026-11-05 (client map):** Already resolved [P] (pe2-packets). Our own gateway translation renumbered
  PlayerEnteredClaim 0x63 to 0xE3. No 0.695 builder sends 0xE3: the Claims sub is one byte (FUN_142d9e650) and all 71
  builders use constant subs.

### L204. What watchers' clients show of a builder (phaseE2-combat.md N2, from L192 (h))
- **Need:** whether a remote builder is animated at all on live (State_Building / the build messages 48-58 are never
  sent by name in the client code, and no AnimationSelection row sends them), e.g. from the WorldEditing 0x10C cursor
  stream or VoxelConstruction ResponseObserved handlers.
- **Searched:** AnimationSelection (no build-message rows), the decompile for the message / State_Building names (none).
- **Try next:** the 0.695 handlers of WorldEditing 0x10C and ResponseObserved (do they reach the remote character's
  network, e.g. via a hashed control-parameter set); a two-client look at a builder.
- **CLOSED 2026-11-05 (client map):** [P] Yes: the client animates a remote builder from the WorldEditing 0x10C
  stream. - Spawn: SpawnProxiedCharacter (FUN_142f8a0b0) -> FUN_14346b930 creates a ToolBrushNetworkProxy for the
  character's GUID (FUN_143468610, map +0xe0) and attaches the character's ProxiedCharacterToolBrushObserver
  (FUN_1436e5dd0). - Routing: dispatcher FUN_142d1ccf0 -> FUN_143467570 sends 0x10C subs 1-7 by the builder's GUID to
  that proxy (FUN_143466080; FUN_1436e6160 -> vfunc +0x240). FUN_1436e5710 then forwards the update to the observers.
  - Gate: forwarding only happens while GameSettings +0x153a is set (ini General/DemoModeSelf, default 1). -
  Animation: the observer (FUN_142eae930, vtable slot 142eabe40) sends Morpheme requests 0xeec3a764 / 0x1b6e0069 /
  0xdd436d25, sets param 0x4b7af2cd, and turns the head toward the brush point (FUN_142ec66e0). The same hashes are
  reused in part_0074 ~13265 / ~15160. - Not settled: the hash names (OAAT, CRC32, FNV, djb2 and sdbm all fail against
  the PlayerAnimationNetwork strings). This does not affect the server.
- **Server change:** none: WorldEditing.cs already relays 0x10C subs 0-7 to others in range. Add a comment there:
  watchers' clients turn this stream into the builder's animation (FUN_143467570 -> ToolBrushNetworkProxy ->
  ProxiedCharacterToolBrushObserver FUN_142eae930), so throttling must keep at least the start and end packets.

### L206. The paste cursor's offset +0x2b0 and the request (phaseE2-building.md NL-2, from L199)
- **Need:** whether the cursor voxel P (+0x98 / +0xa0) that FUN_1436cd920 starts from includes the cursor offset
  +0x2b0: the Translate nudges (FUN_1436d11d0) and the one-time drop by the clipboard's lowest solid row
  (FUN_1436d0a00, from FUN_143b92dc0 → clipboard +0x120). If it doesn't, a copy with empty bottom rows (or a nudged
  paste) lands above or beside its preview by that many voxels.
- **Searched:** FUN_1436d0a00, FUN_1436d11d0, FUN_1436d0580, the cursor functions 0x1436c0000-0x1436dffff for writes
  of +0x98 / +0xa0 (only FUN_1436d6f50 and two resets; the per-frame raycast that sets P is in a base cursor class not
  found yet).
- **Try next:** the base class of VoxelPasteCursor (RTTI) and its vtable +0x120 / +0x2b8 functions, or the same
  in-game paste as L199 with a copy whose bottom row is empty.
- **CLOSED 2026-11-05 (client map):** Yes, P includes the offset [P]. FUN_1436d0580 resets P (+0x98/+0xa0/+0xa8) from
  the base voxel (+0x80/+0x88/+0x90). It then adds (int) of the cursor offset floats +0x2b0/+0x2b4/+0x2b8 when they
  are non-zero, and carries the tile/cell with FUN_142a75720. The preview FUN_1436cc520 and the commit FUN_1436d00b0
  both read +0x98/+0xa0/+0xa8 before calling FUN_1436cd920. So the Translate nudges (FUN_1436d11d0) and the drop by
  the clipboard's lowest row (offset y = -height, FUN_1436d1f60 / FUN_1436d0a00) are already in the destination the
  request carries. The preview and the request use the same point, so a paste cannot land offset from its preview by
  this route.
- **Server change:** none: the server must use the request's destination origin as sent and never add the clipboard's
  empty bottom rows or a nudge again; worth one check that Building.PasteBase does not re-apply a lowest-solid-row
  drop.

### L210. Live's slate slab, seen (L180 template and height) (phaseE2-social.md N3)
- **SEEN 2026-10-31 (pioneer-slab-live.md):** four 2016 videos and wiki Pioneer-castle.jpg: a full square over the whole site, about 1-2 m proud, ground cut / filled to it, Starting Location 3 m in at the north-west corner. Built 2026-11-01 (PioneerSlab "site"); the rest is L260.
- **Need:** which slab (3x3 plus vs 1x1) and its height on a 2016 Pioneer site.
- **Searched:** as L180; Wayback blocked this session.
- **Try next:** the wiki image Landmark-pioneer-landscape.jpg and Verlin EQL's Pioneer video (youtube Lj7o-3o93Kg),
  2016 Pioneer screenshots on the archived forums.
- **CLOSED 2026-11-05 (client map):** SEEN 2026-10-31 (pioneer-slab-live.md) from four 2016 videos and the wiki
  Pioneer-castle.jpg. The slab is a full square over the whole site, about 1-2 m proud, ground cut/filled to it, with
  the Starting Location 3 m in at the NW corner. Built 2026-11-01 (PioneerSlab 'site'). The rest is tracked as L260.
  The client map adds nothing; the slab is server-stamped terrain.

### L212. trace/families_695 cite 0.589 case-function addresses (phaseE2-rebase.md L-R1)
- **CLOSED 2026-10-26 (E3 housekeeping; phaseE3-stale.md F2):** the case-function lines were regenerated with 0.695 addresses at 07:52 (trace.py, NL1 parts 1-3); the rest is done: the orphan 0.589-numbered trace/families_695/0084_GuildDisband.md is deleted, the 34 "resolved by hand" lines now give each 0.589 address its 0.695 partner (trace.py maps re/out/manual_opcodes.tsv through functions.tsv in 0.695 mode), and the header names re/out/coverage_695.md.
- **Need:** trace/families_695/*.md (generated 2026-10-26 "from 0.695") list dispatcher case functions with 0.589
  addresses (e.g. 0026_PlayerUpdate.md PlayCompositeEffect: FUN_142bce750 FUN_142bb2f10 FUN_142be4330 — 0.589;
  0.695 partners FUN_142c4c780 …). Readers following them land in the wrong build.
- **Searched:** trace/families_695/0026_PlayerUpdate.md by hand; not in this task's file set.
- **Try next:** add `trace/families_695` to `FILES` in re/tools/rebase695.py and re-run; or regenerate the family
  files with the 0.695 addresses (the address map has every pair).
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 (phaseE3-stale.md F2): trace/families_695 was regenerated with
  0.695 case-function addresses. The orphan 0084 file is deleted, the hand-resolved lines carry 0.695 partners, and
  the header names coverage_695.md.

### L213. coverage-695.md "Emulator" column is stale for built packets (phaseE2-rebase.md L-R2)
- **CLOSED 2026-10-26 (E3 housekeeping; phaseE3-stale.md F1):** §10's Emulator column re-checked against HEAD 8219f7c (175 rows to handled / sent, the four heuristic false hits left alone), column header, §1 counts and §5 (now historical) updated; see the note under coverage-695.md's title.
- **Need:** rows still say "not sent / not handled" for packets the server now handles: 0x26/0x1B CustomizationChange
  (Barbershop.cs), 0x2D/0x1E ShowActivationFailure (ItemUses.cs), 0xF0/0x1D-0x1F (DesignMaterials.cs), 0xF9/0x63
  PlayerEnteredClaim (Claims.cs), 0x10C/8 PlayEffect (StoryTools.cs, VoxelDestruction.cs).
- **Searched:** the rows above while checking the server for each verdict.
- **Try next:** re-run the generator of coverage-695.md (re/tools/coverage.py with the 0.695 inputs) against the
  current client-0.695 head.
- **CLOSED 2026-11-05 (client map):** Closed 2026-10-26 (phaseE3-stale.md F1). The Emulator column of coverage-695.md
  §10 was re-checked against HEAD 8219f7c: 175 rows changed to handled / sent. This was a housekeeping item, not a
  client question.

### L215. VoxelVision "all cells for claim" request 0xF0/0x12 is not answered (phaseE2-families.md NL2)
- **CLOSED 2026-10-26 (8219f7c):** answered: 0xF0/0x12 GetInstanceDetailsRequest → 0x13 EnvironmentInstanceDetailsResponse (Game/TemplateInstances.cs:126-218; Templates.cs:872), and Voxel Vision shows placed Player Studio designs in the client's terrain (VoxelTemplateLookup after layer 1's block data); wire checked in phaseE3-wire-b.md §2.
- **Need:** what the server must send for TemplatePacketClientGetInstanceDetailsRequest (0xF0/0x12, Lua
  VoxelOwnership.RequestAllCellsForClaim FUN_1435ff2e0 → builder FUN_1431138e0, used by VoxelVisionWidget). The client
  reads the reply TemplatePacketEnvironmentInstanceDetailsResponse 0xF0/0x13 in FUN_14310bbf0 case 0x11 (reader
  FUN_143105fe0: u16, u8, u64, then FUN_1430ff920 + TemplateBasicData FUN_1430ff530 (0.695 shape, §B4), cells
  FUN_143101860, a PropData list FUN_142fa7fb0) and hands it to FUN_14310b940. The server has no case for sub 0x12
  (Game/Templates.cs:850-871 handles 1, 4, 6, 0xA, 0x1B, 0x1D, 0x1F) and never sends 0x13; the gap is the same in
  0.589 (not a 0.695 change) and trace/UI-AUDIT.md lists the call as "handled" from the stale catalogue status.
- **Searched:** re/out/pe2_families/families_695/00F0_Template.md, coverage-695.md:2164-2165, luabind_695.tsv,
  LandmarkEmu (grep RequestAllCellsForClaim / InstanceDetails / sub 0x12 in Game/Templates.cs, Network/Handlers),
  0.695 hudstate.lua:4196-4202 / events.lua:672 (how VoxelVision opens), trace/UI-AUDIT.md §VoxelVisionWidget,
  OPEN-LEADS.md / TASKS.md (no entry).
- **Try next:** trace FUN_14310b940 (what it fills: VoxelOwnership data sources / Lua events) and the cell reader
  FUN_143101860; then answer 0x12 with the claim's template-instance cells in the 0.695 body (Templates.cs WriteBasicData
  :612 already writes TemplateBasicData in the 0.695 shape). Check whether VoxelVision is reachable in retail (how
  GameEvents.OnOpenVoxelVision is raised).
- **CLOSED 2026-11-05 (client map):** Already closed (8219f7c). The server answers 0xF0/0x12 with 0x13
  EnvironmentInstanceDetailsResponse (Game/TemplateInstances.cs:126-218), and the wire format was checked in
  phaseE3-wire-b.md §2.

### L216. Observer camera bounds (phaseE3-ui.md U-1)
- **Need:** whether ControllerInstancedGameObserver clamps the free-fly camera (to the site or a radius), to know if
  PropStreamRange around the frozen avatar can ever be too small.
- **Searched:** activate / deactivate FUN_143062060 / FUN_143062170 and the action registration (part_0082
  37660-40100).
- **Try next:** the update function FUN_1430618d0 (reads camera +0x90, speed +0xb0) for a clamp against a claim box
  (FUN_142d99550) or distance.
- **CLOSED 2026-11-05 (client map):** Yes, it clamps [P], in FUN_1430618d0. Each step it first does a collision sweep
  from the old to the new camera position (FUN_142b7e470, mask 7) and reverts on a hit. It then asks the ClaimsManager
  octree (client+0x314f0 +0x96fc8, FUN_142dbbf20) for the claim at the camera. If that claim's +0x140 matches the
  current game guid (FUN_1434e6fc0), the position is saved as last-good (+0x110). Otherwise it takes the claim at the
  last-good position and clamps x, y and z into that claim's AABB (+0x3a8..+0x3bc) shrunk by DAT_14522f690 = 5.0 on
  every side. So the camera never leaves the hosting claim's box (minus 5 m). There is no clamp only if the camera has
  never been inside the game claim.
- **Server change:** Make sure the observer's prop and entity stream range covers the whole hosting claim box. Measure
  it from the frozen avatar (or from the claim centre) to the farthest claim corner, so that it is not limited to the
  normal PropStreamRange around the avatar. Nothing outside the claim box minus 5 m is ever viewed.

### L217. TeamMembers for observers (phaseE3-ui.md U-2)
- **Need:** whether live sent InstancedGame TeamMembers (sub 0x15) to observers, so their client colours / names
  players by team.
- **Searched:** SendTeamMembers (players only); client users of the map FUN_142ea9630 / FUN_142ea8f90 / FUN_1434e7280.
- **Try next:** the nameplate colour path for a non-member viewer (FUN_1434e7280 callers) and whether the observer
  HUD's status-change feed (widget 56) reads the team map.
- **CLOSED 2026-11-05 (client map):** [P] Live must have sent TeamMembers to observers, or the observer camera could
  not cycle players. - TeamMembers handler FUN_1434e97c0 (dispatch FUN_1434ee920 case 0x13 -> sub 0x15) refills the
  manager's team map +0x2b8 / count +0x2c0 for any receiver. - The GameObserver action 'CycleFocusedPlayer'
  (FUN_143062250) calls FUN_143061b50. That function walks only this map (entries with team != -1) to pick the next
  player to track. With an empty map it falls back to the invalid guid, so the observer camera has no one to track. -
  The same map gives chat name colours (FUN_1434e7280 via FUN_14336cef0), team colours / names (FUN_1434e7380,
  FUN_143604330) and ally / enemy checks (FUN_1434e74f0 <- FUN_142ea8f90 / FUN_142ea9630). - Caveat: if the receiver's
  own guid is in the list with a team, the handler resets +0x40, so the observer must not be listed as a member.
- **Server change:** InstancedGames.SendTeamMembers: also send the packet to game.Observers. Send it once to an
  observer when they start observing, and again whenever the roster changes. Never list the observer themself.

### L219. Does the org's paste fix (#12, b3fccd0) cover a9f8d95's cube alignment? (phaseE3-stale.md N-S2)
- **Need:** check whether HEAD's Building.PasteBase puts the turned *cubes* on the origin, as the client's
  FUN_143c6eb20 does (grid size+1-s, cubes size-s). If it aligns the grid points instead, flipped axes would sit one
  voxel low, as a9f8d95 described.
- **Searched:** git log / show of a9f8d95, d400254 and b3fccd0; the test `Paste_TurnedLikeThePreview` is not on HEAD.
- **Try next:** port a9f8d95's 48-turn test onto HEAD and run it (no code change), then the in-game check of NL-3.
- **CLOSED 2026-11-05 (client map):** HEAD covers it (code reading; I did not run the test). BuildingClipboard.cs
  ~521-533: the paste shift is shift[i] = -Σ min(0, m·size). TurnedVoxels then puts clipboard cube s at base +
  Dot(m,s), which gives size − s on a flipped axis. That is the client's cube rule in FUN_143c6eb20
  (phaseE2-building.md:193) [P]. The vertices move with their cube (vertex key gx − flip) rather than with the grid
  point. Test Paste_Turned_SurfaceTurnsWithIt (BuildPlacementTests.cs:457) asserts 0 misplaced voxels and vertices
  under 0.03 voxels off for yaw90, yaw180 and mirror. Its own comment says the old one-voxel-off-on-flipped-axes error
  was fixed 2026-10-21. a9f8d95's 48-turn test is not on HEAD;
  SelectionOffsetTests.OnGridPaste_PropFollowsItsVoxel_ForEveryTurn walks all 48 turns, but for a one-voxel copy.
  Still open, as its own leads: the absolute preview offset 0 vs (1,1,1) (PasteOriginAdjust = −1) needs the in-game
  check L206 / L207.
- **Server change:** none (optional: port a9f8d95's 48-turn multi-voxel test as a regression test)

### L220. Guild rank-change message variant (phaseE3-wire-b.md NL-E3b-1)
- **Need:** what +0x81 (and +0x80, +0x84, string +0x68) of GuildChangeMemberRankPacket mean, so the promote / demote
  line reads right after F1's fix.
- **Searched:** FUN_142ef15e0 (+0x81 selects placeholder 0xd/0xe or 0xb/0xc), FUN_142ef91f0 (client sends 0, 0,
  DAT_14544268c).
- **Try next:** read PTR_s_Placeholder_14520f1e0 entries 0xb-0xe and the CodeStringMappings they name; DAT_14544268c's
  initializer.
- **CLOSED 2026-11-05 (client map):** [P] The S->C handler FUN_142ef15e0 picks one of four messages from
  PTR_s_Placeholder_14520f1e0 (read from the exe): 0xb Guild.Promoted, 0xc Guild.Demoted, 0xd PromotedNoSource, 0xe
  DemotedNoSource. It uses 0xe/0xc when +0x81 = 0 and 0xd/0xb when +0x81 = 1, so +0x81 = promoted. The Source variant
  is used when the guid at +0x40 is found in the roster; that member's name becomes [SourceName]. [TargetName] =
  roster name of the guid at +0x20. [Rank] = the string at +0x48. Rank id +0x60 goes to member +0x48. Texts: 563440
  'promoted to [Rank] by [SourceName]', 563441 'rank changed to [Rank] by [SourceName]'. The handler never reads +0x28
  (member name), +0x68, +0x80 or +0x84. In the C->S copy (FUN_142ef91f0) +0x48 = target rank's name, +0x68 = reason,
  +0x84 = DAT_14544268c.
- **Server change:** Fix GuildChangeMemberRank 0x83/0x0A S->C in Game/Guilds.cs BuildChangeRank (and its call site)
  and in SocialServer/GuildService.cs: - The second string (+0x48) must be the new rank's name, not the changer's
  name. Today the client shows the changer's name as [Rank]. - +0x81 must be true when the new rank is higher. Today
  it is always false, so every promotion reads as 'rank has been changed to'. - Keep the changer guid at +0x40 (0
  gives the NoSource variant) and the rank id at +0x60. - +0x28, +0x68, +0x80 and +0x84 are unread; keep them as now.

### L221. Virtual calls below the roots are not walked (phaseE3-deep.md L-D1)
- **CLOSED 2026-10-26 (phaseE4-vtables.md):** walked: every vtable slot list read from the exe, manager globals typed, ~8,000 virtual call sites resolved, plus an upper-bound walk from every game-side vtable slot (1,271 changed functions, all read). No MISMATCH or GAP; re/tools/rtti.py no longer stops at 64 slots (rtti.tsv / rtti_695.tsv rebuilt, up to 241). Method limits are L234-L236.
- **Need:** the walk follows direct FUN_ references only; manager methods called through a vtable
  (`(**(code **)(*plVar + 0x48))(…)`) from a packet handler, and everything below them, are not reached.
- **Searched:** index.pkl callees (direct references only); re/out/rtti_695.tsv has every 0.695 vtable with its slot
  list, but the object class at a call site is not known statically.
- **Try next:** resolve calls on singleton managers: find the store of `Class::vftable` into the object a `DAT_`
  global points to (constructor + registration), map `DAT_x → class`, then `vtable slot = offset / 8` from
  rtti_695.tsv; re-run walk.py with those edges added and diff the new uncited nodes the same way.
- **CLOSED 2026-11-05 (client map):** Already closed (2026-10-26, phaseE4-vtables.md): the vtable slots are walked,
  about 8,000 virtual call sites resolved, and no MISMATCH or GAP was found. What remains is L234.

### L222. Constants held in data, not code (phaseE3-deep.md L-D2)
- **CLOSED 2026-10-26 (phaseE4-constants.md F1):** 14,444 initialised and 4,435 start-up-set data constants of all 233,295 function pairs read from both exes: no tuning value changed between 0.589 and 0.695, and every client value the server hard-codes matches 0.695 (F2). Data read only by 0.695-new functions is L238.
- **Need:** a tuning value read from .rdata (float limits such as distances / speeds, e.g. the vehicle and placement
  functions above whose only change is the DAT address) can change between builds without any code change; the
  decompile comparison sees only the address.
- **Searched:** the "moved float constant" functions in §2 (vehicles, FUN_142fbd5f0's 0x3f800000 literal is code).
- **Try next:** read the 4-16 bytes at each paired DAT address from both executables (read-only, e.g. with
  re/tools or pefile on copies) for the functions reached in this walk and list the values that differ.
- **CLOSED 2026-11-05 (client map):** Already CLOSED 2026-10-26 (phaseE4-constants.md F1/F2): no tuning value changed
  between 0.589 and 0.695. Data read only by functions new in 0.695 is tracked as L238.

### L224. The Feb 2017 build's Locale file (phaseE3-text.md E3-T2, F3)
- **Need:** whether the final en_us_data.dat (CRC 10E110DF, docs/launchpad.md:108) restored 562150 / 564968 in full.
- **Searched:** <0.699 copy> holds only UI\, no Locale.
- **Try next:** a genuine final-build copy when one turns up; diff its text table with textdiff.py.
- **CLOSED 2026-11-05 (client map):** Answered from a genuine final-build file found on disk [P].
  A deleted en_us_data.dat in the Recycle Bin has CRC32 10E110DF and 1,394,363 bytes, matching
  docs/launchpad.md:108. It sits in the Recycle Bin and is worth restoring to an archive folder; this agent did not
  touch it. Line diff against the 0.695 file (FFF22327, 26,805 lines each): exactly one string changed. Hash
  1254428168 went from "Because we love you and are making things work better!" to the farewell "Thank you for helping
  make Landmark a world and community unlike any other...". 562150 and 564968 are still cut at 255 characters in the
  final build: "...and you will find thes" and "...will remain in the" are both present, and "Each additional day you
  log in" appears nowhere. So live never restored the letters. The server's SiteUpkeep.Completed repair with the 0.589
  tails stays correct (UpkeepLetterRuleTests).
- **Server change:** none. Optional: say in SiteUpkeep's comment that the Feb 2017 Locale (10E110DF) also keeps the
  cut bodies. The final build's only text change is hash 1254428168 (farewell line); textdiff.py can confirm which
  text id that is, if it matters for the February opt-in.

### L225. What the time panel shows a Let's Decorate! builder (phaseE3-text.md E3-T3, F1)
- **Need:** whether the 0.695 TimePanel greys out for builders without 0x10, or whether its Lua call simply does
  nothing.
- **Searched:** TimePanel.as (calls only) and FUN_142dd15d0.
- **Try next:** the BuildModeTimeWidget data source (GetData "SceneTime" provider) for an "enabled" field; the in-game
  check under F1.
- **CLOSED 2026-11-05 (client map):** [P] The TimePanel never greys out. TimePanel.as (re/as3_695) sets only the
  speed-slider enable from the dropdowns and the character checkbox from the camera data; no permission is read. The
  time data source FUN_1431daf10 publishes only EarthTime / SceneTime / IslandTime / ServerTime, with no 'enabled'
  field. The Lua call FUN_142dd15d0 (Claims.SetClaimTimeHour) checks permission 0x10 (FUN_142d98cc0) only for the
  claim found in the manager's +0x378 map. A builder without 0x10 gets no local change, no packet and no message. A
  claim found in the second map (+0x3a0) is changed and sent (ClaimsPacketSetClaimTime 0xF9/0x40) without that check.
  The server already refuses with Claim.SetTime.Error and sends the time back (Claims.MaySetTime / SetTime).
- **Server change:** none (Claims.SetTime's refusal already covers the +0x3a0 path)

### L230. Did the build mode tool ever cast ability 186? (phaseE4-logic.md L-E4-3, F9)
- **Need:** MiscHandler writes the travel cooldown into 186's caster info, and 186 is also the build-mode tool's default ability. If the build tool casts it, a non-zero TravelCooldownSeconds would put that tool on cooldown.
- **Try next:** a capture of the build tool's casts; or give the caster info a cooldown only in the travel context.
- **CLOSED 2026-11-05 (client map):** [P] The 'asked every second' comes from the Travel menu, not the build tool.
  FUN_143171990 is called every frame from BaseClient::ProcessGame (FUN_142d17e30 → FUN_143171930) and, at most once
  per 1000 ms, refreshes each travel row's AbilityId / CanCast / Cooldown. CanCast is FUN_142e0f080, a pure check that
  only asks for missing caster info (FUN_142e234c0, 0x27/2) and never casts. All casts go through FUN_142e0f810
  ('Attempt cast of ability %d'), reached only from hotbar slots, queued or targeted actions (FUN_1434544e0 /
  143454ea0 / 14345ac30 / 14345b220) and Travel Lua. The server never puts 186 on an action slot (only
  Abilities.TravelAbilities). So the build tool never casts 186, and TravelCooldownSeconds cannot reach it.
- **Server change:** Fix the comment in MiscHandler.cs:502: 186 is asked for by the Travel menu's once-a-second
  CanCast refresh, not the build-mode tool. No logic change.

### L231. Did the client adopt a manifest note's version as its base for a cell it edits? (phaseE4-logic.md L-E4-2)
- **Need:** whether the 0.695 client takes a ModifiedCellManifestUpdate version as its new BaseVersion for a cell it is editing. Decides whether the NewVersion-0 fix (local/e4-version-fix f6bfd10, AcceptsBaseZero) is needed beyond the first click.
- **Try next:** in game: Add-tool clicks in one cell with the server's debug log on (BaseVersion of each click).
- **CLOSED 2026-11-05 (client map):** [P] The client never takes a manifest note's version as its BaseVersion
  directly. Base is the held CellBlocks +0x14 version (FUN_143161ab0 / FUN_143161b30; voxdel-b-client-resync.md §2). A
  ModifiedCellManifestUpdate (FUN_143146ad0 → FUN_144016790 / FUN_144020970) only rewrites the manifest entry and
  queues a re-request. Request builder FUN_14401a660 skips cells with a pending edit (+0x510) or not in view, and
  clears the queue. The held version changes only when the cell body arrives (CellsUpdate). Order matters:
  HandleCellUpdateResponse FUN_144016840 with ok overwrites the manifest with the client's own +0x14 version.
  Building.cs:858-870 sends the ok responses first, then the note. So the note after an edit gives a re-fetch, and the
  next base becomes the server's version, but only if no new edit is pending in that cell by then. A rapid second
  click in the same cell still carries the old base (0 when no CellBlocks was held).
- **Server change:** Keep AcceptsBaseZero / last-editor tolerance for clicks made before the re-fetched body arrives;
  no further change. Runtime confirmation optional (two quick Add clicks in one new cell, Debug log).

### L234. Secondary vtables Ghidra names after the class (phaseE4-vtables.md L-V1)
- **Need:** exact vtable addresses for `*V = X::vftable` stores in multiply-inherited classes; exact call chains may point at the wrong one (the upper-bound result is not affected).
- **CLOSED 2026-11-05 (client map):** [P] Each vtable's RTTI Complete Object Locator offset equals the field offset
  its constructor stores it at, so the exact vtable can be picked per store. Proof on the lead's own example,
  PhysicsEnginePhysX ctor FUN_142b9e820. Its 9 '= PhysicsEnginePhysX::vftable' stores are at qword index 0, 0xb (via
  puVar15), 10, 0xc, 0xd, 0xe (via plVar13), 0x11e, 0x11f and 0x120, i.e. byte offsets 0, 88, 80, 96, 104, 112, 2288,
  2296, 2304. These are exactly the 9 COL offsets in re/out/rtti_695.tsv (144690e80 / 1446910a0 / 1446910c0 /
  144691220 / 144691248 / 144691268 / 1446912d8 / 1446912e8 / 144691300). So DAT_14541d3f8 = this + 0x70 is vtable
  144691268 (PhysicsCommandFactory interface). Rule: for a store at (this + k) in a class's own ctor or dtor, use the
  vtable of that class whose COL offset is k. Inside an inlined base ctor, add the sub-object pointer's offset. No
  disassembly is needed.
- **Server change:** none (tooling only: infer.py / resolve.py should map each store offset to the vtable with the
  matching COL offset instead of the primary one)

### L237. Which global is the TintDefinitionManager? (phaseE4-constants.md E4-C1)
- **Need:** ArtTints.cs names DAT_145431310 (0.589 DAT_145351d90) and ArtData.cs DAT_1454313b8 for the manager whose lists the ArtData 0x116 handler replaces; one is wrong.
- **Try next:** disassemble the call into FUN_143cd0780 inside FUN_142d08480 and see which global is passed (Ghidra lost the argument).
- **CLOSED 2026-11-05 (client map):** From the disassembly of FUN_142d08480 [P]: 'mov rcx,[rcx+0x341b8]; call
  0x143cd0780'. The manager passed is client +0x341b8. FUN_142cacd40 stores that same object in DAT_145431310, and its
  constructor FUN_143ccb2d0 sets TintDefinitionManager::vftable. DAT_1454313b8 is a different object: the same
  initialiser stores ActorDecalEmitterDefinitionManager in it (client +0x340b8), and it is used by the effect and
  decal code (FUN_14303abe0, FUN_143d568b0). So ArtTints.cs and Unlockers.cs (DAT_145431310) are right, and
  ArtData.cs:14 (DAT_1454313b8) is wrong.
- **Server change:** Comment only: in LandmarkEmulator.AuthServer/Network/Message/Model/TunnelData/ArtData.cs:14,
  replace 'TintDefinitionManager (DAT_1454313b8)' with 'TintDefinitionManager (DAT_145431310 = client +0x341b8)'.
  Optionally label ArtTints.cs:12's DAT_145351d90 as 0.589.

### L240. The friend-group store (phaseE4-seen.md NL2, F7)
- **Need:** the exact FriendExtraInfoEntry wire and whether FriendData +0x108 is a group name; no shipped UI creates friend groups, so nothing is lost today.
- **CLOSED 2026-11-05 (client map):** FriendUpdateExtraInfos 0x4D/0xB wire [P]: the sender FUN_1435489b0 fills a
  HashListMap<IString, FriendExtraInfoEntry>. Each entry = {StringFixed<64> friend guid as "%llu", StringFixed<64>
  group string taken from the friend node +0x140}. The writer FUN_14353ca10 puts u32 count, then per entry three
  strings: map key (guid), entry guid, entry group. It follows the BaseFriendPacket header u16 0x4D, u8 sub 0x0B
  (FUN_14353b990) and is sent through the gateway tunnel (FUN_14353d0a0). The group string is a tab-separated nested
  path, not a flat name: FUN_1435410d0 builds "%s\t%s\t%.3d" (parent path, name, 3-digit order), and FUN_143544e00
  splits it on char 9 (FUN_142b502e0), creating nested FriendNodeGroups. FriendData +0x108 (FriendList reader
  FUN_14353bd30) is read back as that same path.
- **Server change:** Optional, live behaviour: parse 0x4D/0xB as u32 n × {str key, str guid, str groupPath}, store
  (owner, friend guid) → groupPath, and echo it as FriendData's trailing string in FriendList. Also fix the comment in
  InteractionHandler.cs:236, which calls 0x0B a "window-settings report"; it is the friend-group store. No shipped UI
  creates groups, so the priority is low.

### L243. Adventurer's Pick / Axe Harvesting Speed 60 on live, 50 here (healthbar-d-sources.md §3)
- **Found [P]:** SendSelf.bin (live 2017-02-20) gives both stat 13 = 60 (0x42700000); Abilities.toolStats, DefaultTool,
  ToolDisplayStats and docs/unknowns.md use 50. Not changed yet: the other tools' speeds were set relative to 50 (Hewer's 55 ...),
  so the whole table needs re-basing together. **Try next:** decide the re-basing (× 1.2) and change it in one commit.
- **CLOSED 2026-11-05 (client map):** Both halves are now known [P]: - Live value: SendSelf.bin (live, 2017-02-20)
  gives stat 13 = 60 on the Adventurer's Pick and Axe. - Client use: FUN_142e15ef0 computes a harvest ability's cast
  time (ability +0x68 set) as 50.0 / max(stat 13, 1.0) + ability +0x148. Constants were read from the 0.695 exe:
  DAT_1446ca1a0 = 50.0, DAT_144c410f0 = 1.0. So the client paces held swings from the stat the server sends. With 60
  the base swing is 0.833 s plus the ability's base time; with our 50 it is 1.0 s. That means the Adventurer's tools
  swing 20 % slower on our server than on live. What is left is our own re-basing decision, not missing data.
- **Server change:** Set Adventurer's Pick and Axe Harvesting Speed (stat 13) to 60 in Abilities.toolStats,
  DefaultTool and ToolDisplayStats, plus the item records. Re-base every other tool's speed by ×1.2 in the same commit
  (Hewer's 55 → 66, ...). Update docs/unknowns.md:117/:142.

### L246. Felling-hit rewards per swing under tree health (healthbar fix review 2026-10-31)
- **Need:** Tree Sap (15 %), RollDrops finds and the Hotfoot / Velocitizer speed burst come only with the felling hit
  (Gathering.Chop); with trees now taking 10-29 swings instead of 5 / 8 they are 2-4 × rarer per swing. design/game-rules.md
  says live rolled discovery on every swing. **Try next:** decide per reward (every swing at a scaled chance, or per tree).
- **CLOSED 2026-11-05 (client map):** Decided and built; the client has no say, because rewards are server-side.
  Gathering.Chop (Gathering.cs ~340-348) rolls finds and Tree Sap with a per-swing chance scaled by damage /
  RewardPace under the health model, matching design/game-rules.md:20-21 (Discovery rolled on every swing on trees).
  The speed burst (AfterUse) fires only on the felling hit, which matches the wiki: Hotfoot Axe 'grants a brief run
  speed boost after a tree is felled' (design/wiki/pages/Hotfoot Axe.wiki) [P wiki]. Charmed Axe luck applies 'while
  you chop down trees' (Charmed Axe.wiki), so per swing fits. Wood and Tree Fiber are already given on every swing.
- **Server change:** none (built as described; the code comment already cites L246)

### L251. AddTemporaryBlockRequest 0xF4 sub 0 unanswered (voxdel-a)
- **Need:** what the Stamp / FillStamp cursor's AddTemporaryBlockRequest (FUN_14315fbc0) is for and whether the client
  expects a reply. It changes nothing locally, so it is not part of the selection-delete bug.
- **CLOSED 2026-11-05 (client map):** [P] AddTemporaryBlockRequest belongs to an unshipped temporary-editing mode. It
  is sent only from VoxelStampCursor commit FUN_14378fb20 (tool modes 4 / 0xB, the Stamp / FillStamp paths), when the
  normal permission check (vtable +0x270) fails and slot 79 (FUN_14378cf50) passes. Slot 79 passes only if the console
  bool "enable_temporary_editing" (DAT_14548ef68, registered in FUN_142799280; dev-only and default off [I]) is on,
  the template type (FUN_1436afc30) is 3, the cursor touches no claim, and the player owns no claim. There is no local
  edit. Dispatcher FUN_143162830 has no reply case for sub 0, only 6 / 7 / 8 / 9 / 0xA / 0xB / 0x16 / 0x17 / 0x1B. A
  Response sub 7 with request sub 0 would only show a message on a non-zero code. The Env monitor's job type "Cell
  Temporary Modifications" (FUN_143c74ef0) is the server half. Retail clients never send it.
- **Server change:** none (leaving it unanswered is correct; optionally log it at Debug instead of as Unanswered)

### L254. Station window: sub 7's station guid and the craft UI's PointOfNeed request (craft-a-client.md)
- **Need:** RecipeBase sub 7 carries a station guid the client uses for its own distance close (radius = the entity's
  interaction range × 1.3); the server sends 0 (its own close runs instead). The client also sends InGamePurchase 0x47
  PointOfNeedRequest on every recipe selection, which nothing answers (PointOfNeedInfoResponse 0x4C).
- **Try next:** the watch's reference point (pivot or bounds) before sending the guid; trace PointOfNeedInfoResponse.
- **CLOSED 2026-11-05 (client map):** PointOfNeedInfoResponse 0x45/0x4c [P]: - Reader FUN_14322e710 reads {u32 type,
  string, u32, u32, u32 bundleId}. - Handler FUN_143255360 acts only when type == 2. If bundleId != 0, it builds
  MarketplaceUrl + MarketplaceSearchUrl with %BUNDLEID% replaced. Either way it puts the URL (empty when bundleId is
  0) into GameData.Crafting.PoNUrl (FUN_142f39860 -> FUN_14360e850). - CraftingView.as:412 shows the PoN 'buy on
  Marketplace' button only when Url is not empty. - The request on recipe select (FUN_142f3c830 -> FUN_14326b360) is
  type 2 {recipe id, recipe record +0xc}. - So leaving it unanswered is correct: the button stays hidden. A reply
  would only make sense with a marketplace bundle. Sub 7 station guid [P]: - FUN_142f3e640 registers a
  DistanceCheckerManager check (type 1) on the guid. Radius = the entity's FUN_142ea0960 range, or the global
  +0x326d0, times 1.3. - GiveTime FUN_143b7c8d0 compares the 3D squared distance between the local player's position
  (ClientDistanceCheckerManager slot 1, FUN_142dd6360) and the entity's position (slot 0, FUN_142dd63b0). Both come
  from entity vtable +0x40, the pivot, not the AABB. - If the entity lookup FUN_142cd1cb0 fails, the check counts as
  'gone' and the callback closes the window.
- **Server change:** Optional: send the station's entity guid in RecipeBase sub 7 only when that station exists as a
  client-spawned entity (otherwise the client closes the window at once). The client then closes by pivot distance >
  range x 1.3. Keep PointOfNeed 0x47 type 2 unanswered, or answer {type 2, '', 0, 0, bundle 0}, which also hides the
  button.

- **ROOT CAUSE FOUND 2026-10-16 (Frida, test copy; re/test/teleport_trace.js + .py):** a Stalker probe of the frozen main
  thread shows it spinning in FUN_1440cd6d0 = QuerySimpleVisibility (its profiler scope; DeepVisibility\VisibilityObject.cpp;
  0.589 FUN_144009a40), walking a visibility-cell object list that has become a cycle (next = plVar3[2]). Reproducible:
  plain TeleportToLocation hops of 3 / 10 m never break it; after a hop of 25 m or more, the next hop back freezes the
  client (3 of 3 runs; a 4th run with the +0x41 wait-screen byte froze on hop 1 inside the forced engine re-centre). So a
  plain teleport that crosses a visibility cell leaves the player's visibility object linked in the old cell's list too;
  the loop shows when that cell is drawn again. A re-zone is safe because it rebuilds the scene. Not fixable from the
  server; only moves inside one visibility cell (cell size: next to find in VisibilityObject.cpp) could skip the
  loading screen. Kept: ShortTeleportDistance default 0. Other route: make re-zones faster (WIRE-TIMING logs).
- **Re-zone time measured (2026-10-16, 700 m same-landscape re-zone):** the client logs "World Ready" and sends
  ClientIsReady 1 s in (FUN_142d58210), but sends nothing for the next 7 s (no keep-alives): its main thread is busy
  rebuilding the scene, and 23 queued packets arrive together; the server answers ClientIsReady within ms. So the
  re-zone's screen time is client work; the server cannot shorten it much.

### L9. The 13 extra bytes in the 0.695 LoginRequest
- **CLOSED 2026-10-17 (pass 2, FOUND):** The client's own packet printer FUN_143a57510 names all six strings: Session, Fingerprint, Locale, ThirdPartyAuthTicket, ThirdPartyUserId, ThirdPartyId Built / done: comment names (69bb053). (trace/0695/agent-leads2-a.md)
- **Need:** which field carries the extra 13 bytes (seen by the auth server during the 0.695 test against Docker).
- **Found so far:** the request builder is identical in both builds (re/decomp_all part_0134 ~4440 vs
  re/decomp_all_695 part_0135 ~8602: same code, addresses only); every field is a string (StringFixed<32> ×5,
  StringFixed<5>), so the difference is a *value* (config, launch arguments, a build / system string), not the
  layout. The raw bytes were only in the auth container's output, gone after `compose down`.
- **Try next:** log the raw LoginRequest (both clients) on the next 0.695 login and compare field by field; then find
  where that field's value comes from in the client.
- **Found (2026-10-15):** the writer (0.695 FUN_143a54110) writes the opcode byte and six length-prefixed strings
  (credentials StringFixed<32>, <2048>, locale StringFixed<5>, three StringFixed<32>). The auth reader took strings 3-4
  as u32s; with the 0.695 locale "en_us" that read length 5 + "en_u" and left "s" + three empty strings = 13 bytes
  (the logged remainder starts 73 = 's'). Reader fixed (AuthServer LoginRequest.cs).

### L5. Gateway external opcode 9 (commands for the gateway)
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** found 2026-10-15 (moved to Found then) and built: 9e59ec8 (dynamic commands) / 01d1a37 (gateway command list, /gatewayprofiler). Only this closing line was missing.
- **Need:** its class name and what the gateway answers.
- **Searched:** RTTI Gateway::ExternalPackets::* (no class for 9).
- **0.695 checked:** RTTI has the same 14 Gateway:: classes, none for opcode 9.
- **Try next:** the gateway API's packet factory (ExternalGatewayApi vtable), strings.
- **FOUND 2026-10-15 (agent #8, architecture-leads.md L5):** no class exists — FUN_14337d580 / 0.589 FUN_1432d0790
  builds a bare `Gateway::ExternalPackets::BasePacket` with opcode 9 and appends the ClientCommandPacket body; the
  client's receive switch FUN_143a4bd20 / 0.589 FUN_143993e40 handles gateway opcodes 2, 4, 5, 7, 8 only, so the
  gateway answers through tunnelled packets. Which commands the gateway listed: only `/gatewayprofiler` is named by
  the client (page 24 text); the rest not found yet. (Coordinator: move to Found.)

### L6. What selects the TCP login API
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** found 2026-10-15 (moved to Found then); built 2191f7b (CharacterLoginRequest tail LocaleId + GatewayId, a non-zero GatewayId logged). Only this closing line was missing.
- **Need:** what makes the client use Login::ExternalLoginTcpApi instead of the UDP one.
- **Searched:** static callers of both ctors (none), strings ("LoginUdp_10").
- **Try next:** ClientConfig.ini / LocalConfig.ini keys read near the login setup, the 0.695 decompile, indirect
  calls.
- **FOUND 2026-10-15 (agent #8, architecture-leads.md L6):** nothing selects TCP. LoginApiWrapper's connect
  FUN_1430b3a70 / 0.589 FUN_14300d6e0 always builds the UDP API (FUN_143a58420 / 0.589 FUN_1439a0540, `LoginUdp_10`);
  the TCP ctor has no caller, pointer or inline copy. New lead L50 (GatewayId in CharacterLoginRequest).
  (Coordinator: move to Found.)

### L1 (13 of 14). Procedural placement mask bitmaps — found 2026-10-15
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** the 13 masks are found (this entry); the 14th, TilingTestZZ.bmp, is closed by design in its own entry L1 under Open (2026-10-17). Only this closing line was missing.
- **Answer:** loose files in `CommonData\ProceduralPlacementTool\Masks\` of both installs (0.589 Steam and 0.695, same
  sizes): PPP_Mask_Clumps001_Field02 / Inner02, PPP_Mask_Forest_Clearing01 / MainTrees01 / MainTrees02 / Spots01 /
  Undergrowth01 / Undergrowth02 (4096×4096), PPP_Mask_DualForests_Field01 / ForestA01 / ForestA02 / ForestB01
  (1024×1024), PPP_Mask_White01 (32×32); all 24-bit uncompressed BMP. 20 further unused masks in the same folder.
  No client code reads them (no string in either exe); CommonData\Voxel\veinData\HowToGenerateVeins.txt describes
  ProceduralPlacementTool as an offline dev tool, so masks + ProceduralPlacementSets are server / tool input.
  TilingTestZZ.bmp is still open (L1 above).
- **Source:** re/out/fileindex_589.tsv, fileindex_695.tsv; trace/0695/agent-L1-L2.md (Task 2).

### L2 (schemas + packet). ProceduralPlacementEntityLists / ...EntityListEntities — found 2026-10-15
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** schemas and packet found (this entry); the row data is closed in its own entry L2 under Open (min / max respawn model built 3c8f9c4). Only this closing line was missing.
- **Answer:** not shipped and never loaded by the client; the names are only labels in the 0x10A
  ProceduralDataMonitorPacketUpdateResponse ctor (FUN_142bcf5d0; 0.695 FUN_142c69030). The client holds both schemas:
  EntityListEntities = ID, ENTITY_LIST_ID, ENTITY_LIST_USE_TYPE_ID, ENTITY_ID, ENTITY_GROUP_ID, MIN_SPAWNS_PER_ZONE,
  MAX_SPAWNS_PER_ZONE (default 10000), SPAWN_WEIGHTING (float, default 1.0), LAYER_TIER_WHITELIST_ID (default -1)
  (FUN_143c5fa30 / FUN_143c603e0); EntityLists = ID, NAME, LAYER_TIER_WHITELIST_ID (FUN_143c616d0 / FUN_143c61b10).
  The 0x10A response carries rows of both tables plus per-layer / per-biome / per-entity-list spawn stats; full wire
  layout (reader FUN_142bb4ba0 → FUN_142b937a0, sub-readers FUN_142b9c5d0 / FUN_142b9dbb0 / FUN_142b9dcc0 and their
  element readers) and the 0.695 equivalents (identical) are in the source file. Row data still open (L2 above).
- **Source:** trace/0695/agent-L1-L2.md (Task 3).

### L98. Story creature faction on the client (nameplate colour) — FOUND 2026-10-16 (trace/0695/full-npc-695.md: disposition +0x147c 0 hostile / 1 neutral / 2 ally from LightweightToFullNpc +0x90 or SetDisposition 0x26/0x14; built 0cc86a8)
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** FOUND and built 0cc86a8, as the header says; only this closing line was missing.
- **Need:** how live told the client a story creature's faction (Ally / Neutral / Enemy), so allies don't show red
  enemy nameplates (seen 2026-10-16: ally Slaug Stormslashers fighting Barren Flameblades on a cave site, red names).
- **Found 2026-10-16 [P]:** hostility FUN_142ea9630 compares entity +0x1448 (the lightweight packet's FactionId: the
  signed byte after the u32 SpawnId, struct +0x60, logged by FUN_142cddaa0; 1-3 = the PlanetSide VS / TR / NC rows of
  Factions.txt) and, for an NPC whose FactionId is outside 1-3, is hostile exactly when entity +0x147c == 0. +0x147c is
  set from the full NPC data +0x90 (FUN_142d532f0 ← LightweightToFullNpc, never sent by us) or fixed to 1 by
  FUN_142cdd710 (another spawn path). So every NPC we spawn reads hostile (red name).
- **Try next:** LightweightToFullNpc (PlayerUpdate 0x5C) layout up to +0x90 (0.695 reader, FUN_142d532f0's caller), then
  send it for Ally / Neutral story creatures with +0x90 = 1 (and on faction change); check what FUN_142cdd710 spawns.

### L134. Key of a prop's editable property in the spawn's settings list (movers-695.md §3)
- **CLOSED 2026-10-17:** key = one-at-a-time hash of the EditableProperties STRING name; used by the movers. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — Key = one-at-a-time hash of the EditableProperties STRING name (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** how the client keys a prop's editable property values (spawn +0x340 list → actor +0x4c00 hash): the
  teleporter looks up enable_teleportation as **0xa632764b**. Needed to send non-default mover settings (one-way pads,
  launch speed / angle, trajectory height) with the spawn.
- **Searched:** Jenkins lookup2 of the name (any case), CRC32, FNV-1a — no match.
- **Try next:** the vfuncs 0xd0 / 0xd8 the Thrower calls on its area (how it builds the key from AreaProperties
  EDITABLE_PROPERTYn), the EditableProperties loader (key = hash of STRING with a prefix?), the Setup window's write path
  (PropSettings EditSettings) and a runtime read of actor +0x4c00 after the Setup window changed a value.

### L135. How live moved a Magical Platform on the wire (movers-695.md §5.5)

- **CLOSED 2026-10-18 — VERIFIED round 88 (Frida + screenshots):** the pad moves and carries the rider (rider x 105 → 108.9 → 103.8 → 108.1, y 1205 on the pad; docks shift against the camera). Needed four server fixes: arrival hold over props (97b5728), control mode 2 (e3da328), spawn owner 0 (e8cbad8), and the release after every spawn — every client takes local management of every prop it spawns (FUN_1430aafd0 → FUN_142c98c00) and drops 0x7F for it; PlayerUpdate ManagedObject 0x4D {guid, viewer's guid, 0} right after the spawn releases it (02306ee; hook: unsetLocal from FUN_142cdd450, f4=0).
- **2026-10-18 FOUND [P], built:** the pad never moved because prop spawns sent control mode 0 at +0x19c (entity +0x41A0; FUN_142eb1950 plays 0x7F records only when ≠ 0) — moving part now 2 (e3da328) and spawn owner 0 (e8cbad8: the owner's locally-managed set dropped 0x7F); arrivals over props hold 4 s (97b5728, round 75/76: the player stands on the pad). Rider carry is the client's own (FUN_142bbb7e0, body +0x51 bit 0x10 from SlidingFriction area 14) [P]. Ride check: round 81 (agent-e3-platform.md).
- **Pass 2, 2026-10-17: UNCHANGED (+forum)** — Forum: the pad turns with the dock rotation as it moves. The rider test is still needed. (trace/0695/agent-leads2-d2.md)
- **E-leads 2026-10-17: ADVANCED — server-driven movement via position update 0x7F; collision refresh once per second (agent-e-leads.md).**
- **Need:** the packets that move the platform prop between its docks so riders move with it (types 27 / 28 are
  server-side area properties; client rails are a predefined table).
- **Searched:** the PlayerUpdate rail messages (predefined rail ids), the client area property list (no moving-object
  class besides the edit proxy).
- **Try next:** prop position updates the client accepts for a placed prop (PlayerUpdate 0x72 MobMovement / ManagedPosition
  0xC7 / UpdateLocation on a proxied prop), the SlidingFriction property (keeps riders on), the composite effect
  EFX_Prop_Movers_MovingPlatform_Fantasy01, forum videos of platforms.

### L136. Map waypoints: personal (Ctrl + click) and shared with the group (E.2 re-check of SetWaypointPacket)
- **CLOSED 2026-10-17:** Ctrl + click waypoints are client-local (5 slots); no packet; nothing to build. (sweep: agent-leads-sweep.md)
- **Sweep 2026-10-17: FOUND** — Ctrl+click waypoints are client-local (5 slots); no packet is sent (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** whether a waypoint placed on the world map (patch 30 Oct 2014: "With the map open, press CTRL + Left Click
  to place a way point. This will stay on the map, and in the world"; roadmap 29 Apr 2014: "Players can create
  waypoints and share them with their group" — Completed) ever reaches the server, i.e. whether live sent / answered
  SetWaypointPacket 0x32/0x12 (0.695 builder FUN_1433fdd30, fields u32, u8, vec4) and ZoneWaypointPacket.
- **Found:** the builder has no direct caller; Lua Ui.SetWaypoint / Ui.RemoveWaypoint send it and no 0.589 / 0.695
  script calls them; the input action "PlaceWaypoint" (context "WorldMap") is registered in FUN_143054920 (0.695);
  ClientWaypointManager (vtable 144708e58) keeps AbsoluteZoneWaypointEntry lists; the Hud has Personal and Platoon
  waypoint indicators.
- **Try next:** the handler of the "PlaceWaypoint" input action (input action table → its callback); a runtime check
  with the user's mouse (Ctrl + click on the map while the server logs 0x32); group sharing (Platoon indicator) would
  need the server to relay to group members.

### L137. Live's Showcase / Marketplace web pages and the client natives they called (E.2)

- **2026-11-11 (agent, curl to archive.org; trace/0695/webui-live.md): ADVANCED [P]** — The whole live SPA was recovered (page shell, the 2017-01-06 and 2015-02-04 JS bundles = 147 source files with every template, the CSS bundles, most store images and the web fonts; private copies in <scratch>\webui-refs). The page's client calls are now known [P]: `SOEInGame.EvalLUA` with `SoeGui.BrowseTo`, `NavigateToPreviousPage/NextPage`, `Ui.DoCommand("/marketplaceclose")`, `Ui.MarketplaceCategorySelected`, `Ui.MarketplaceItemDetailPanelActivated`, `Ui.MarketplaceItemPurchasedFrom(DetailPanel|BuyNowButton)` (telemetry) and `Ui.AbilityStart(197,0,ClaimGUID)` (Visit Claim); the client calls `document.FinalizeThirdPartyOrderTransaction / RefreshStationCashBalance / RefreshWebSession`. **The page never calls an InGamePurchaseStoreScreen native** (purchases went through `/rest/place-order.json`), so L169's caller is still not found. Still not found: any capture of store.landmarkthegame.com / store.eqnlandmark.com (re-checked, wildcard CDX empty), Census / REST data (archived REST = `SERVER_ERROR` only), the store rotator list, the June 2016 bundle (`v=4236974994`), a 2015-2016 video of the in-game Showcase. New sub-leads: CEF child `file://` string before the SOEInGame host list (does it allow file pages?); the URL `Browser.OpenGalleryWithTags` (FUN_1435e0db0) builds; ability 197 = travel to claim?; `Browser.ReLoadAuthedUrl` ticket; metadata lists (Categories / Tags / filters) in client data.

- **2026-10-18 (browser, archive.org CDX):** store.landmarkthegame.com has no captures; www.landmarkthegame.com/showcase/ has captures 2014-05-10 … 2017-02 (single-page app: ?_escaped_fragment_=/gallery, /marketplace, /competition, search URLs — the 2017-01-06 /marketplace and /gallery snapshots are the newest full pages). archive.org then went 'temporarily offline'. Next: open https://web.archive.org/web/20170106104425/https://www.landmarkthegame.com/showcase/?_escaped_fragment_=/marketplace and its JS bundle for a My Store / follow section; CDX for forums thread 46891 pages 2-4.
- **2026-10-18 (commerce2 90e5f68 / merge 1f6bbd1):** following + digest also run in the commerce service (COMMERCE_ADDRESS); 0xD0 PurchaseBundleWithInGameCurrency answered (Store.Buy, PlayerUpdate 0x4B {u32,u32,u32} [P layout]). Remaining: archive.org items above; new lead L169 for 0xD0's argument meanings.
- **2026-10-18 (agent digest, 6c2e99a / merge 52af835): BUILT what live had** — Update Notes 27 Aug 2014 (design/forum/patches/2014-08-27-46891): My Store → Start Following creators or tags (grouped tags = all of them), a daily in-game mail of newly approved Marketplace / Gallery items; the 2016 wiki Showcase page still describes it. The 0.695 client has creator following only (FollowCreator / UnFollowCreator; no tag natives or packets) [P], so tag following was on live's web pages [I]. Built: stored follows (showcase_follow), Following tab on our Showcase page, daily digest (SHOWCASE_FOLLOW_DIGEST=true, hour 10 UTC ours [I]; mail text ours [I], sender 563379 Player Studio [P]); ServerStatusRequest 0x0D answered 0x0E true. Native coverage table in the agent report (MODLOG). Still open: archive.org copies of live's My Store follow page / a real digest mail (wording, hour, limits) — try with the browser; the commerce-service port and 0xD0 PurchaseBundleWithInGameCurrency are being built (local/commerce2).
- **Pass 2, 2026-10-17: UNCHANGED** — Needs archive.org. Target hosts taken from the exe are listed below. (trace/0695/agent-leads2-d2.md)
- **Need:** which InGamePurchaseStoreScreen natives (90 in 0.695; luabind_695.tsv) live's web Showcase pages called
  through the in-game browser (InGameMarketplaceBrowser, CEF) — e.g. FollowCreator / UnFollowCreator (Showcase "My Store
  → Start Following", 27 Aug 2014, with a daily mail of new items from followed creators and tags), store bundle
  contents, recommendations, server status. Those pages were Daybreak's, not shipped, so the client files can't show
  their calls; our pages (WorldServer Resources/Web/showcase.js) talk to our server directly.
- **Try next:** archive.org copies of the Showcase pages (landmarkthegame.com / Daybreak store URLs the client opens —
  read the URL from the client's settings / Lua), their JS for the native bridge names; patch notes for each store
  feature; then build what live had (following + daily mail digest is described in P-notes 27 Aug 2014).

### L138. Server-only tables shipped in the client folder, and client tables of EQN / PS2 systems (tables-unread-695.md)
- **CLOSED 2026-10-17:** all tables classified (agent-l138-a / c1 / c2.md, tables-unread-695.md): server-only tables superseded / test data; ProjectileDefinitions live → built (Projectiles 0xEE); the open parts continue as L156-L162.
- **Need:** what live's server did with SlotDefinition (167 slots with target-profile requirements and capacities),
  RequirementGroups / RequirementSets, LoadoutSlots / LoadoutEquipSlots / LoadoutConstants, WeaponSetDefinitions,
  ProfileTypes, VoxelTiers, DamageTables (no client loader: server data); and whether the client systems in
  tables-unread-695.md §C were live in Landmark (projectiles, curves, merchant sets, fire modes, skills …).
- **Try next:** match SlotDefinition / WeaponSetDefinitions ids against the server-only ability and profile data
  (server-only-data.md), the requirement ids against Requirements.txt users in the client (ability / item / tool use),
  the wiki pages for each feature; nothing here is called unused until proven (E.2 rule).

### L139. Creature projectiles in flight on the client (PlayerUpdate LaunchProjectile 0x31)
- **CLOSED 2026-10-17:** the LaunchProjectile handler is `ret 0`; the visible path is Projectiles 0xEE (L156), built. (sweep: agent-leads-sweep.md)
- **2026-10-17:** the visible projectile path is the Projectiles family 0xEE (FUN_14318fbe0, ProjectileDefinitions), not PlayerUpdate 0x31 — built and tested (L156).
- **Sweep 2026-10-17: FOUND (existing)** — The LaunchProjectile handler is `ret 0` (OPEN-LEADS L140 note) (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** the layout and meaning of PlayerUpdateLaunchProjectilePacket (0.589 reader FUN_142bb5ae0 → FUN_142b939b0,
  a large ProjectileLaunchData: u64 +0x140, u32 ×N, lists, strings …; handler case 0x30 → FUN_14311f0e0) so the
  Abomination's goo (ProjectileDefinitions row 54, model 1396, bone Tongue_05) is seen flying. The server already resolves
  the spit as a dodgeable projectile (Creatures.Spit / ResolveShots, 2026-10-17) with release / impact effects only.
- **Try next:** pkt.py on FUN_142b939b0 with names from FUN_14311f0e0's use of each field; the projectile manager's
  ProjectileDefinitions lookup (client FUN_142bc5360).

### L140. Client→server messages parked by the E.3 triage (re/tools/verdicts.tsv "parked", E.3)
- **CLOSED 2026-10-26 (phaseE3-stale.md §3; phaseE3-stale.md F3):** all 58 parked rows triaged 2026-10-18 (agent-l140.md) and the build list built (6513c82); the one sub-lead, L170, is closed; claim supplemental data (ClaimsPacketSetSupplementalData 0xF9/0x3E) is closed UNREACHABLE: the +0xB0 admin-client check is FUN_142b21000 `return 0`; senders FUN_142dd1e50 / FUN_142dd1f90 are unreferenced; FUN_142dd0510 is called only from the template chain FUN_1431105c0, behind the same check. The server ignores 0x3E (Claims default branch), correctly. Where its 25 indices would land: new lead L218.
- **2026-10-26 (phaseE2-rebase.md):** claim supplemental data (ClaimsPacketSetSupplementalData 0xF9/0x3E, senders FUN_142dd1e50 / FUN_142dd1f90) takes index 0-24 in 0.695 (0-23 in 0.589) [P]; if it is built, accept index < 0x19. (Superseded the same day by phaseE3-stale.md F3: unreachable on the retail client, see the line above.)
- **2026-10-18 (agent-l140.md): TRIAGED all 58 parked rows** — build list (Evac to Safety teleport subs 0x1E/0x51 / 0x52 / 0x3F6 freeze the player without a TeleportToLocation answer; Combat 0x24 subs 2-4; hidden /party subs; accept-and-log rows) being built on local/evac; the rest closed as unreachable on retail 0.695 with the evidence in the report (§2-§4). Open as L170: whether live melee used server-started targeters (0x27/9).
- **Need:** for each parked class, proof either way that live Landmark used it: group looking-for-more / auto-group
  (Lua Groups natives without a UI caller), lobby / mini-game / encounter-matchmaking invitations, repeating activities,
  requisitions, client objectives, EQN housing, engine paths (auto-attack, client targeters, interact cancel, attach /
  detach object, facial anim, area timers, trial item lines, prop list request, claim snapshots, claim supplemental data,
  map teleports, guild petitions, player reports, help request / offer, chat bubble colour, coin store, respawn
  locations), profile leaderboards, task select.
- **Searched:** 0.589 / 0.695 UI and scripts (ui_server_map_695: no callers), C++ caller walk (cpp_paths.py), runtime
  opcode_stats (none of them seen unanswered in play).
- **Try next:** wiki / patch notes / dev posts per feature name; Frida on the sender functions during normal play; a
  feature that turns out live gets a TASKS item.
- **2026-10-17 FOUND (L139):** the client's projectile launch that PlayerUpdate LaunchProjectile reaches is an empty
  function in both builds — 0.589 FUN_14311f0e0 and 0.695 FUN_1431ca140 are `ret 0` (bytes c2 00 00 in Landmark64.exe;
  0.695 dispatcher case 0x30 → FUN_1431ca140). Landmark's client draws no projectile from that packet, so the server
  sends none; the goo shows through its release / impact composite effects (as the server does). (trace/0695/
  functions.tsv mis-pairs 0.589 FUN_14311f0e0 with 0.695 FUN_1430747c0, a VoxelAtlas loader.)

### L141. When live made loot pinatas ownerless (TASKS E.4)
- **CLOSED 2026-10-17:** answered by the loot-rule research (agent-loot-rule.md): fungus terrain loot is ownerless; built (bcc3329). (sweep: agent-leads-sweep.md)
- **E-leads 2026-10-17: ADVANCED — client side proven (NotifyOwnerlessLootClaimed 0xFB/4 to every viewer); the live trigger rule is not found (agent-e-leads.md).**
- **Need:** the rule under which a loot bag / chunk lost its owner, so that other players near it could claim it
  (client: owner guid none → RequestClaimOwnerlessLoot 0xFB/7, FUN_14307d0f0; server side built 2026-10-17).
- **Searched:** patch notes (only "Reward chests now give loot to the whole group", 28 Sep 2016), wiki "loot" pages.
- **Try next:** forum / dev posts on loot sharing, group loot and creature drops; the client's pinata timers
  (FUN_14307c780 states, ownership change on a SpawnLoot update?).

### L142 — Claim server connection lost (ClaimsPacketLostClaimServerConnection)
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** FOUND in the 2026-10-17 sweep and built d7d3018 (0xF9/0x12 sent when the Environment Server is away). Only this closing line was missing.
- **Sweep 2026-10-17: FOUND** — 0xF9/0x12 has no body and shows text 562155 as a system and chat message; nothing is blocked (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** when live's zone told the client its claim server was gone, and what the client then blocks.
- **Known:** live ran claims as its own service (live-architecture replica, trace/architecture/); the emulator keeps
  claims in the world server, so the case never happens yet.
- **Try next:** the 0.695 handler of the packet (UI text / disabled tools), then send it from the split-service build
  when the claim service drops.

### L143 — Server-driven windows and notices with no known live trigger (E.5)
- **Sweep 2026-10-17: ADVANCED [P]** — ZoneCraftingWindow closes (bool 0) or refreshes (bool 1) the crafting / repair window (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** which live system sent each: LoadingScreenPacket {string, string} (NotificationManager:LoadingZone),
  RecipePacketZoneCraftingWindow {u32, u32, bool} (station-less crafting / repair window), InstancedGamePropStatePacket
  (per-prop control labels of an instanced game, game manager +0x1e0), RewardBasePacket (reward family).
- **Found 2026-10-17:** LoadingScreenPacket's handler calls Lua NotificationManager:LoadingZone(message, color, …), which
  in the shipped Resources/Scripts/NotificationManager.lua shows an on-screen notification (EVENT_SHOW_NOTIFICATION);
  the loading screen's own text is GameData.LoadingScreen "Message" (LoadingScreen SWF). Candidate live use: the
  destination text of a zone / island transfer.
- **Try next:** the 0.695 handlers' callers and UI reactions (re/out/ui_server_map_695.md), the 0.695 data tables for
  items / abilities that open a crafting window, patch notes and forum for loading tips and Zone Control.

### L144 — What earned grief points in Landmark (GriefBase 0xC0)
- **Sweep 2026-10-17: ADVANCED [P]** — Level ≥ 4 blocks the Knife / QuickUse slots and abilities without definition flag 0x10; the earning rule is still open (evidence: trace/0695/agent-leads-sweep.md).
- **Need:** live's rule for grief points / levels (1-3 warnings, 4 equipment lock, 5 suspension) and what each level
  blocked. The client's receiving side is live in 0.695 (FUN_142ee1bf0, texts, HudHandler:OnGriefLevelChanged with no
  Lua handler); the server can send it (Game/Grief.cs) but nothing awards points yet.
- **Known:** PlanetSide 2 used grief for friendly fire / team kills; Landmark had PvP areas and claim permissions.
- **Try next:** patch notes / forum for "grief" (PvP, claim griefing reports), the 0.695 equipment-lock checks that read
  the grief level (field +8 of the grief object), the Report Player flow.

### L145 — Admin console command table at 0x1447e9698 (DebugPathQueryRequest)
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** FOUND 2026-10-17 (VoxelPathFindVisualizeCursor, vtable slot 83; the request is handled as an admin sub). Only this closing line was missing.
- **E-leads 2026-10-17: FOUND — VoxelPathFindVisualizeCursor vtable slot 83 (tool PathFindVisualize, not in the palette); request {vec4, vec4, u8} (agent-e-leads.md).**
- **Need:** what the pointer table holding FUN_14379b600 (AdminCommandPacketDebugPathQueryRequest 0x1E / 0x4A7) is,
  and whether the retail client can reach it (slash command, admin-player flag, or admin client only).
- **Try next:** read the table around 0x1447e9698 (neighbouring entries, name strings), find its users.

### L146 — Items inside a claim (ClaimsPacketIdDebugAddItemClaim, ClaimRequestMoveItemToPlayer)
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** FOUND 2026-10-17 and built 5cc61f1 (a build site's inventory = its placed props' items). Only this closing line was missing.
- **E-leads 2026-10-17: FOUND — a claim's inventory is its placed props' items; replies 0xF9/0x0D and 0x37; 0x23 is client → server (agent-e-leads.md).**
- **Need:** whether a Landmark claim held items (the /item claimAddItem and claimItemToInventory admin commands move
  items into / out of a claim; Claims 0xF9 / 0x60 and 0x23).
- **Try next:** the 0.695 client's claim data for an item list (claim entry fields, a claim container data source),
  the claim vendor / claim storage in patch notes and the wiki.

### L147 — Live's Daybreak Cash prices (store, 6.60)
- **Need:** the real DBC prices of the Lumen packs (Box 650 … Hoard 13,000 Lumens), the six pet figurines and the
  Superb / Legendary Reward Chests; the store uses 1.3 Lumens per DBC (the Lumen pack ladder vs DBC denominations,
  [I]) and placeholders (pets 650, chests at their Lumen Station price). Report: trace/0695/agent-store-entitlements.md.
- **Try next:** archived Showcase / Marketplace pages, forum price threads, Player Studio fee posts.

### L148 — Player Studio design prices
- **CLOSED 2026-10-26 (phaseE3-stale.md §3):** "the store gives designs free" is no longer true: cb06bde / fbf760c (a design costs the creator's price in Lumens, the creator gets a share, listing fee and per-design minimum price). The DBC → Lumen rate is L147's question.
- **Need:** live charged a design's creator-set DBC price; the store gives designs free. The listing price field
  (Commerce) and the creator share, converted to Lumens at the store rate.

### L149 — Founder items with no client record
- **2026-10-18 (agent assets, dce93ea): Regalia FOUND + built** — Noble's Regalia = Entities_Trailblazer_000_Chest.adr (icon 754, texts 560077 / 560091), Courtier's = Entities_TrailBlazer_001_Chest.adr (icon 755, 560075 / 560089) [P meshes / texts; I which is which, strong: icon renders match the wiki]; items 900344 / 900345 (ours) in the founder package. Still open: their tints, Ring of Bounty, Mastercraft Bracer, Mega Pocket, Founder's Pickaxe 434, the Founder title.
- **Need:** the original Founder's Pickaxe, Ring of Bounty, Mastercraft Bracer, Mega Pocket, Noble's / Courtier's
  Regalia, the title Founder — none has an item / title row in 0.695; and live's Spires chest that restored missing
  Founder's Pack items (prop 898). Live granted per account; the server grants per character.

### L150 — Graveyard leads (agent-graveyards.md §3, L-a … L-j)
- Area types 36 / 37 meaning; live's surface graveyard positions and template; whether the map's red circles are the
  graveyard exclusion zones; stamping the full cavern graveyard template (only the centrepiece stands); which props
  carried areas 25 / 27 / 3 / 4 (incl. the Spire's); Underground Adventure trips ending at a graveyard; the 100 m layer
  threshold vs the client's cave tier. Details and what to try: trace/0695/agent-graveyards.md §3.

### L151 — Membership leads (agent-membership.md §6, M1 … M10)
- What the client does with SendSelf's member flag; membership screens / benefit texts reachable in 0.695; live trial
  key redemption flow; etc. Details: trace/0695/agent-membership.md §6.

### L152 — Creature ability leads (agent-abilities.md §4.3, E1 … E5)
- Rank lines with no creature (Vicious Slash, Electro Shot, Fire Slag, Venom Blast); whether live creatures used ranks
  2 / 3 on their own; what the specials did beyond damage; ability names in the Combat Node settings window; 0.589's
  +0x40 read; chat lines for the older emotes. Details: trace/0695/agent-abilities.md §4.3.

### L153 — Per-account entitlements (agent-store-entitlements.md §6 H)
- Live granted founder items per account; the server grants per character. Details in the report.

### L154 — Play Mode visibility details (agent-playmode.md)
- Whether builders in build mode saw hidden story tools on live (patch note says "visitors"); Game Table / Score /
  Victory Node visibility in Play Mode; 848 = Respawn Point "enabled" look is from the name; the prop spawn's
  "enabled" flag (always false) is read by area code — trace it.

### L155 — Saved height -2000 after underground dev teleports
- Same as L94 (teleports onto that cave floor fall to y -2000); kept here for the save-path question.
- After `tpo` moves beside outpost 0 (each move re-zones underground) the character was saved at y = -2000 (the remote
  frame offset's height) and logged in over a void. Find which re-zone / position update stores the frame offset
  instead of the real height (WorldSession.RemoteFrameOffset, Teleport.Rezone) — dev-only path so far.

### L156. Projectiles 0xEE: the unnamed Create fields and the Delete impact (trace/0695/agent-l138-c1.md §1)
- **CLOSED 2026-10-17 (pass 2, FOUND (except +0x4c)):** +0x58 = homing target entity guid (re-resolved every frame), +0x64 = fixed homing point (wins over the guid), +0x60 = seconds for the turn rate to fade to 0. +0x4c (→ projectile +0x3c) has no reader Built / done: homing fields named (69bb053). (trace/0695/agent-leads2-a.md)
- **Need:** what Create's bool (+0x40), u32 (+0x48, re-aimed with the definition's +0x28 when it has gravity), vec3
  (+0x4c), u32 (+0x44), u64 (+0x58), f32 (+0x60, divides +0x44) and vec3 (+0x64) / u64 (+0x70) mean, and whether
  Delete plays the definition's COLLISIONEFFECT_ID itself.
- **Found so far [P]:** layouts from the 0.695 readers FUN_14318ce10 / FUN_14318d480 / FUN_14318d320; the handler
  FUN_14318fbe0; the shooter guid (+0x38) gives the start bone (FUN_1436d5c40); a unit direction is scaled by the
  definition's speed, any other length is the velocity (FUN_143c9fa70). Built: Game/Projectiles.cs, dev `projectile`.
- **Try next:** client tests varying each field; FUN_1436d70c0 (update) and FUN_1436d6b60 (end) for the impact effect.
- **ADVANCED 2026-10-17 [runtime, re/test/projectile_probe.js]:** the first Create was rejected (the sub went out as a
  4-byte int, 99 bytes vs the reader's 97; fixed 22f780f); then the shot stayed at its start: Create +0x48 is an **f32
  maximum range** — the base update FUN_143c9fca0 clamps the shot to it every frame (0 = pinned) [P]; +0x40 = gravity on,
  +0x44 = homing turn rate, +0x70 = homing start time [P]. With the range sent (67ad2d5) catapult rocks (41) and skull
  tosses (54) fly from all sides and end where Delete puts them; the Abomination's spit now flies from its Tongue_05 bone
  (start point moved by the client, FUN_1436d5c40) at 25 m/s, single and triple (b7b6dfc; scratchpad proj5-sheet.png,
  abom-sheet.png). Still open: +0x4c / +0x58 / +0x64 meanings.
- **Impact effect [I strong, 2026-10-17]:** Delete (FUN_1436d6b60) only stores the end (hit flag, point, target), draws
  debug boxes and lets FUN_1436d5d90 mark the shot done once it passes the point; the destructor FUN_1436d5b60 only
  removes the actor; none of them reads the definition's COLLISIONEFFECT_ID. So the impact composite is the server's to
  play (as Creatures.ResolveShots does) — no double splash.

### L157. Which ProjectileDefinitions row each player weapon fired (bows, staves, wands, rayguns)
- **PARTLY CLOSED 2026-10-26 (phaseE3-stale.md §3):** built be4ab3f / 53bdcc1 / 785b579 (player weapons and outpost archers fire their ProjectileDefinitions rows). Still open: the ScorpionBush / kobold-spear rows, which no creature uses (could be closed as best evidence).
- **Need:** the weapon → projectile row mapping (server data on live). Rows 85-121 are one arrow / bolt per affinity,
  22 / 27-36 / 58 staff basic attacks, 23-26 / 45-48 / 56-57 / 68-82 bow trails (agent-l138-c1.md §1).
- **Try next:** match row names to weapon item models / affinities [I]; patch notes on Raygun arcs (25 May 2016).
- **ADVANCED 2026-10-17:** rows named by their trail effects [P]: arrows 85 Physical, 86 Affliction, 87 Fire, 88 Lightning,
  89 Shadow, 90 Ice, 91 Radiance, 92 Water; bolts 94 Fire, 95 Radiance, 96 Lightning, 97 Ice, 98 Shadow, 100 Affliction,
  108 Water, 109 Physical. Built (be4ab3f, WeaponCombat.ProjectileRow): bows fire the arrow of their kit's affinity,
  other ranged weapons the bolt [I: per weapon live used server data]; harness (dev `fire`, projectile_probe): Fire bow →
  row 87 from the R_Weapon bone, Keldarain staff (Water) → 108. Hits stay instant (the shot is visual) [I].
- **Creatures (2026-10-17):** Abomination spit 54, Highfall Catapult rock 41 (sent at the server's 16 m/s), healer radiance
  bolt 112 (matched by its release 11574 Radiance_Wand_Ability01 and impact 11649) — all harness-verified with the probe.
  The ScorpionBush stinger rows (14-17, 37-40) and the kobold spear (4) have no server creature: no 0.695 prop or wiki
  page names a Scorpion Bush, so they look like EQN-prototype rows [I] (not built; reopen if a source turns up).
- **Outpost archers / casters (785b579):** the audit's F4 item (audit-outposts-695.md) — Ranged / Archer / Caster spawners
  now use the ranged behaviour and shoot the affinity arrow / bolt their name implies [I], dodgeable like the spit;
  harness: p2704 Barren Ranged → 85, p2724 Ebonguard Caster → 109, p2837 Ebonguard Firemancer → 94.

### L158. The keyword map in the ability info reply (KeywordDefinitions, agent-l138-c1.md §5)
- **CLOSED 2026-10-18 (built 1ffa388 / merge c5f76c6):** the tooltip reply (Inventory 0x2D / 0x12) record's 4th u32 list is the only source of item keywords (FUN_142f17a30) [P]; item definitions carry none. Weapons, chest armour, accessories and pets now carry their affinity keyword (ids 1-7 checked against the client texts) [P]; which items live tagged [I].
- **Need:** which side of each map entry is the keyword id, so weapon attacks can show their affinity / attack-type
  keywords in tooltips (we send the map empty); and where item tooltips get their keywords.
- **Try next:** the agent report's §5 try-next steps.
- **ADVANCED 2026-10-17:** map layout settled [P]: per pair the first u32 is the map key (node +0x18) and the second the
  value at node +0 (FUN_142c34f90 / FUN_142afbb00), which the tooltip FUN_14376c210 looks up as the keyword. Built
  (WeaponCombat.KeywordsOf): affinity keyword + Ranged 56 / Melee 57 + Basic Attack 59 on basics [I: which keywords live
  sent]. Harness (re/test/keyword_probe.js): the client parses them, error flag 0 (Fire bow {1, 56, 59}, Water staff
  {2, 56, 59}). Open: seeing the tooltip text (needs a hover), item keywords.

### L159. MerchantSets / NPC merchant list (0x9E sub 0xA): live in Landmark?
- **CLOSED 2026-10-17: not live in Landmark [I strong].** Notes sweep of design/forum (2014-2016): the only developer word
  is the 24 Apr 2014 "once our Merchant and Currency systems are implemented"; player posts through the launch notes
  (21 Mar, 1 Apr, 13 Apr, 16 Jun 2016) still ask for NPC vendors / a way to sell to players; the wiki lists merchant
  stalls only as decorative props. The client path (0x9E sub 0xA, MerchantSets "Generic Merchant") stays unbuilt;
  user decision 6.52 (Vendor Booth) is separate.
- **Found so far:** the client path works (handler, Lua, window); the 24 Apr 2014 notes call merchants future work and
  the 1 Apr 2016 notes say the vendor booth was not being developed for Landmark [I strong: not live].
- **Try next:** final sweep of the 2016 notes and forum for any merchant NPC; then close.

### L160. Client-executed effects in CasterInfoReply for sprint / boot / glide abilities (agent-l138-c2.md §3d)
- **CLOSED 2026-10-18 (FOUND [P], built 1ffa388):** in retail 0.695 the ClientExecutedEffectData is the client's only sprint / glide / double-jump / leap path (the controller's own sprint runs only for an admin client: FUN_142b21000 returns 0) — without it Shift and the boots did nothing. Built Game/MovementEffects.cs for 326 and boots 320 / 321 / 322 / 327 / 328 / 542 (MOVEMENT_EFFECTS=true). Rows / durations [I] (14 Oct 2014 dev post shapes). Still open (new lead L168): live's exact rows, hold / channel semantics, Dash Soles / Roll Wraps, Leaper's take-off damage (row 429?).
- **Pass 2, 2026-10-17: ADVANCED** — ClientExecutedEffectData decoded: 14 u32, type hashes for the seven effect classes, and a 3-phase curve of AbilityParameterDefinitions ids + durations. The client gates casts on the effects. The 326 capture carries none (trace/0695/agent-leads2-a.md)
- **Need:** whether live's CasterInfoReply for sprint (326), the boot abilities (320-328, 432, 542, …) and gliding carried
  ClientExecutedEffectData (AbilityParameterDefinitions rows); ours sends none.
- **Try next:** the report's §3d steps; compare a live capture of those abilities if one exists.

### L161. The "retrieve missing Adventurer's Tools" grant (ItemGroupMappings group 6, text 562716; agent-l138-c2.md §2)
- **PARTLY CLOSED 2026-10-26 (phaseE3-stale.md §3):** the Resupply Chest grant is built (BUILT 2026-10-17 below). Still open: whether live restocked anything else from it.
- **BUILT 2026-10-17 [P source, I rule]:** the Spire template holds prop 884 "Resupply Chest" — the chest of the 31 Mar 2015
  hotfix ("missing tools can be obtained from the chest at spires"). Using it now gives back each of the item-group-6
  starter tools (3253 pick, 3259 axe) the player has none of, with text 562716 (Spire.Resupply; harness: 2 given back,
  dev `resupply`). Whether live also restocked other things there stays open.
- **Need:** what triggered it and where (2015 note: missing tools came from the Spire chest); built optional after that.

### L162. CharacterStatDefinitions SEND_TO_REMOTE_CLIENT stats 21, 22, 24-29 (agent-l138-c2.md §3b)
- **CLOSED 2026-10-18 (FOUND [P], built 1ffa388):** stats 21, 22, 24-29 are Sprint / Forward / Back / Strafe acceleration and deceleration times (StringHashToValue.txt) [P], copied into every character's animation (FUN_142eaf290); now sent to others in LightweightToFullPc's nested UpdateStat (values from the live capture [P]). Also: the server sent the local player no character stats at all — the 37 live stats now go at login (LIVE_CHARACTER_STATS=true). Open only whether live changed them in play (one capture).
- **Need:** what these stats are and whether other players' clients need them in PlayerUpdate UpdateStat (ours: empty).
- **ADVANCED 2026-10-17:** CharacterStatDefinitions has no names (all NAME_ID 0). If its ids follow
  CalculatedStatDefinitions [I], they are 21 GrappleCooldown, 22 HealthRegenRate, 24 ManaBonus, 25 ManaRegenRate,
  26 PropHarvestTier, 27 DoubleJump, 28 Glide, 29 Fly; CalculatedStatDefinitions itself flags no stat SEND_TO_OTHERS.
  The table's only client reader is never called (agent-l138-c2.md §3b), so this is at most a server rule. Low
  priority. Try next: whether a remote player's glide / fly animation needs those stats (two-client test).

### L163. Rework Part 1, Phase 1 golden findings (seen while recording, NOT fixed; for Part 2)
- **Source:** rewrite branch Phase 1 (goldens recorded on unchanged code, 2026-11-12). Full list in the integration
  report (workflow wf_06919d64-eb3). Behaviour stays as is in Part 1; each item is a Part 2 decision.
- **Malformed client bodies throw instead of being refused:** ~378 sweep cases end in ArgumentException from
  BitConverter reads past the end (e.g. Building.ReadEditVersions, VoxelConstruction sub 1; also Claims, Command,
  GameScripting, AreaDefinition 0xEA, Encounter, Trade, InGamePurchase). Need: lenient read + refuse, as the packet
  models (W0) plan.
- **Database work on the world/handler thread:** login (Unlocks.Load, RecipeBook.LoadLearned, Achievements.LoadCharacter,
  WorldNpcs.LoadCharacter up to 5 s, Preferences.Load, InventoryFilters.Load), SendSelf (GetActionSlots), later
  (Palettes.Entries, Templates.Owned, Guilds.EnsureLoaded via GuildTags.TagOf); Guild 0x83, Template 0xF0,
  ActionManager 0x9A, FirstTimeEvent 0x6D, Achievement 0x92, ClientIsReady, StoryTools.EnsureLoaded.
- **Movement relay:** frames the server cannot read are relayed unchanged (RelayMovement unconditional); a stale
  position ignored during teleport arrival is still relayed to observers.
- **TerrainHeights:** a landscape without a height file is remembered "missing" for the process (a later file is not
  picked up); GridOf throws ArgumentNullException before shared settings exist.
- **Commerce answers** (follow/unfollow/product-for-review) arrive whenever the thread-pool job ends (ordering only).
- **ItemDefinitionManager.RelogTag** computed once per process, never cleared (stale if read before Load or the zone
  server id changes; not the case today).
- **PropBase body** sends the captured u64 (bytes 1-8) unchanged, while SendTintList writes the receiver's guid over
  the same PropTints field: which one live did is not traced.
- **Null environment server:** NullReferenceException at Building.cs ~803 and TerrainHandler.cs ~36.
- **Naming only:** AuthContext PKs PK_account / PK_admin / PK_zone_server and CharacterContext PK_character (house
  style PRIMARY; no runtime effect).
- **Test-side leaks (tests only):** ContentTablesTests, Inventory.equipSlotToContainerSlot in 5 rule tests,
  LocalEnvironmentServer left connected by 3 tests, SelectionOffsetTests restore pattern, Gathering.AwaitCensus thread.
- **Also seen in Phase 1 (1a / review):** InventoryHandler.HandleToggleAutoResupply throws NullReferenceException when
  the session has no inventory yet (Inventory 0x2D sub 0x0D before character load; other inventory subs likely too);
  MessageHandlers.Run logs a handler exception and keeps the session (only InvalidPacketValueException disconnects),
  so a handler that keeps throwing goes unnoticed live. History: the old per-class `new Random()` instances were not
  thread-safe (now one GameRandom.Shared = Random.Shared); `lock (random)` sites now lock the shared Random object.

### L164. Rework Part 1, Phase 2 findings (seen while splitting, NOT fixed; for Part 2)
Status: open (Part 2). Found by the Phase 2 agents (rewrite d5a01cb7); behaviour unchanged in Part 1.
- Re-attach from another world is refused ("That landscape isn't available.") when no landscape list is loaded.
- Store sign-in token uses RandomNumberGenerator (not GameRandom), so a re-zone cannot be pinned by a golden.
- Sweep: FullCharacterDataRequest (0x26/0x5E) NRE for the observer; 0xF4 selection fixtures NRE without a terrain service; 23 admin Command subs throw ArgumentException on canned bodies.
- DevCommands: outpostwake / isair / stampdry use Outposts.ByIndex(n) with no null check; matname reads GameDataPath directly (not GameDataFiles); lodbuild refreshes only the first target's landscape (break in loop); loot and content missing from the wiki group list; Contests writes contests.json next to the program (tests leave Contests/Reports/Telemetry folders in output).
- Commerce.SubmitReview reads WorldConfig.Current.PlayerStudio* without ?.; WeaponCombat.ReleaseChannel logs a duration from DateTime.UtcNow against a GameClock start; Guilds.LevelOf is never called (its and Has's summaries no longer match); GuildService reads DateTime.UtcNow directly.
- Misplaced doc comments (cosmetic): TerrainEdits Compare doc on LastOutside; Claims HandleRequest doc on unknownSubs, Entered on EnterMargin, SendSimple on LostClaimServerConnectionSub, SendBasicInfo on DevSendBasicInfo, ArrivalOf on ArrivalFacingOf.
- Ratchet blind spots (tooling, Part 1 H7b): static SessionGroups.EnqueueToAll(s, op, body) not counted; private builders (e.g. Guilds.Network Build(sub, write)); private (WorldSession, byte[]) methods; cross-group moves unchecked against kind totals.
- wiki/Settings-Reference.md stale (TEST_FILTER / TEST_ORDER missing).

### L165. Rework Part 1, Phase 3 tracks A/B/C findings (NOT fixed; for Part 2 or the named step)
Status: open. From the 3A/3B/3C agents and review (rewrite 8eef62fb).
- DB: on installs that already set Database:Zone, the 9 legacy_* tables in lmemu_character are empty copies (drop later). WorldDatabase.SeparateWorld now means "operator-configured" (derived = false keeps single-world guid numbering); rename later. Case C (bare-install import) runs only for world id 1; another ZoneServerId starts empty with nothing logged. Out-of-repo scripts need the new names at U6: re/test/socialtest/world2.sh, up.sh, re/test/harness/lib.sh, re/server/deploy.sh (add lmemu_world_1 to backups).
- Protocol: sub widths marked Verified=false in ZoneFamilies.cs are the smallest width that fits - check the client reader before a model relies on one. Skill 0xBC sub is u16 (table says u8); AreaDefinition 0xEA sub is u32 (table u16); TerrainCell/AreaDefinition enum values hold only 2 of 4 sub bytes. ActivityManager 0x8F shares sub numbers with the Hud radial-menu group in the client id table. ZoneDoneSendingInitialData 0x11 and GriefBase 0xC0 have no entry in client-subs-695.tsv / ZoneFamilies - find why before converting them. Duplicate model at start-up now throws InvalidOperationException (was ArgumentException).
- GamePacketReader: ReadBool maps any non-zero to true and Write(bool) writes 1 (other flag values do not round-trip); GetDataBits has no bounds check (BlockCopy ArgumentException vs EndOfStreamException elsewhere).
- Items 0x4B: GrantAmount is 20 on two records (doc says always 0); the research decoder reads the last 12 bytes in the wrong order (misreads records with stats); the client wrapper writes a u32 over the body's U27 (an edited U27 never reaches the client); U31 == TypeId on most records; U13/U33/U34/U56 always empty; U8/U28/U29 only known as values the auto-resupply check needs > 0; many u32 unknowns (U7..U58, Unknown240, UnknownF8, ability U4/U5, stat Unknown10).
- Achievements: reward entry types 2, 4, 5, 9, 0x0B, 0x0D, 0x0F, 0x10, 0x11, 0x15, 0x18 and Item entries with IncludeItemData have no decoded layout; Model/Shared/RewardBundle.BundleRewardEntry reads 42 bytes for type 1 only (a type with the extra u32, e.g. 0x0E, would desync); Achievements.RewardBundle parser has no bounds checks (r.Skip(r.U32())).
- PropBase: unknowns Unknown4C/50 (f32), Unknown58, Unknown5C (0/1/2), tint group Unknown08/0C, status u64 Unknown28, whether AliasHash derives from the alias; +0x58 is non-zero for 154 props (MiscHandler comment and L52 table say u32 0); Props.LoadDefinitions assumes the status bool is true; captured u64 (L163) kept verbatim in both envelopes.
- Reference data: six item-class u32 untraced (did live send item classes?); 218 profile records (22,236 bytes) opaque; LootPinataId always 0; RightClickContextId values look like text ids; categories 37 and 164 sit in group 0, which is not in the group list; a category could sit in two groups in the client (multimap) - the CategoryId key would then need a composite key.
- NPC quest goal text ids depend on whether the client text file is loaded (same goal, different ids with and without gameData) - S5 keeps the lookup.

## L166 — rewrite Phase 3D findings (2026-11-13)

Found while moving code (no behaviour changed; fix in Part 2 unless noted):
- 11 client-facing bases have no ZoneBase/ZoneFamilies entry and no row in client-subs-695.tsv / packet_ids_695.tsv: 0x3D PointOfInterestDefinitionReply, 0x41 UpdateEncounterDataCommon, 0x4C ClientServerShuttingDown, 0x7A ClientLoginFailed, 0x84 AdminGuildBase (17-case sub switch in the client), 0x9B AdminSocialProfileBase (8 cases), 0xB6 ComboBase, 0xCC DefinitionFiltersBase, 0xD2 EffectsBase, 0xFA BusinessEnvironments, 0x10E CombatStateManager. Read each width from the 0.695 reader before converting. The sweep table is class-based, so dispatcher-inline families are not in it (a C>S inline family would have no sweep coverage).
- Widths still unverified against the 0.695 reader: 0x11 (no sub), 0xC0 Grief (u8 from the server's writer), 0x72 Ignore (u8; List=1 / Remove=3 from server + dispatcher notes only).
- ShowSystemMessage: two trailing u32 (client stores at +0x740 / +0x744) and the three leading u32 of NameBlock have no known meaning.
- Old comments cite 0.589 addresses as 0.695: dispatcher FUN_143494180 (0.695 = FUN_143543e70), ShowSystemMessage reader FUN_142b8b220 (0.695 = FUN_142c249f0); ClientPackets FriendBase notes unmarked. Re-mark during the lanes.
- Player.SetBody: parameter profileId shadows the field, so the field never updates; after a Crimson Parlor body change other clients get the old ProfileId in the lightweight spawn / equipment-slot packets until the next SendSelf. Check against the client.
- Null checks: Player.Position / BuildAddLightweightPc / SetBody / Appearance / SetAppearance read Character without a check; Player.SetActionSlot and CommandHandler.UseItem call Inventory.Get with no null check (before-login packets throw; caught, session dropped). World IgnoreAdd writes target.Name without ?? "".
- DevCommands.Combat.cs:147 builds a creature guid from the literal 0x5000_0000_0000_0000 instead of EntityGuids (P7).
- ZoneIn.cs calls the session-only MarkClientIsReadyWireTiming from game code (Sessions lane: .Session.).
- The UnknownOpcode WorldEditing fallback (second 0C 01 test) can never fire; kept. InventoryHandler is the only non-static handler class. ZoneInHandler.Sychronization misspelt (kept for the golden).
- Telemetry trap: the new-form dispatcher runs before the telemetry pre-dispatch; a telemetry family with C>S models would skip the intercept (rule written into docs/packets/recipe.md).
- S0/S4 goal recordings were made with the item table empty (a path production never takes); re-recorded in 17b6c7c3 after the load-order fix. The golden harness should check load order.
- pack-terrain and merge-cel2 now default their output into Tests/Data/PacketDumps (a default run would break the parser golden); give them their own output folder.
- Gateway keeps its own hand-written ShowSystemMessage (GatewaySession.SystemLine); Gateway does not reference Protocol.
- Startup is stricter since S5: a missing or broken data/definitions stops the world (was: goals off with a warning). Public export must ship data/definitions.
- Review 3D (gate met with conditions): H-1 Achievements Template/Records goldens re-recorded in 17b6c7c3 (reason holds: items load before goals at HostedService start-up); M-1 ItemDefinitionBuilder.Items golden deleted inside S5 product commit fe88bece (login-list golden covers the data); M-2 five product commits fail HandlerTable_MatchesTheGolden until the recording commit after them (1bdadbc1, 4242b0e3, bd989f7c, 7ac97985, 64b029ee). Handled in the pre-Phase-4 fixups.


## L167 Rewrite Phase 4 wave A findings (2026-11-13, branch `rewrite` at 4339a9cb; none fixed in behaviour)
- FriendMessage is sent as Friend 0x4D sub 8; the 0.695 coverage table lists FriendMessagePacket at sub 0x0. Which sub the client dispatcher uses is unproven.
- coverage-695.md lists every Groups class under sub 0x1/0x2 (wrong); the real subs come from the server code. The server answers GetGroupInfo with sub 0xE; the client's reply class is sub 0x19.
- A Friend/Groups packet without a sub byte is now dropped with a ShortHeader warning (malformed only). The social service relays group member records unvalidated.
- Groups AddGroup record: u8/u8/string/u32 between leader and member list may be the flags (+0x20) and description (+0x28) of the client's group record; kept as Unknown1-4.
- PlayerTitle Add is sent as 0x94 sub 1; the client table says sub 3. If the client uses 3, new titles show only after relog. The client sub table lacks the server's real S>C subs for 0x6D, 0x94 and 0x92 0xB.
- Membership.Tell -> StoreBundles.Refresh throws ArgumentNullException without SharedConfiguration; the store catalogue then stays cached. TrackerUpdate ignores the client's record count. goal-tiers.json and achievements/tiers.json can drift apart; npcQuestIds is a second copy of the NPC-quest goal ids; a repeated goal id silently keeps the last record.
- Recipe 0x42 subs 2/4/5 S>C unnamed; RecipeSalvageInfoEntry fields and the trailing u64 of sub 7 unknown; NullReferenceException in Crafting.HandleStart / salvage when tables are not loaded. SetAutoResupply doc calls ItemUpdate "ClientUpdate 0x0F" (it is sub 0x3).
- Gathering.Node's ILiving Health/IsDead count hits for trees and plants, not life; the first system reading nodes through ILiving will misread them. S6 tables are shared per definition snapshot; an in-place change leaks to everyone.
- Props.SendText answers a visitor with the owner's sign text (saving still refused). Props.TeleportEffect / ManagedTeleport parse L11's raw bodies. No golden for EditSettingsReply with settings or the saved/clamped branches of 0xFD behaviour 2. On the 4 approved malformed 0xED sweep rows the label is no longer hidden (strict read fails before the handler).
- S10 on malformed client tables: no/partial header gives no rows; an unreadable RefItemQuality cell is skipped; thousands separators no longer accepted (shipped files are well-formed).
- Data JSON keeps 59 itemName client-text values (fireworks-kinds, design-aliases keyed by name, barren-recipes) - decide in S11 lint.
- Review medium: lenient request models (Prop, Chest, LootPinata, 0xFD, Achievement, FirstTimeEvent, PlayerTitle, GroupJoinRequest) write the full layout even when Truncated, so Write does not mirror Read on short bodies (no run-time effect; matters for W3.7 conformance).

## L168 Rewrite Phase 4 wave B findings (2026-11-14, branch `rewrite` at 8681c5da; none fixed in behaviour)
Full lane reports are kept with the private rewrite notes (lanes L1a L5 L3 L4 L2 L6 L7 L8, merges, review).
- **Sub tables:** Claims 0xF9 sub 0x10 ResultResponse and sub 0x3 S>C, and InGamePurchase 0x45 Player Studio subs 0x2E-0x44 are real but missing from the 0.695 packet-id table (client-subs-695.tsv also lacks 0x45 0x2F C>S / 0x44 S>C). Claims 0x23 ClaimRequestMoveItemToPlayer is C>S (packet-owners says S>C); 0x20 RequestUpkeepManagmentData is C>S with a reply. Fotomat 0x98 is declared U8 sub but both sides read an i16.
- **Friend/Groups:** FriendMessage sub 8 vs coverage 0x0; Groups coverage subs wrong; GetGroupInfo 0xE vs 0x19; AddGroup Unknown1-4 may be flags/description; many Unknown fields (FriendUpdateExtraInfos strings, GroupMember Unknown0-17, GroupInviteToGroupContent tail).
- **Possible hang (old behaviour):** selection / off-grid paste walks trust a forged PropData count (`for (uint i...) SkipPropData`), and SkipPropData's `(int)uint*16` can wrap backwards inside the body; one forged packet can keep the world thread busy. Bound the count in Part 2.
- **Construction:** the PropData encoding the client sends in Copy/selection is not traced; ApplyDiff's 25 header bytes and the site u64 (+0xc0) undecoded; terrain-writing goldens leak edits into later goldens on the same zone (each needs its own zone); BuildingClipboard oversized-selection branch is unreachable; Commerce / DesignMaterials caches are never reset (order dependence); TemplateBasicData may need three list counts (U-DC1); Palette Create/Delete get no reply; VeinOverlay material filter always empty.
- **Economy:** Vendors.ResetForTests does not clear listings; commerce market cache never reset; Commerce.CheckProduct reads at most 16 items but takes n from the wire (n > 16 reads the gallery byte and headline from item bytes); AccountStore 0x39 list layouts undecoded (sent empty); a duplicate PropCategory id throws in Store.Everything; RatingBroker's 1 MB AddVote cap is gone (malformed only); Rating 0x18 parsed twice until L1b moves IWorldChannelService onto models.
- **Games:** IgGeneralSetting MIN/MAX_NUMERIC read as int (float settings' slider range 0); IgPropRoles PROP_ROLE_TYPE tested == 1 while other flags use != 0; InstancedGame sub 0x17 UpdatePlayerFlags never sent; 0x10D sweep never reaches real handling (EnsureLoaded throws without SharedConfiguration).
- **Items/Progression/Props:** GameTables facade is strict (missing file throws; was null) and loads PropDefs/Recipes a second time beside GameTableManager; exception type in tests changes NullReference -> ArgumentNull when a caller moves (dev-command goldens at risk); DefinitionSchemas exporter drops value-type nullability; S6 kinds keep English `note` text and game names under `name` keys (storage-expansions, biome-plants, biome-trees) - S11 lint; Gathering calls DefinitionStore.Derived per cell; plant nodes not generated since 2016-03-21; Achievements trackerGoalsByItem never reset; Props.SendText answers visitors without a permission check; LootChests.cs:113 CS0675.
- **Tooling:** lane_check reads committed changes only; `--record` does not prune stale packet-owners files-column paths; recipe tells lanes to re-record core Golden/Parser/PacketDumps.txt (no exception); README.<lane>.md / <lane>-* goldens in shared folders not tied to lanes; Golden/Definitions/Tables has rule `*`; ModelRoundTripTests.LenientModels is core-only and models whose populate step throws are skipped uncounted; RawEntryPoints IsForwardedSource matched by parameter name only; bool-flag models (ToolActivate) write 1 for any non-zero flag; buildq polling unfair (queue order); verify.sh resets the worktree before taking the lock; TaskStop doesn't stop a script waiting in buildq.


## L169 Rewrite Phase 4 wave C findings (2026-11-14, branch `rewrite` at 6ff10281, 6094 tests; none fixed in behaviour)
Full reports are kept with the private rewrite notes (core step 2, lanes L1b L12 L9 L10 L11 + finish L6 L5 L3 L2 L7 L8, merges, review).
- **Sub widths / tables:** Fotomat 0x98 declared u8 but read as i16 (u16 would change well-formed sweep rows, so kept); Projectile 0xEE needs u16; PreferencePacket 0x03 is a u32 kind (width None); ArtData 0x116 is sent with no sub byte; Skill 0xBC body starts 05 02 (width?); Teleport subs 0x1 / 0xC and the Teleport / WarpNetwork families are missing from the client id table; SetLocale 0x5B is C>S (owner table says S>C); packet-owners Claims 0x23 / 0x20 directions wrong, and LanesTests treats "-" as a wildcard; PlayerUpdate 0xF row given for SafeEject, which sends 0x51.
- **Social:** Guilds.guildOf not reset between tests; GuildService uses the real clock; with the social service remote an unreadable guild body is now dropped in the zone; GuildData / GuildRecord / GuildUpdateRank lists untraced (sent empty, models refuse non-empty); many Unknown guild fields (bools +0x80/+0x81, GuildMotdUpdate u64); UpdateRank permission count > 64 misreads; InviteReply ignores the invitation id; Notifications subs 1 / 2 untraced; Trade item update last bool and several Chat fields open; unreadable Chat no longer uses a flood-guard token; Chat.cs and ChatService keep separate room rules; BlackList ClientTable skips comment / empty lines (old loader may not).
- **Npc / World / Combat:** lists the server never fills are sent empty and now refused non-empty on read (LightweightToFullNpc +0x28 / +0x168 / +0x2c8 / +0x298 / +0x278 / +0x2e0 / +0x150 Target; AddLightweightNpc customisation, attachments, two u32 lists, effect tags) - a live capture would show live's values (L85); pets never become full entities; creature MaxHealth is Kind.MaxHealth only; 0x5B LightweightToFullPc movement block (no length prefix) and its two nested sub-packets untraced; Landscapes.TravelTo / WarpNetwork.Enter throw without SharedConfiguration / PropDefs; ProceduralPlacement VoxelMaterials and WeaponInputs.Load ToDictionary throw on repeated / unreadable ids; AbilityParameterDefinitions unreadable StatMultiplier ids stored under 0; Encounter DetailsResponse RewardBundles carry 0 where the zone's carry 0xFFFFFFFF; StatNames / CharacterStats / ProjectileSpeed now parse with invariant culture.
- **Operations / Economy / Construction:** ProceduralDataMonitorUpdateResponse 0x10A nested lists untyped; zone-in loadout reader class unknown; Tail bodies remain in QuickChat, ActivityManager, Loadouts, Experience, Activity, ZoneCoordinateInfo, ClientSettings, WorldShutdownNotice, HudManager; remote commerce mode now drops short 0x32 / 0x34 / 0x35 / 0x36 bodies in the zone; TemplateProductCreate 0x30 tail undecoded; cursor relays' u32 header value meaning unknown; Claims 0x18 answer hand-written in three places.
- **Tooling / tests:** lane_check --record drops a move seen as delete+add; GoldenFolderTests and Lanes.Of give a new golden folder's README.md to the parent's majority lane / L1a; ZoneWire.Of<T> only knows legacy attributes; moving a no-sub legacy model removes its OpcodeCodecTests cases; [Obsolete] on a cross-lane member adds CS0618; a (Player, sub, byte[]) fallback counts as a raw entry; the ratchet does not count ZoneWire.Encode; FakeWorld sessions are not in PlayerManager (tick goldens silently empty without PlayersForTests); hand-written test tables with fake headers break silently under ClientTable<T>; MethodInfo.Invoke with WorldSession args not caught by TestSeamTests; `.gitignore` `gameData/` hides fixture folders of that name; in-house test framework lacks Record.Exception / Assert.IsAssignableFrom; incremental buildq runs report fewer warnings; a background `cmd &` inside Bash keeps its buildq ticket; agents deleted files in the shared session scratchpad (scratch must go to <scratch>/<agent>); one S10 fixture row (L10 Parlor CharacterCreatePresetDefinitions row 1) equals the real client row.


## L170 Rewrite Phase 5 run A findings (core step 3, L13 Command 0x1E, Track D) — 2026-11-14

Branch `rewrite` at 100a2df1 (6491 tests, forward and reverse). Full reports are kept with the private rewrite notes. Nothing below is fixed unless it says so.

**Core step 3**
- CharacterSelectSessionRequest 0xF6 stays legacy: the new form would lose the legacy trailing-bytes warning in the real client's sweep row. GatewayClient's two hand-built 0xF7 answers wait for W3.8 (GatewayServer does not reference Protocol).
- `Logout.Answer` wrote the session key as ASCII; the 0xF7 model writes UTF-8. Same bytes for the hex keys the login service makes, different for a non-ASCII key.
- Skill 0xBC has no client-side model; its u8 width rests on the server's own login bytes and the sub table.
- WorldSession now runs the legacy opcode decode (and allocates the body slice) for packets the new-form dispatcher also takes: a small cost per packet, no behaviour change.
- AbilityCastAttempt / PlayerUpdateRespawnWire not converted (no prepared code); left to L9 in wave D.
- Dead code: `BuildingClipboard.ReadSelection`, `TemplateInstances.DetailsBody`, `InstancedGames.RemovalBody`.

**L13 (Command 0x1E)**
- Admin command with a short body: the Error line no longer carries the exception text ("...failed: <hex> (the body ends early)"); chat line and log levels unchanged.
- A Command packet too short for its u16 sub is dropped by the dispatcher as a short header; the warning text differs and no sweep row covers it.
- The admin sweep has no rows for 0x3EA AddItem or 0x4FA VaultCollectionItemById; only the L13-Admin goldens pin their admin path.
- `CommandForceFriendRequest`, `CommandRemoveFriendRequest` and `CommandChatChannelRequest` strings lost the old 1 MiB limit (the length is still checked against the bytes left, so no practical effect).
- Main packet-owners rows 0x430 GotoWaypointRequest, 0x4EA SpawnProp and 0x27 sub 0x1 AbilityCastAttempt say S>C only; the client sends them.
- The dev command 'vault' default variant writes {u16 0, u64}, not the client's {u64} layout; `CommandInteractionVault` cannot express it.
- Still open from earlier runs: 0x24 RequestPlayerPositions throws NullReferenceException in the sweep world only; /random above int.MaxValue rolls outside the range; 0x4D InteractionClaim is in no client sub table; 0x4C and 0x5A have no names in the client id table; TeleportRequests does not answer every request in FakeWorld; "Unreadable command" Warn text changed for 0x43 / 0x47; ChatService's debug line no longer prints the read exception message.

**Track D (S7 = DB10, S8, DB9, D1)**
- Fixed in S7: WorldAdoption case C resume accepted only a history holding the baseline alone.
- D1 fixed two cross-world collisions: the duplicate-listing check (`Commerce.Products.cs:108`) and `Commerce.IsOnGallery`.
- With two worlds the D1 query filter (`CharacterContext.cs:144`) covers every world-process query on player_studio_product: account store, peer review (pending lists and the vote join) and the market lists hide other worlds' claim listings. Single world unchanged.
- With two worlds the realm-wide following digest (`ShowcaseFollow.cs:445`) lists only the running world's claim listings.
- `CommerceStore.cs:837` import from player_studio_product could copy `worldId` into `product.world_id`.
- Files mode: `ContentTables.SeedOverrideLootIfEmpty` now writes loot files built from the definitions (camelCase, every field, a `_meta`) instead of copying the shipped JSON. Same effective tables, different file text.
- Database source: a content/loot override file added after the import still wins in `ReadMergedJson` and shadows the definition rows; `loot reload` does not pick up database edits (restart needed); a part-way import failure leaves the kinds already patched and does not retry.
- The definition tables have no CHECK (JSON_VALID); a bad hand-edited row is refused at load with an error naming the kind and row.
- Wiki: `Database-World.md` and `Database-Documentation.md` stay stale until DB12 points `tools/wiki_reference.py` at the Database.World snapshot; its admin slash-command checks broke when L13 deleted the sub constants (30 findings).
- The rebased Track D commits e8864f1e..7f8c4be8 were never tested one by one (Phase 6 per-commit check must include them).

**Process / tooling (review 2)**
- The L13 and Track D blocks were left in `lane-exceptions.tsv` after their merges (blocks wave D).
- `lane_check`: `record()` does not rename or prune `lane-exceptions.tsv` rows; `check_block` ignores `LENDS_LANE_FILES` for other lanes' lowered ratchet lines; `pair_moves` pairs a delete and an add by file name only, across folders.
- `Golden/Sweep/Admin/0x001E-CommandBase.txt` is core-owned but only the Command lane changes it.
- Inventory 0x2D sub 0x18 (sent at `ZoneIn.cs:172`) has no owner row and no model.
- `AdminMonitor.cs:112` encodes the monitor body to compare it, then serialises the model again (two encodes per push).
- Stale docs: recipe.md:225-232 (Command "until step L13"), FriendHandler.cs:9 cref to the deleted `CommandHandler.HandleCommand`, CommandHandler.cs:2/:115, docs/gameplay.md:768/:1154 and docs/docker.md:138 (loot path now `data/definitions/loot`), refactor-plan.md:398.


## L171 Rewrite Phase 5 run B findings (core step 4, wave D1/D2/D3) — 2026-11-15

Branch `rewrite` at 94a63b40 (6741 tests, forward and reverse, GOLDEN_RECORD clean). Full reports are kept with the private rewrite notes. Nothing below is fixed unless it says so.

**Core step 4**
- Item 8 (Files-mode seeded loot text) not restored: the pre-S8 loot text is no longer shipped anywhere; new worlds get definition-built loot files (same tables, different text). Documented in docs/docker.md.
- data/definitions/manifest.json regenerated with all 53 kinds, so its baseline version changed: check the Database-source upgrade path at deploy.
- Two worlds (pre-existing, same as before Phase 5): with IgnoreQueryFilters, `RemoveProduct` / `UpdateProduct` (Commerce.Products.cs:163-171, :208, :237) on another world's claim listing run `MarketChanged` / `Contests.Withdraw` / `EntryDescription` on this world's cache with the other world's claim id.

**Behaviour / logging changes on malformed input (wave D)**
- PreferencePacket 0x03: a body under 8 bytes now throws in `PreferencePacketClientXml` and logs W1 where it was a quiet debug line; the read fails before the old `characterId == 0` return. 256 sweep rows changed (L10, 7fc0b1c5) with no recorded approval. Fix planned in Phase 5 run C (lenient model).
- Claims 0x43 bodies of 8-11 bytes are ignored quietly (before: thrown); the trailing u8 of 0x43 is never read.
- A packet with no sub byte is now dropped with the short-header warning for 0xF4, 0x98, 0xDC, 0x32, 0xA0, 0xDD and 0xB5 (the 0xF4 and 0x98 commits do not list it). The sweeps have no short (1-63 byte) or sub-less rows, so such changes go unseen.
- Remote ContestSubmit warns (W1) where it dropped silently; the Target fallback debug line is under TargetHandler's logger; "Received Zone packet" text differs on the new-form path; contestenter / mailpacket / ratevote / propmove no longer round-trip lone surrogates through UTF-8.
- Internal world-to-commerce PortraitDataRequest frame now starts with `SubHigh` (RemoteCommerceService.cs:1048, PortraitService.cs:51): mixed old/new world and commerce versions would misread it (release note).
- `Landscapes.Capture` throws InvalidOperationException if the constant 406 capture fails to read (cannot happen in practice).

**Left open after wave D**
- L10 D3 item 2: `PlayerUpdateRequests.cs` (SetEnabledRequest / RawRequest) is dead, but deleting it removes a line from L3's handler-table slice; patch kept with the private rewrite notes (applied in core step 5).
- `Encounters.Handle(Player, ushort, byte[])` still serves subs with no model; `PlayerUpdateLoading.LeftLoading(byte[])` still called by two tests; `ClientPcDataRequest` dead; `SubRequest8/16/32` and `InformationalMessage` have no subclass left; every `SubWidths` array is empty.
- KeepAlive 0x63 legacy; ClientLogout 0x14 width should be None; `HandlerLocationTests` refuses an empty allow-list (CharacterSelectHandler.cs cannot leave); owner-row directions for 0x10, 0xC3, 0xCB subs 2/3 and 0xDD sub 4; telemetry families leaving the intercept need sweep approval; `ClientBeginZoningLegacyRead` needs 0x23 sweep approval.
- Raw-site ratchet misses fully qualified `new LandmarkEmulator.Shared.Network.GamePacketWriter(` / `GamePacketReader(` constructors (DevCommands.Building.cs:309, DevCommands.Commerce.cs:157, DevCommands.Items.cs:309/314, DevCommands.Social.cs:30, Gathering.cs:446, DevCommands.Debug.cs:152, PortraitService.cs:49); the raw-packet-sites header line for 'vault' is wrong as a result.
- About 54 rebased lane commits behind the D1/D2/D3 merges were never built one by one (3 sampled: green); two merge messages cite pre-rebase hashes (a647244e, facfc496).
- Player sweep: Game/Economy/Gallery.cs still has 2 type swaps.
- Admin sweep has no rows for 0x3EA AddItem and 0x4FA VaultCollectionItemById (the deleted AdminSubs was the only code naming them as admin subs).
- `SafeEject`'s static `reset` is not in `ResetForTests`; packet-owners gives 0x26 sub 0xF to L11 but no L11 site sends it; the 0x2D/0x18 bool's client effect is not traced; SetSpeechPack / GetSpeechPackList have no SpeechPackListPacket answer; FotomatAppearance does not model its two lists; RewardBundles icon/name 0 vs 0xFFFFFFFF in the broker.
- Test tooling: `TerrainStoreTests.VoxelOwnership_Flush_ClearsDirtyIndex` leaks a `lmemu-ownership-dirty-*` folder per run (1281 in the temp folder; fixed in core step 5); the runner's `Assert.Equal` compares `List<byte[]>` by reference; no `Assert.ThrowsAny`; a buildq run stopped while waiting can orphan and keep its ticket; an incremental buildq says "0 of 26 projects compiled".
- Stale comments: listed per file in the private wave D report (D3 merge report findings 7-13, review 2 L1/L2). Code-shape cleanups (Claims.HandleRequest default-only switch, TeleportQueueRequest bool, Props.PlayTeleportEffect fold) are left for Part 2.


## L172 Rewrite Phase 5 run C findings (core step 5, W3.2-W3.8, Bases, W3.4, W3.6, W3.5, P6, H7b, docs) — 2026-11-15

Branch `rewrite` at c0e1be3b (8392 tests, forward and reverse). Full reports are kept with the private rewrite notes. Nothing below is fixed unless it says so.

**Kept on the old path (would change well-formed sweep rows)**
- Telemetry families (CommerceSessionRequest 0x77, WallOfData 0xCE, ClientLuaMetrics 0x8B, SocialShare 0x104, ItemReview 0x10B) stay on the telemetry intercept: leaving it adds the dispatcher's "Received Zone packet" debug line to well-formed rows (D1 -> D2), and malformed rows go to W1.
- Three legacy client readers stay: InitializationParametersLegacyRead (0x9F) and ReferenceData ItemClass / ItemCategoryDefinitions LegacyRead (0x2F subs 1, 2); retiring them changes the well-formed zero4 rows. They keep the legacy `[ZoneMessage(opcode)]` form, the legacy factory table and `HandleZonePacket` alive.
- The world server's legacy handler table is always empty now (`clientMessageHandlers`, `GetZoneMessageHandler`, the lookup in `HandleZonePacket`, `ZoneMessageHandlerAttribute.Opcode`); the prependSize machinery has no user (`ZoneMessageAttribute.PrependSize`, `LegacyEntry.PrependSize`, the ZonePacket prepend branch, `HasPrependedSize`, `MovementFanout.cs:70`). Removing them changes IL: Part 2.
- `ZoneMessageOpcode` cannot shrink while decode classification uses `Enum.IsDefined`; unused `PlayerUpdateLightweightToFullPcWire` (0x26005B) and the typo `PlayerUpdateDyanmicInteractionFlagging` (0x26006B00).
- PlayerUpdate 0x26 has no `[ZoneFamily]` class: unknown subs still go through the legacy codec.
- 0xF6's u32 0xFFFFFFFE is never read, so every real logout to character select logs a trailing-bytes warning; all 0xF6 sweep rows show a NullReferenceException in the sweep world (pre-existing).

**Behaviour leads**
- `ArtTints.Build` now parses ArtTints.json with Newtonsoft into int properties inside a `Lazy`: a hand-edited file with a value above int.MaxValue or a null string throws on every first ClientIsReady and disconnects the client (old code wrapped to u32 / wrote ""). Shipped file identical (SHA-256 pinned).
- Movement: malformed client frames are relayed as they came (a 4-byte type-2 frame, an unknown type 7 with trailing bytes); `GamePacketWriter.WriteUIntWith2BitLength` goes through `MathF.Round` on a float, so values above 2^24 lose low bits (0x7F, 0x5B, every 2-bit-length writer); `MovementFrame.TryReadState` throws IndexOutOfRange on a type-0 body ending right after its 20 values, after LastFullMovement and velocity were set; `LightweightToFullPc.ModelId` is set but never written.
- Per-viewer relay encode: `ZonePacket.Of` builds a 2-byte header per viewer plus an `Enum.IsDefined` box; the gateway path builds the header per item (was once per flush). No allocation test covers it (`TheRelay_AllocatesNoMoreThanBeforeTheCodec` stops at the viewer's queue).
- Gateway: `GatewaySession.HandleGatewayCommand` reads at most 8 args by hand (CommandStringCommand reads 16, strict); the gateway now builds the Protocol registry on first command list / system line (one-time reflection scan); `GatewayClient.RelogAnswer(null)` throws ArgumentNullException (was NullReferenceException); readable replies (CharacterCreateReply, CharacterLoginReply, CharacterSelectInfoReply, LoginReply, LoginReply_9, ServerListReply, TunnelPacketServerToClient) stay in the login receive tables; `NameValidationRequest/Reply.GetSize` count UTF-16 chars.
- Log text changed for families on new-form models (KeepAlive, ClientLogout, 0xF6, server models): "Received Zone packet X sub 0x0", "Failed to read entire contents ... {type name}"; line counts per level unchanged.
- 0x9C SocialProfile declared U8 but the 0.695 reader takes an i16 sub (same reader as 0x9B); its sub table lacks S>C 0xA, 0xB, 0xC (the trace lists them one lower under 0x9B as jump-table indexes).
- Client coverage at H7b: 179 of 500 client packets not answered (77 reach a family fallback, among them 29 Command 0x1E and 8 Recipe 0x42 subs; 102 in families nothing reads, e.g. SocialProfile 0x9C, Weapon, Vehicle, Lobby 0x67, RepeatingActivity 0x8D, CoinStore 0x9E, Requisition 0x6E, Leaderboard, Quest, MiniGame; PlayerUpdate subs 0x61, 0x68, 0x6D, 0x6F, 0x70, 0x7B). LandmarkEmulator.Tests/Architecture/client-coverage.txt is the list for future handler work.
- Skill 0xBC sub 5 keeps its 692 captured bytes as Tail; the three ReferenceData models keep records as raw bytes.
- `Tests/Data/client-subs-695.tsv` says S>C for 0xDD sub 4 (wrong: taken from an inline reader; the client also writes it).
- docs/protocol.md 1.6 row 9: how the 0.695 reader reads the nested `26 00 53` inside LightweightToFullPc is still not traced.

**Tests, tools, process**
- ZoningGoldenTests depend on test order: run alone, 4 of 13 fail (WorldNameId 560912 default vs 560916 from a WorldConfig another test leaves set; Body-406 at 0x40, World-Rezone at 0x5E); the recipe recommends filtered recording, which would record wrong bytes. `Landscapes.ResetForTests` should reset `worldNameText` / `worldId`.
- W3.7 conformance: the 7 shipped dumps round-trip byte for byte; PropTints.bin starts at the sub (no 0xED 00 header) so it shows as unknown; the private live pcaps were not run through `conformance <capture>` (no capture outside the main worktree); C>S models have no live conformance check.
- `lane_check --record` overwrites a moved file's row with the `--lane` value (W3-8 merge fixed L12 by hand); `ratchet_key` reads the count from the last word, which breaks on allow-list lines with a reason after the count; the raw-site scan misses target-typed `new(...)`; `player_facade.py --check` exits 1 on a no-op; `split_devcommands.py --check` refuses (one-shot job done); `il_hop.py` does not re-count switch targets and compares only WorldSession / Player; the test runner's Assert.Empty message shows only about 64 items.
- Rebased lane commits were never built on their own (wave D 54, run C 18); commit messages d601dc33 / bad0f0fb / 67565a95 cite pre-rebase hashes.
- Docs: `wiki/Code-Style.md:17` and CONTRIBUTING.md:35 still teach `[ZoneMessageHandler(ZoneMessageOpcode.X)]` (no longer compiles); README.md:227-228 calls Protocol / Definitions "new"; CONTRIBUTING does not link docs/packets or docs/definitions; 48 definition fields have no doc comment; handler names off-convention (HandleClientLog, HandleKeepAlive, HandleRespawn, ZoneInHandler.Sychronization).
- Export decisions: data/WeaponAnimationClasses.txt is a client table tracked in git (since before the rework); data/definitions keeps 59 allow-listed client-text values (fireworks / design-aliases / barren-recipes itemName) and other game-name keys (creature, title, world) the lint does not cover; docs/packets repeats struct offsets and about 15 `trace/0695` paths from existing code comments; about 1050 committed files already carry client function addresses (run C added 6 new ones; see the Phase 6 fix step).
- Out of repo: `re/server/deploy.sh:19` and `world2.sh` back up only `lmemu_world_dev` / the old names; after the first rewrite deploy they must back up `lmemu_world_<WORLD_ID>`. DB13 must check that no non-empty `lmemu_world_<id>` exists before the legacy move, or the old data is silently left behind.
