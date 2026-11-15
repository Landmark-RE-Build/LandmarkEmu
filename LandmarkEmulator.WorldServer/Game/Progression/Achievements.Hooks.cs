// Achievements.Hooks.cs: part of the partial class Achievements (main file: Achievements.cs).
//
// What game systems report and the objectives it counts: harvesting, recipes, building, groups, biomes visited, site
// mode, UI events, props placed and tinted, crafting, kills, trades, likes, site visits, scans and designs placed, with
// the objective ids they use.

namespace LandmarkEmulator.WorldServer.Game.Progression
{
    public static partial class Achievements
    {
        /// <summary>Getting Started goals and objectives counted by the hooks below (TASKS 5.5; texts 576227-576239).</summary>
        private const uint PropsToYou = 480, TrackPropsToYou = 1322, PlaceCampfire = 1315,
            LikeGallerySite = 1307, TravelToPlayerSite = 1308, FireGrapple = 1309;

        /// <summary>
        /// Cry Havoc!: "Place a campfire [5] for out-of-combat healing. Extra campfires can be crafted in the Lumen
        /// Station." (1315, required 0 in the capture → 1). A Cozy Campfire was placed (Consumables).
        /// </summary>
        public static void CampfirePlaced(Player session) => Progress(session, PlaceCampfire);

        /// <summary>
        /// Getting Around: "Visit a Build Site that is published in the gallery. and use the claim banner to give them a
        /// 'Like'" (1307). A Like counted for another player's site (Ratings): since 2026-10-16 only sites published to
        /// the gallery can be liked at all (Store.Gallery lists only those; TASKS 6.43), so every counted Like is one.
        /// </summary>
        public static void LikedSite(Player session, ulong claimId)
        {
            if (WorldChannel.WorldChannelServices.Commerce.IsOnGallery(claimId))
                Progress(session, LikeGallerySite);
        }

        /// <summary>
        /// Getting Around: "Use the Travel menu to visit another player's build site." (1308). The player travelled to
        /// a build site that isn't theirs (the gallery's Visit).
        /// </summary>
        public static void TravelledToSite(Player session, ulong claimId)
        {
            if (Claims.OwnerOf(claimId) != session.PlayerGuid)
                Progress(session, TravelToPlayerSite);
        }

        /// <summary>
        /// Getting Around: "Ensure you are NOT in build mode or combat, then fire your grappling hook [Q] at your mouse
        /// cursor position" (1309). The grappling hook was fired (HeroicMovement 0x105 sub 1); the client fires it only
        /// outside build mode and combat (inferred from the objective's wording), so every fire counts.
        /// </summary>
        public static void GrappleFired(Player session) => Progress(session, FireGrapple);

        /// <summary>Objective ids the server counts. Names are the client's objective texts.</summary>
        public const uint UndergroundAdventure = 1319;
        /// <summary>Becoming a Luminary: visit a landscape without "Pioneer" in its name.</summary>
        public const uint VisitNonPioneer = 1318;           // Becoming a Luminary: travel to an Underground Adventure
        private const uint AxeTutorial = 741, PickTutorial = 742; // Getting Around: harvest 25 wood / 50 ore, gems, stone
        private const uint AxeLifetime = 1122, PickLifetime = 1119;
        /// <summary>630 I Feel the Earth ...Move (a tier with no capture record, Achievements.Tiers.cs): objective id inferred.</summary>
        private const uint PickLifetimeTier2 = 1120;

