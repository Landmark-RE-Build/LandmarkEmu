// DevCommands.Items.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Items group (the wiki's Items commands page, tools/wiki_reference.py). Items: giving and
// taking, overflow, coins, item and definition lookups, equipping, loot bags, item uses, wear and auto-resupply, the
// Spire resupply and Founder's items, vaults, chests, crafting and stations.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Items group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunItems(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "give":
                    string[] args = parts[1].Split(' ');
                    foreach (Player session in targets)
                        session.GiveItem(uint.Parse(args[0]), uint.Parse(args[1]));
                    break;
                case "giveoverflow":
                {
                    // giveoverflow <item> <count> [minutes]: puts items straight into overflow (tests of "Retrieve
                    // all"); minutes: they expire that soon instead of after OverflowExpiryHours (OverflowExpiry).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        foreach ((var item, bool isNew) in session.Inventory.AddToOverflow(uint.Parse(a[0]), uint.Parse(a[1])))
                        {
                            if (a.Length > 2 && isNew)
                                session.Inventory.SetExpiresAt(item, GameClock.UtcNow.AddMinutes(double.Parse(a[2],
                                    System.Globalization.CultureInfo.InvariantCulture)));
                            session.SendItem(item, replace: !isNew);
                        }
                    break;
                }
                case "unwield":
                    // unwield [equipment slot]: puts the item in that slot back in the bag (default 2, the main hand).
                    foreach (Player session in targets)
                        Inventory.ItemTransfers.Unequip(session, parts.Length > 1 ? uint.Parse(parts[1].Trim()) : 2u);
                    break;
                case "iteminfo":
                    // iteminfo <id>…: model, image set, tint of item definitions.
                    foreach (string id in parts[1].Split(' '))
                        if (Inventory.ItemDefinitionManager.Get(uint.Parse(id)) is { } def)
                            log.Info($"iteminfo {id}: model '{def.ModelFile}' imageSet {def.ImageSetId} tint '{def.TintAlias}' categories {string.Join(",", def.Categories)}");
                    break;
                case "coins":
                {
                    // coins <+n|-n|=n>: gives, takes or sets coins.
                    string amount = parts[1].Trim();
                    foreach (Player session in targets)
                    {
                        long delta = amount.StartsWith('=') ? long.Parse(amount[1..]) - session.Coins : long.Parse(amount);
                        log.Info($"{session.CharacterName}: coins {(session.ChangeCoins(delta) ? "now" : "unchanged at")} {session.Coins}.");
                    }
                    break;
                }
                case "take":
                {
                    // take <item> [count]: removes items (all of them without a count).
                    string[] a = parts[1].Split(' ');
                    uint item = uint.Parse(a[0]);
                    foreach (Player session in targets)
                    {
                        uint have = session.Inventory.CountOf(item);
                        uint n = a.Length > 1 ? Math.Min(uint.Parse(a[1]), have) : have;
                        if (n > 0)
                            session.TakeItem(item, n);
                        log.Info($"{session.CharacterName}: took {n} × item {item}, {session.Inventory.CountOf(item)} left.");
                    }
                    break;
                }
                case "equipped":
                    // equipped: each equipped item with its definition's slot, model and categories.
                    foreach (Player session in targets)
                        foreach (var i in session.Inventory.Items.Where(i => i.Container == Inventory.Inventory.EquippedContainer))
                        {
                            var d = Inventory.ItemDefinitionManager.Get(i.ItemDefinitionId);
                            string name = LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d?.NameId ?? 0) ?? "?";
                            log.Info($"{session.CharacterName} slot {i.Slot}: item {i.ItemDefinitionId} {name} (def slot {d?.EquipSlotId}, model {d?.ModelFile}, tint {d?.TintAlias}, categories {string.Join(",", d?.Categories ?? new())})");
                        }
                    break;
                case "finditem":
                {
                    // finditem <text|#id>: item definitions whose name contains the text (as this client names them), or by id.
                    string needle = parts.Length > 1 ? parts[1].Trim() : "";
                    // Cap matches: an empty needle used to match every name (Contains("")) and flood the world tick
                    // with log lines, which froze the game and the /admin page (docs/bugs.md 2026-10-18).
                    if (needle.Length == 0)
                    {
                        Reply(commandSource, replies, "usage: finditem [text|#id] (type a name fragment or #id)");
                        break;
                    }
                    const int findItemCap = 40;
                    int matched = 0, shown = 0;
                    bool byId = needle.StartsWith('#');
                    foreach (var d in Inventory.ItemDefinitionManager.All)
                    {
                        string name = LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId) ?? "";
                        // "#38" looks an item up by id.
                        if (!(byId ? needle[1..] == d.Id.ToString() : name.Contains(needle, StringComparison.OrdinalIgnoreCase)))
                            continue;
                        matched++;
                        if (shown >= findItemCap)
                            continue;
                        shown++;
                        log.Info($"item {d.Id}: {name} (max stack {d.MaxStack}, categories {string.Join(",", d.Categories)}{(d.PropId != 0 ? $", prop {d.PropId}" : "")}){(d.Abilities.Count > 0 ? " abilities " + string.Join(",", d.Abilities.Select(x => x.AbilityId)) : "")}"
                            + $" — {LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.DescriptionId)}");
                    }
                    Reply(commandSource, replies, matched == 0
                        ? $"finditem: no items matching \"{needle}\"."
                        : matched > shown
                            ? $"finditem: {matched} matches for \"{needle}\" (first {shown} in the server log)."
                            : $"finditem: {matched} match(es) for \"{needle}\" (server log).");
                    break;
                }
                case "abilities":
                    // abilities [item ...]: the abilities (id, type, input, category) of item definitions;
                    // without arguments, of every item that has any (to the log).
                    foreach (var d in (parts.Length > 1 ? parts[1].Split(' ').Select(x => Inventory.ItemDefinitionManager.Get(uint.Parse(x)))
                            : Inventory.ItemDefinitionManager.All.Where(d => d.Abilities.Count > 0)).Where(d => d != null))
                        log.Info($"item {d.Id} {LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId)}: "
                            + string.Join("; ", d.Abilities.Select(x => $"{x.AbilityId} type {x.Type} input '{x.Input}' cat '{x.Category}'")));
                    break;
                case "craft":
                    // craft <recipe> <count>: start a craft at the open station, as the client's Start request.
                    foreach (Player session in targets)
                        Crafting.HandleStart(session, uint.Parse(parts[1].Split(' ')[0]), uint.Parse(parts[1].Split(' ')[1]));
                    break;
                case "resupply":
                    // resupply: as using the Spire's Resupply Chest (missing starter tools, then Founder's Pack restore).
                    foreach (Player session in targets)
                        Spire.UseResupplyChest(session);
                    break;
                case "founderchest":
                    // founderchest: Founder's Pack restore only (same path the Spire Resupply Chest runs after tools; prints idle replies).
                    foreach (Player session in targets)
                        Entitlements.RestoreFounderItems(session);
                    break;
                case "activate":
                    // activate <item id>: uses one held item as the bag's Use does (InventoryRequests.Activate:
                    // recipe items, storage expansions, unlockers, prop placement) — harness tests of item uses.
                    foreach (Player session in targets)
                    {
                        var held = session.Inventory.Items.FirstOrDefault(i => i.ItemDefinitionId == uint.Parse(parts[1]));
                        if (held == null)
                            log.Info($"activate: {session.CharacterName} holds no item {parts[1]}.");
                        else
                            Game.Inventory.InventoryRequests.Activate(session, held.Id);
                    }
                    break;
                case "use":
                    // use <item id>: use one of that item as its ability would (consumables: potions, gadgets).
                    foreach (Player session in targets)
                    {
                        var held = session.Inventory.Items.FirstOrDefault(i => i.ItemDefinitionId == uint.Parse(parts[1]));
                        var ability = held == null ? null : Inventory.ItemDefinitionManager.Get(held.ItemDefinitionId)?.Abilities
                            .FirstOrDefault(a => Consumables.Handles(a.AbilityId));
                        if (ability != null)
                            Consumables.TryUse(session, held, ability.AbilityId, session.Position);
                    }
                    break;
                case "itemstats":
                    // itemstats on|off: tool stats in item records (from the next item sent / login).
                    Inventory.Inventory.SendItemStats = parts.Length > 1 && parts[1] == "on";
                    break;
                case "closecraft":
                    // closecraft: the server closes the target's crafting / repair window (RecipePacketZoneCraftingWindow
                    // 0x42/0x24 with bool 0, Crafting.CloseWindow), as walking away from the station does.
                    foreach (Player session in targets)
                        Crafting.CloseWindow(session);
                    break;
                case "cancelcraft":
                    // cancelcraft: as the client's RecipeBase 3 CancelRequest.
                    foreach (Player session in targets)
                        Crafting.Cancel(session);
                    break;
                case "station":
                    foreach (Player session in targets)
                        CraftingStations.OpenWindow(session, uint.Parse(parts[1]));
                    break;
                case "chestopen":
                case "chestput":
                case "chestpickup":
                {
                    // chestopen: open the nearest chest (EnableWindow, as a click does).
                    // chestput <item> <n>: put items into the nearest chest.
                    string[] a = parts.Length > 1 ? parts[1].Split(' ') : Array.Empty<string>();
                    foreach (Player session in targets)
                    {
                        ulong chest = Props.NearestChest(session);
                        if (chest == 0)
                            log.Info($"{session.CharacterName}: no chest nearby.");
                        else if (parts[0] == "chestpickup")
                            Props.PickUp(session, chest, false);
                        else if (parts[0] == "chestopen")
                            Chests.Interact(session, chest);
                        else
                            Chests.DevPut(chest, uint.Parse(a[0]), uint.Parse(a[1]));
                    }
                    break;
                }
                case "lootbag":
                {
                    // lootbag <item> [count]: a loot bag at the player's feet (pickup → loot toast).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        LootPinatas.SpawnBag(session, session.Position + new System.Numerics.Vector3(1f, 0.5f, 0f),
                            new[] { (uint.Parse(a[0]), a.Length > 1 ? uint.Parse(a[1]) : 1u) });
                    break;
                }
                case "lootfree":
                {
                    // lootfree <item> [count]: one OWNERLESS loot bag (L141 claim test) 3 m ahead of the first
                    // target, shown to every player on that landscape within 50 m; the first to come within 5 m
                    // claims it (NotifyOwnerlessLootClaimed to all), and only the claimer's client picks it up.
                    string[] a = parts[1].Split(' ');
                    if (targets.FirstOrDefault() is Player first)
                    {
                        var at = first.Position + new System.Numerics.Vector3(3f, 0.5f, 0f);
                        var viewers = PlayerManager.InZone(first.ZoneId)
                            .Where(v => System.Numerics.Vector3.Distance(v.Position, at) <= 50f).ToList();
                        LootPinatas.SpawnOwnerless(viewers, at, new[] { (uint.Parse(a[0]), a.Length > 1 ? uint.Parse(a[1]) : 1u) });
                        log.Info($"lootfree: ownerless bag at {at} for {viewers.Count} player(s).");
                    }
                    break;
                }
                case "weapons":
                    // weapons: item definitions with abilities that aren't gathering tools (what HeldWeapon accepts).
                    foreach (var d in Inventory.ItemDefinitionManager.All.Where(d => d.EquipSlotId == 2
                                 && !d.Abilities.Any(x => Abilities.IsHarvestAbility(x.AbilityId))))
                        log.Info($"weapon? item {d.Id} {LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId)} slot {d.EquipSlotId} model {d.ModelFile} categories {string.Join(",", d.Categories)} abilities {string.Join(",", d.Abilities.Select(x => x.AbilityId))}");
                    break;
                case "durabilityof":
                    // durabilityof <item def>: wear and condition of the player's items of that kind.
                    foreach (Player session in targets)
                        foreach (var item in session.Inventory.Items.Where(i => i.ItemDefinitionId == uint.Parse(parts[1])))
                            log.Info($"{session.CharacterName}: item {item.ItemDefinitionId} wear {item.Wear:0} condition {Durability.Condition(item)}%");
                    break;
                case "setwear":
                {
                    // setwear <item def> <wear points>: wear the player's carried items of that kind (saved and shown;
                    // tests that wear survives trade / mail / chest, audit-wiki-gaps #1). 0 = as new.
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        foreach (var item in session.Inventory.Items.Where(i => i.ItemDefinitionId == uint.Parse(a[0])).ToList())
                        {
                            item.Wear = Math.Max(0f, float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
                            session.Inventory.SaveWear(item);
                            session.SendItem(item, replace: true);
                            log.Info($"{session.CharacterName}: item 0x{item.Id:X} ({item.ItemDefinitionId}) wear {item.Wear:0} condition {Durability.Condition(item)}%");
                        }
                    break;
                }
                case "autoresupply":
                {
                    // autoresupply <item def> [on|off]: the auto-resupply switch of the player's first stack of that
                    // kind, as the client's CoinStoreScreen.TurnOn/OffAutoResupply(def) picks it (Inventory 0x2D sub
                    // 0x0D), without the client's definition check, which no live definition passes. Saved; the
                    // client sees it in the item record at the next login (ClientItem +0xdc). Without on / off it
                    // only logs the switch of every stack of that kind.
                    string[] a = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    uint definition = uint.Parse(a[0]);
                    foreach (Player session in targets)
                    {
                        if (a.Length > 1 && session.Inventory.Items.FirstOrDefault(i => i.ItemDefinitionId == definition) is { } first)
                            session.Inventory.SetAutoResupply(first, a[1] == "on");
                        foreach (var item in session.Inventory.Items.Where(i => i.ItemDefinitionId == definition))
                            log.Info($"{session.CharacterName}: item 0x{item.Id:X} ({item.ItemDefinitionId}) auto-resupply {(item.AutoResupply ? "on" : "off")}"
                                + (Inventory.Inventory.AutoResupplyKept ? "" : " (ItemAutoResupply is off: sent as off)"));
                    }
                    break;
                }
                case "sortbag":
                    // sortbag: reverses the bag's order the way the window's sort sends it (RearrangeItemSlots).
                    foreach (Player session in targets)
                    {
                        var bag = session.Inventory.Items.Where(i => i.Container == Inventory.Inventory.BagContainer).OrderBy(i => i.Slot).ToList();
                        var order = bag.Select((item, k) => ((uint)(bag.Count - 1 - k), item.Id)).ToList();
                        var changed = session.Inventory.Rearrange(Inventory.Inventory.BagContainer, order, session.Inventory.BagSize);
                        foreach (var item in changed)
                            session.SendItem(item, replace: true);
                        log.Info($"{session.CharacterName} sortbag: {bag.Count} items, {changed.Count} moved; first now {session.Inventory.At(0, 0)?.ItemDefinitionId}.");
                    }
                    break;
                case "vaultnear":
                    // vaultnear: uses the nearest vault prop within 6 m (as clicking it does).
                    foreach (Player session in targets)
                    {
                        var near = Props.PlacedNear(session, 6f).FirstOrDefault(pp => Vaults.IsVaultProp(pp.PropId));
                        if (near != null)
                            Vaults.Open(session, near.Spawn.Guid);
                        else
                            log.Info($"{session.CharacterName}: no vault prop near.");
                    }
                    break;
                case "vault":
                    // vault [variant]: opens the vault window (Command 0x1E sub 0x50 InteractionVault {…, u64 entity}).
                    foreach (Player session in targets)
                    {
                        // "vault a" is CommandInteractionVault's layout {u64}. The default variant's {u16 0, u64} stays
                        // raw (a dev-tool site on the raw-site allow-list's reason lines, Phase 5 core step 4): the model
                        // has no field for the u16.
                        if (parts.Length >= 2 && parts[1] == "a")
                        {
                            session.Send(new CommandInteractionVault { Vault = session.PlayerGuid });
                            continue;
                        }
                        var output = new List<byte>();
                        var w = new LandmarkEmulator.Shared.Network.GamePacketWriter(output);
                        w.Write((ushort)0x50);
                        w.Write((ushort)0);
                        w.Write(session.PlayerGuid);
                        session.EnqueueMessage(ZoneMessageOpcode.CommandBase, output.ToArray());
                    }
                    break;
                case "wield":
                    // wield <item>: gives the item if missing and equips it (weapons: main hand).
                    foreach (Player session in targets)
                    {
                        uint id = uint.Parse(parts[1]);
                        if (session.Inventory.CountOf(id) == 0)
                            session.GiveItem(id, 1);
                        var item = session.Inventory.Items.FirstOrDefault(i => i.ItemDefinitionId == id);
                        if (item == null || item.Container == Inventory.Inventory.EquippedContainer)
                            continue;
                        var before = session.VisibleEquipment();
                        var held = Inventory.ItemDefinitionManager.Get(id) is { } def && Inventory.Inventory.EquippedSlotFor(def.EquipSlotId) is uint slot
                            ? session.Inventory.At(Inventory.Inventory.EquippedContainer, slot) : null;
                        var moved = new List<LandmarkEmulator.Database.Character.Model.CharacterItemModel>();
                        if (held != null)
                            moved.AddRange(session.Inventory.ToggleEquip(held));
                        moved.AddRange(session.Inventory.ToggleEquip(item));
                        foreach (var changed in moved)
                            session.SendItem(changed, replace: true);
                        session.SendEquipmentChanges(before);
                        log.Info($"{session.CharacterName} wields {id}.");
                    }
                    break;
                case "combatgear":
                    // combatgear: CombatGear.txt — every weapon / combat item with its abilities (id, type, input, category).
                    {
                        var gearLines = new List<string>();
                        foreach (var d in Inventory.ItemDefinitionManager.All.Where(d => d.EquipSlotId is 2 or 3 or 8
                            && !d.Abilities.Any(a => Abilities.IsHarvestAbility(a.AbilityId))).OrderBy(d => d.Id))
                            gearLines.Add($"{d.Id}	{d.NameId}	{d.DescriptionId}	{d.EquipSlotId}	{d.Quality}	"
                                + $"{LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId)}	"
                                + string.Join(" ", d.Abilities.Select(a => $"{a.AbilityId}/{a.Type}/{a.Input}/{a.Category}"))
                                + $"	{d.ModelFile}	{WeaponAttacks.ClassOf(d)}	{string.Join(",", d.Categories)}");
                        File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "CombatGear.txt"), gearLines);
                        log.Info($"Combat gear: {gearLines.Count} items.");
                    }
                    break;
                case "itemaudit":
                    // itemaudit: ItemAudit.txt (what each item does on this server; unhandled abilities first).
                    log.Info("Item audit: " + ItemAudit.Run(Path.Combine(AppContext.BaseDirectory, "ItemAudit.txt")));
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
