namespace LandmarkEmulator.WorldServer.Game.Progression
{
    /// <summary>
    /// Player titles, unlocked by using a "Title: …" item and shown around the player's name.
    ///
    /// A title is {u32 id, u32 type, u32 name text}: type 1 = prefix ("PlayerTitleFormatPrefix", "Blockhead Name"),
    /// 2 = suffix ("Name the Dramatic"; the title text itself starts with a space). The client data has no title table, so
    /// a title's id is the id of the item that grants it and its text is the one next to the item name
    /// ("Title: the Dramatic" 575472 → " the Dramatic" 575471).
    ///
    /// Packets (PlayerTitleBase 0x94, u8 sub; client handler FUN_142e89bd0):
    /// - 1 Add (S→C) {title}: <see cref="PlayerTitleAdd"/>, adds one to the title list;
    /// - 4 RequestSelect (C→S): <see cref="PlayerTitleRequestSelect"/>;
    /// - PlayerUpdate 0x26 sub 0x1C PlayerTitle (S→C): <see cref="PlayerUpdatePlayerTitle"/>, the title shown on that
    ///   player.
    /// SendSelfToClient carries the owned list and the selected id at login. Both are kept in <see cref="Unlocks"/>.
    /// </summary>
    public static class Titles
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public sealed record Title(uint Id, uint Type, uint NameId);

        private static Dictionary<uint, Title> byItem;

        /// <summary>Title items → titles, from the item names ("Title: X") and the text just before or after them.</summary>
        private static Dictionary<uint, Title> TitleItems()
        {
            if (byItem != null)
                return byItem;
            var map = new Dictionary<uint, Title>();
            foreach (var item in ItemDefinitionManager.All)
            {
                string name = TextManager.Instance.GetTextForId(item.NameId) ?? "";
                if (!name.StartsWith("Title: "))
                    continue;
                string title = name["Title: ".Length..];
                // The title's own text sits within a few ids of the item name.
                for (int d = -4; d <= 4; d++)
                {
                    uint id = (uint)(item.NameId + d);
                    string text = TextManager.Instance.GetTextForId(id);
                    if (text == title || text == " " + title || text == ", " + title)
                    {
                        map[item.Id] = new Title(item.Id, SuffixText(text) ? 2u : 1u, id);
                        break;
                    }
                }
                // Otherwise anywhere in the text table (e.g. "Title: Curator" 576980 → "Curator" 577059), nearest first.
                if (!map.ContainsKey(item.Id))
                {
                    var found = TextManager.Instance.FindIds(title).Select(i => (Id: i, Type: 1u))
                        .Concat(TextManager.Instance.FindIds(" " + title).Select(i => (Id: i, Type: 2u)))
                        .Concat(TextManager.Instance.FindIds(", " + title).Select(i => (Id: i, Type: 2u)))
                        .Where(t => t.Id != item.NameId)
                        .OrderBy(t => Math.Abs((long)t.Id - item.NameId)).ToList();
                    if (found.Count > 0)
                        map[item.Id] = new Title(item.Id, found[0].Type, found[0].Id);
                }
                if (!map.ContainsKey(item.Id))
                    log.Warn($"Title item {item.Id} ({name}): no title text found.");
            }
            log.Info($"{map.Count} title items.");
            return byItem = map;
        }

        /// <summary>
        /// Is a title text a suffix (type 2, "PlayerTitleFormatSuffix" 9517 "[*fullName*] [*title*]")? 0.589-era suffixes
        /// start with a space (" the Dramatic" 575471); the 0.695 ones with a comma (", Champion of the People" 577649,
        /// ", Holiday Hero" 577730 …; TASKS 4.16, trace/0695/cosmetics-695.md §4). Without the comma form item 4519 (grant 60)
        /// found no title text and could not be used.
        /// </summary>
        private static bool SuffixText(string text) => text.StartsWith(' ') || text.StartsWith(", ");

        public static Title Get(uint id) => TitleItems().GetValueOrDefault(id);