        /// <summary>
        /// Items from an axe or pick swing: wood counts for the axe goals; ore, gems and uncommon stone (anything but
        /// dirt, sand, stone and ice) for the pick goals; each material for its own "harvested" objective.
        /// </summary>
        public static void Harvested(Player session, uint item, uint count)
        {
            if (woods.Contains(item))
            {
                Progress(session, AxeTutorial, count);
                Progress(session, AxeLifetime, count);
            }
            else if (!commonGround.Contains(item))
            {
                Progress(session, PickTutorial, count);
                // 630 counts only once 629 is complete (unlocked); counted first, so the swing that completes 629
                // doesn't count for 630 too (as ProgressByText).
                Progress(session, PickLifetimeTier2, count);
                Progress(session, PickLifetime, count);
            }
            uint objective = harvestObjectives.GetValueOrDefault(item);
            if (objective != 0)
                Progress(session, objective, count);
            DailyGoals.Harvested(session, woods.Contains(item), commonGround.Contains(item), count);
            // 13 Apr 2016 (P4559): harvesting dailies count for everyone who receives a share of the harvest
            // (TASKS 6.55). The receivers are the party members Gathering.GiveHarvest shared this harvest with (the same
            // Groups.NearbyMembers call and range); each counts the same amount for their own daily. Only the dailies:
            // the note names no other goal, so the achievement objectives above stay with the gatherer.
            foreach (Player member in Groups.NearbyMembers(session, Gathering.PartyShareRange))
                DailyGoals.Harvested(member, woods.Contains(item), commonGround.Contains(item), count);
            // The objective counted by id above has this very text for most of those items (1133 "Stone harvested" for item
            // 46 Stone, 1148 "Plain Wood harvested" for 71 …): it must not count a second time by its text, which made
            // This Stuff is EVERYWHERE / What About Teak? (and Obtain ...ium? where the ore's name matches) advance twice
            // per harvest (bughunt-combat.md B3).
            ProgressByText(session, ItemName(item) + " harvested", count, except: objective);
        }

        private static string ItemName(uint item)
            => Inventory.ItemDefinitionManager.Get(item) is { } d
                ? LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId) ?? ""
                : "";

        /// <summary>
        /// A recipe was learned (from a recipe item): "&lt;output&gt; recipe unlocked" and the recipe item's own name
        /// (collection goals such as "Recipe: Dust Devil Mote Emitter").
        /// </summary>
        public static void RecipeLearned(Player session, uint recipeItem, uint outputItem)
        {
            ProgressByText(session, ItemName(outputItem) + " recipe unlocked");
            ProgressByText(session, ItemName(recipeItem));
        }

        /// <summary>
        /// A prop recipe was learned (a "Recipe:" item that teaches a prop, RecipeBook.LearnProp / TeachPropOf; TASKS
        /// 5.7): the recipe item's own name (Recipe Discoveries, e.g. "Recipe: Dust Devil Mote Emitter") and
        /// "&lt;prop item&gt; recipe unlocked" (Fit For A King "Regal Fireplace recipe unlocked", Winter is Coming...). The
        /// prop item is named by the recipe item without "Recipe: " and by the items that place the prop; each distinct
        /// name counts once.
        /// </summary>
        public static void PropRecipeLearned(Player session, uint recipeItem, uint propId)
        {
            string recipeName = ItemName(recipeItem);
            ProgressByText(session, recipeName);
            // Recipe Discoveries records whose objective text is not the recipe's name ("Recipe: Apples" 913 →
            // objective 1575 "Recipe unlocked"): the goal named like the recipe item counts (TASKS 5.10).
            RecipeGoalByName(session, recipeName);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const string prefix = "Recipe: ";
            if (recipeName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                names.Add(recipeName[prefix.Length..].Trim());
            foreach (var item in Inventory.ItemDefinitionManager.ItemsForProp(propId))
                if (ItemName(item.Id) is { Length: > 0 } name)
                    names.Add(name.Trim());
            // Goal texts put the qualifier first: "Table (Small Round Regal)" → "Small Round Regal Table recipe unlocked",
            // "Rug (Large Rectangular)" → "Large Rectangular Rug", "Shag Rug (Sliding)" → "Sliding Shag Rug" (TASKS 5.10).
            foreach (string name in names.ToList())
                if (Reordered(name) is string turned)
                    names.Add(turned);
            ProgressByTexts(session, names.Select(n => n + " recipe unlocked"));
            // "<creature> unlocked" (The Bigger They Are, Furry Woodland Creatures, Scalewind Squared, I'm NOT the Tin
            // Dog, Night and Day: 18 objectives, e.g. "Magma Giant unlocked"): the creature prop's recipe item
            // ("Recipe: Magma Giant" 3641 → prop 2483) was used. No other objective text ends in "<prop name> unlocked".
            ProgressByTexts(session, names.Select(n => n + " unlocked"));
        }

        /// <summary>
        /// Voxels built: "Blocks placed", "&lt;material name&gt; blocks placed", and the biome goals ("Blocks placed in old
        /// growth forests" / "volcanic areas") for where the builder stands.
        /// </summary>
        public static void BlocksPlaced(Player session, string materialName, uint count)
        {
            Progress(session, PlaceBlocks, count);   // Building Block Basics "Place blocks" (Achievements.Tutorial.cs)
            ProgressByText(session, "Blocks placed", count);
            if (!string.IsNullOrEmpty(materialName))
                ProgressByText(session, materialName + " blocks placed", count);
            int biome = TerrainMaterials.BiomeAt(session.Position, session.ZoneId);
            if (biome is 50 or 72 or 75)
                ProgressByText(session, "Blocks placed in old growth forests", count);
            else if (biome == 47)
                ProgressByText(session, "Blocks placed in volcanic areas", count);
        }

        /// <summary>Voxels taken down by building tools: "Blocks removed" and "&lt;material name&gt; blocks removed".</summary>
        public static void BlocksRemoved(Player session, string materialName, uint count)
        {
            Progress(session, DeleteBlocks, count);  // Building Block Basics "Delete blocks" (Achievements.Tutorial.cs)
            ProgressByText(session, "Blocks removed", count);
            if (!string.IsNullOrEmpty(materialName))
                ProgressByText(session, materialName + " blocks removed", count);
        }

        /// <summary>"Group joined" (So Happy Together).</summary>
        public static void GroupJoined(Player session) => ProgressByText(session, "Group joined");

        public static bool IsFungus(string creatureName)
            => creatureName.Contains("Fung", StringComparison.OrdinalIgnoreCase) || creatureName.Contains("Mushroom", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// "You Can Kill Those Things" (objective "Dispatch explode-y mushrooms"): a Fiery Fungus died near the player,
        /// whoever or whatever killed it (it counts any Fiery Fungus that dies near you, P5753, 7 Jun 2016).
        /// </summary>
        public static void FungusDied(Player session) => ProgressByText(session, "Dispatch explode-y mushrooms");

        /// <summary>
        /// Player moved (position update or server teleport): when the biome under them changes (one lookup in the
        /// client's biome bitmap), counts a visit to it. Nothing is sent unless its visit objective is active.
        /// </summary>
        public static void Moved(Player session, System.Numerics.Vector3 position)
        {
            DailyGoals.Moved(session, position);
            PropLimits.Moved(session, position);
            int biome = TerrainMaterials.BiomeAt(position, session.ZoneId);   // that landscape's biome bitmap
            lock (sync)
            {
                if (lastBiome.TryGetValue(session.PlayerGuid, out int last) && last == biome)
                    return;
                lastBiome[session.PlayerGuid] = biome;
            }
            if (biomeObjectives.TryGetValue(biome, out uint objective))
                Progress(session, objective);
        }

        /// <summary>
        /// A build site switched mode (F5). Play: "Switch your Build Site to Play Mode" (747); Edit: "Return your site
        /// to Edit Mode" (1317). Only active objectives count. 838 ("…enable Play Mode [F5] on your site once again, and
        /// defeat the Barren Flameblades!", 2 times) is counted by the Flameblade kills (<see cref="Killed"/>), not here:
        /// the count is the two Flameblades the goal had the player place (goals audit 2026-10-16).
        /// </summary>
        public static void SiteModeChanged(Player session, bool play)
        {
            if (play)
                Progress(session, 747);
            else
                Progress(session, 1317);
        }

        /// <summary>Cry Havoc!: "…enable Play Mode [F5] on your site once again, and defeat the Barren Flameblades!" (838, 2).</summary>
        private const uint DefeatFlameblades = 838;

        /// <summary>"Close build mode [Tab] and equip your weapon".</summary>
        public const uint EquipWeapon = 1272;

        /// <summary>UI event 2: BuildModeWidget opened (Tab).</summary>
        private const uint BuildModeOpened = 2;
        /// <summary>"Press [TAB] to open Build Mode while on your Build Site".</summary>
        private const uint OpenBuildModeOnSite = 728;

        /// <summary>
        /// The client reported a UI event (UiBase 0x17 {u32 event}): a window opened, a mode switched. Counts the
        /// objective waiting for it, if any.
        /// </summary>
        public static void UiEvent(Player session, uint eventId)
        {
            log.Debug($"{session.CharacterName} UI event {eventId}.");
            TutorialUiEvent(session, eventId);   // Blocks tab, Fine Tuning paste options (Achievements.Tutorial.cs)
            if (uiObjectives.TryGetValue(eventId, out uint objective))
                Progress(session, objective);
            else if (eventId == BuildModeOpened && Claims.IsOnOwnSite(session))
                Progress(session, OpenBuildModeOnSite);
        }

        /// <summary>Item 3162 Barren Flameblade, a creature prop: "Place the Barren Flameblade character" (Cry Havoc!, 2×).</summary>
        private const uint BarrenFlamebladeItem = 3162, PlaceFlameblade = 745;
        /// <summary>Item 3760 Dungeon Builder's Starter Set: "Craft the Dungeon Builder's Starter Set" (Cry Havoc!).</summary>
        private const uint DungeonStarterSetItem = 3760, CraftDungeonStarterSet = 744;

        /// <summary>Props To You: "Tint your Simple Stool using the Build Mode Tint tab".</summary>
        private const uint PlaceSimpleStool = 1310, TintSimpleStool = 1312;

        /// <summary>
        /// The player tinted one of their props (build tray tint tab) with the tint <paramref name="alias"/> (a
        /// GlobalTint_* alias of the prop tint palette; empty when not known): Props To You's stool, "Props tinted" (Just
        /// Like Crayons!, 5) and the colour goals (<see cref="ColourTinted"/>, Achievements.Triggers.cs).
        /// </summary>
        public static void PropTinted(Player session, uint propId, string alias = "")
        {
            if (simpleStools.Value.Contains(propId))
                Progress(session, TintSimpleStool);
            ProgressByText(session, "Props tinted");
            ColourTinted(session, propId, alias ?? "");
        }

        /// <summary>A prop was placed for the first time.</summary>
        public static void PropPlaced(Player session, uint propId)
        {
            // "<prop> placed" goals (e.g. "Padded Sofa placed"), named like the items that place the prop, with the
            // goal texts' word orders and plurals (PlacedNames, Achievements.Triggers.cs: "Rug (Large Rectangular)" →
            // "Large Rectangular Rug placed", "Mug" → "Mugs placed").
            ProgressByTexts(session, PlacedNames(propId).Select(n => n + " placed"));
            PlacedTriggers(session, propId);
            TutorialPropPlaced(session, propId);   // Getting Crafty: the Replicator (Achievements.Tutorial.cs)
            if (simpleStools.Value.Contains(propId))
                Progress(session, PlaceSimpleStool);
            else if (placeObjectives.TryGetValue(propId, out uint objective))
                Progress(session, objective);
            else if (propId != 0 && Inventory.ItemDefinitionManager.Get(BarrenFlamebladeItem)?.PropId == propId)
                Progress(session, PlaceFlameblade);
        }

        /// <summary>
        /// The player finished crafting an item (one crafting job of <paramref name="crafts"/> crafts). Only the tutorial
        /// goals count the crafts (Achievements.Tutorial.cs); the other crafting objectives count one per job, as before.
        /// </summary>
        public static void Crafted(Player session, uint itemDefinitionId, uint crafts = 1)
        {
            TutorialCrafted(session, itemDefinitionId, Math.Max(crafts, 1));
            if (itemDefinitionId == DungeonStarterSetItem)
                Progress(session, CraftDungeonStarterSet);
            if (CraftObjectives.TryGetValue(itemDefinitionId, out List<uint> objectives))
                foreach (uint objective in objectives)
                    Progress(session, objective);
            // "Extractor acquired" (Power! Unlimited ...Power!): the NovaTech Extractor is the 0.589 extractor.
            if (ItemName(itemDefinitionId).Contains("Extractor", StringComparison.OrdinalIgnoreCase))
                ProgressByText(session, "Extractor acquired");
            CraftedTriggers(session, itemDefinitionId);
        }

        private static Dictionary<uint, List<uint>> craftObjectives;

        /// <summary>
        /// "&lt;item name&gt; crafted" objectives (e.g. "Smelted Mithril crafted", "Blue Lumicite crafted"), matched to the
        /// item definitions of that name. Built on first use, after the item definitions are loaded.
        /// </summary>
        private static Dictionary<uint, List<uint>> CraftObjectives
        {
            get
            {
                if (craftObjectives != null)
                    return craftObjectives;
                var itemsByName = Inventory.ItemDefinitionManager.All
                    .Select(d => (d.Id, Name: LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId)))
                    .Where(d => !string.IsNullOrEmpty(d.Name))
                    .ToLookup(d => d.Name.Trim(), d => d.Id, StringComparer.OrdinalIgnoreCase);
                var map = new Dictionary<uint, List<uint>>();
                const string suffix = " crafted";
                foreach (Achievement a in achievements.Values)
                    foreach (Objective o in a.Objectives)
                    {
                        string text = LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(o.TextId);
                        if (text == null || !text.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                            continue;
                        string itemName = text[..^suffix.Length].Trim();
                        // Plural counts ("Lightstones crafted") name the item in the plural.
                        if (!itemsByName.Contains(itemName) && itemName.EndsWith('s'))
                            itemName = itemName[..^1];
                        foreach (uint item in itemsByName[itemName])
                        {
                            if (!map.TryGetValue(item, out var list))
                                map[item] = list = new List<uint>();
                            list.Add(o.Id);
                        }
                    }
                log.Info($"{map.Count} items count towards crafting goals.");
                return craftObjectives = map;
            }
        }

        /// <summary>"Monsters killed" (They Got In My Way).</summary>
        public const uint MonstersKilled = 1016;
        /// <summary>"Item given or received in trade" (Quid Pro Quo).</summary>
        public const uint ItemTraded = 845;
        /// <summary>"Designs placed in a Build Site" (Building Better Worlds).</summary>
        public const uint DesignsPlaced = 783;
        /// <summary>"Designs placed in a Build Site" of the tier 531 All Of Them ...Better Worlds (id inferred, Achievements.Tiers.cs).</summary>
        private const uint DesignsPlacedTier2 = 784;

        /// <summary>
        /// Creatures that count as "Monsters" for "Monsters killed" (TASKS 5.11): the Chaos Caverns monsters, by the
        /// names their kinds carry — "Slaug" (Wood / Rotten / Magma … Slaug, the story spawners' "Slaug"), "Abomination"
        /// and "Chomper" (Forest / Putrid / Scorched … Chomper). Reconciled sources:
        /// <list type="bullet">
        /// <item>wiki They Got In My Way / Hunting the Beasts / Murderer of Monsters: monsters are Slaugs,
        /// Abominations, Chompers and the exploding mushrooms, and nothing else counts;</item>
        /// <item>P4801 (26 Apr 2016, after the launch-era wiki text): Fiery Fungi stop counting for any kill goal. The
        /// later patch note wins for the mushrooms: a Fiery Fungus never counts here (it counts only for
        ///   "Dispatch explode-y mushrooms", <see cref="FungusDied"/>, P5753).</item>
        /// </list>
        /// Barren, Scalewind, Highfall, NovaTech, Ebonguard and Stoneskin characters, kobolds, animals and other story
        /// creatures are not monsters: they count for their own "&lt;Family&gt; killed" goals only.
        /// </summary>
        public static bool IsCaveMonster(string creatureName)
        {
            string n = creatureName ?? "";
            return !IsFungus(n) && (n.Contains("Slaug", StringComparison.OrdinalIgnoreCase)
                || n.Contains("Abomination", StringComparison.OrdinalIgnoreCase)
                || n.Contains("Chomper", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// A creature kill: "Monsters killed" (every tier with that text) for cave monsters only (<see cref="IsCaveMonster"/>,
        /// TASKS 5.11), the creature family's "&lt;Family&gt; killed" (Barren, Scalewind, Highfall, NovaTech, Ebonguard,
        /// Stoneskin — the names the creature kinds carry), "Kills with a(n) &lt;Element&gt; weapon" for the held weapon's
        /// affinity (Physical is the Earth line, as for the daily wielder goals), and the kill-in-a-biome goals
        /// (<see cref="KilledTriggers"/>). Fiery Fungi count for none of them (P4801, 26 Apr 2016): their deaths count
        /// only toward "You Can Kill Those Things"
        /// (<see cref="FungusDied"/>).
        /// </summary>
        public static void Killed(Player session, string creatureName = "")
        {
            string name = creatureName ?? "";
            if (IsFungus(name))
                return;
            if (IsCaveMonster(name))
                ProgressByText(session, "Monsters killed");
            // Cry Havoc! 838: a Barren Flameblade (creature prop 2451 "Barren Flameblade", placed from item 3162 for 745)
            // killed; the story creature's kind carries the prop's name (Creatures.SpawnerKind).
            if (name.Contains("Flameblade", StringComparison.OrdinalIgnoreCase))
                Progress(session, DefeatFlameblades);
            KilledTriggers(session, name);
            foreach (string family in new[] { "Barren", "Scalewind", "Highfall", "NovaTech", "Ebonguard", "Stoneskin" })
                if (name.Contains(family, StringComparison.OrdinalIgnoreCase))
                    ProgressByText(session, family + " killed");
            string element = HitEffects.HeldAffinity(session) switch { "Physical" => "Earth", null => null, var a => a };
            if (!string.IsNullOrEmpty(element))
            {
                ProgressByText(session, $"Kills with a {element} weapon");
                ProgressByText(session, $"Kills with an {element} weapon");
            }
        }

        public static void Traded(Player session) => Progress(session, ItemTraded);

        /// <summary>"Give or receive a Design in trade" (I Made This!): a Player Design item changed hands.</summary>
        public static void DesignTraded(Player session) => ProgressByText(session, "Give or receive a Design in trade");

        /// <summary>"Guild joined" (Strength in Numbers): joining or founding a guild.</summary>
        public static void GuildJoined(Player session) => ProgressByText(session, "Guild joined");

        /// <summary>"Treasure Chests opened" (Raider of Riches): a cave treasure chest opened.</summary>
        public static void TreasureChestOpened(Player session) => ProgressByText(session, "Treasure Chests opened");

        /// <summary>"Design item created" (I Definitely Made This): a design exported to a Player Design item.</summary>
        public static void DesignItemCreated(Player session) => ProgressByText(session, "Design item created");

        /// <summary>"Build Site "Like" given or received" (Hooked on Build Site Likes): both the voter and the owner.</summary>
        public static void LikeGivenOrReceived(Player session) => ProgressByText(session, "Build Site \"Like\" given or received");

        /// <summary>
        /// A Like given to a site with these tags (Build Site Management tags, the client's words 576620-576645: Aquatic,
        /// Fantasy, Modern, Scary, SciFi, Steampunk, Underground, Western, City, Dungeon, Fortress, Home, Guildhall, Inn,
        /// Restaurant, Sculpture, Shop, Theater, Other, In-Progress, Combat, Socialize, Story, Trade, Tutorial, Puzzle):
        /// '"Like" a(n) &lt;Tag&gt; Build Site' for each (What I've Seen With These Eyes, Wander Round-a-Round-a-Round,
        /// Swords to Plowshares).
        /// </summary>
        public static void LikedTaggedSite(Player session, string tags)
        {
            foreach (string tag in (tags ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Distinct())
            {
                ProgressByText(session, $"\"Like\" a {tag} Build Site");
                ProgressByText(session, $"\"Like\" an {tag} Build Site");
                if (RiddleLikes.TryGetValue(tag, out uint riddle))
                    Progress(session, riddle);
            }
        }

        /// <summary>"Build Sites visited" (All Those Who Wander) and "2 unique Build Sites visited" (Baby Steps).</summary>
        public static void SiteVisited(Player session)
        {
            ProgressByText(session, "Build Sites visited");
            ProgressByText(session, "2 unique Build Sites visited");
        }

        /// <summary>"Scan completed" (Scanning, Captain): a Holoseeker scan.</summary>
        public static void ScanCompleted(Player session) => ProgressByText(session, "Scan completed");
        public static void DesignPlaced(Player session, string name = "")
        {
            Progress(session, DesignsPlacedTier2);   // 531 All Of Them ...Better Worlds, once 530 is complete (first: see Harvested)
            Progress(session, DesignsPlaced);
            // Getting Started: "Place Castle Courtyard design", "Place Castle Wall Entry design on your Build Site"…
            if (name.Length > 0)
            {
                ProgressByText(session, $"Place {name} design");
                ProgressByText(session, $"Place {name} design on your Build Site");
            }
        }

        /// <summary>Weapon attacks (Cry Havoc!): 1273 Basic Attack [LMB], 1274 Power Attack [RMB].</summary>
        public const uint BasicAttackUsed = 1273, PowerAttackUsed = 1274;
        /// <summary>Open Lumen Station by clicking the Lumen count (Cry Havoc!).</summary>
        public const uint OpenLumenStation = 835;

        /// <summary>Open Build Site Management window [U] (Your Home Is Your Castle).</summary>
        public const uint OpenSiteManagement = 840;
        /// <summary>Customize your Build Site name (Your Home Is Your Castle).</summary>
        public const uint CustomizeSiteName = 841;
    }
}