        private static uint Shown(ulong characterId) => Unlocks.Values(characterId, Unlocks.TitleShown).FirstOrDefault();

        /// <summary>The SendSelfToClient title block: owned titles and the one shown.</summary>
        public static SendSelfToClient.TitleData SelfData(ulong characterId)
        {
            var data = new SendSelfToClient.TitleData();
            foreach (uint id in Unlocks.Values(characterId, Unlocks.TitleOwned))
                if (Get(id) is { } t)
                    data.TitleList.Add(new SendSelfToClient.TitleData.Title { TitleId = t.Id, TitleType = t.Type, NameId = new LandmarkText(t.NameId) });
            data.CurrentTitleId = Shown(characterId);
            return data;
        }

        /// <summary>Using a title item: the title is added (once) and the item used up.</summary>
        public static bool TryUseItem(Player session, CharacterItemModel item)
        {
            if (Get(item.ItemDefinitionId) is not { } title)
                return false;
            if (Unlocks.Has(session, Unlocks.TitleOwned, title.Id))
            {
                ItemUses.Refuse(session, ItemUses.FailedItemRequirementText);   // L35: no title-specific text
                return true;
            }
            if (!session.TakeItem(item.ItemDefinitionId, 1))
                return true;
            Unlocks.Add(session, Unlocks.TitleOwned, title.Id);

            session.Send(new PlayerTitleAdd { Title = new PlayerTitleEntry { Id = title.Id, Type = title.Type, NameId = title.NameId } });
            Chat.System(session, $"New title: {TextManager.Instance.GetTextForId(title.NameId)?.Trim()}.");
            log.Info($"{session.CharacterName} unlocked title {title.Id}.");
            return true;
        }

        /// <summary>
        /// The client's RequestSelect (<see cref="PlayerTitleRequestSelect"/>): show an owned title, or none (0), to
        /// everyone who can see the player. A title the player does not own is ignored.
        /// </summary>
        public static void Select(Player player, uint id)
        {
            Player session = player;
            if (id != 0 && !Unlocks.Has(session, Unlocks.TitleOwned, id))
                return;
            uint before = Shown(session.PlayerGuid);
            Unlocks.Set(session, Unlocks.TitleShown, id);
            log.Info($"{session.CharacterName} shows title {id} (was {before}).");
            Broadcast(session);
        }

        /// <summary>Dev: forgets the player's titles (memory and database; the client keeps its list until relog).</summary>
        public static void DevReset(Player session)
        {
            Unlocks.Clear(session, Unlocks.TitleOwned, Unlocks.TitleShown);
            Broadcast(session);
        }

        /// <summary>The title the player shows as {id, type, name text} (all 0 for none), for LightweightToFullPc.</summary>
        public static (uint Id, uint Type, uint NameId) ShownTitle(Player session)
        {
            uint shown = Shown(session.PlayerGuid);
            Title title = shown != 0 ? Get(shown) : null;
            return title == null ? (0u, 0u, 0u) : (title.Id, title.Type, title.NameId);
        }

        /// <summary>Does the player show a title (others are told about it when they first see them)?</summary>
        public static bool Shows(Player session) => Shown(session.PlayerGuid) != 0;

        /// <summary>Shows a player's title to everyone who can see them (and to themselves).</summary>
        public static void Broadcast(Player session)
            => PlayerManager.InZone(session.ZoneId).SendToAll(UpdateMessage(session));

        /// <summary>
        /// PlayerUpdate PlayerTitle for a player (<see cref="PlayerUpdatePlayerTitle"/>: the title it shows, all 0 for
        /// none, then its guid).
        /// </summary>
        public static PlayerUpdatePlayerTitle UpdateMessage(Player session)
        {
            uint shown = Shown(session.PlayerGuid);
            Title title = shown != 0 ? Get(shown) : null;
            return new PlayerUpdatePlayerTitle
            {
                Title = new PlayerTitleEntry { Id = title?.Id ?? 0, Type = title?.Type ?? 0, NameId = title?.NameId ?? 0 },
                Guid = session.PlayerGuid,
            };
        }
    }
}
