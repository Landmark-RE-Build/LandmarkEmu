namespace LandmarkEmulator.WorldServer.Game.Characters
{
    /// <summary>
    /// Inspect (0.695, 30 Jun 2016 "Bio and Inspect"; trace/0695/packets-695.md §2): right-click another player → Inspect
    /// (Lua Ui.InspectPlayer) sends RequestInspectPlayerPacket, InspectBase 0x91 sub 3 {u64 character}. The answer is
    /// StartInspectPacket, sub 1 (<see cref="InspectStartInspect"/>, which has the layout): the character, then a blob the
    /// client parses into an InspectProxy (FUN_143089c10) and shows in InspectWidget (Character.InspectData): profile
    /// entries (none), the Luminary Score (<see cref="Achievements.LuminaryScore"/>), the build sites, the bio and the
    /// equipped items with their definitions.
    /// The inspected player must be one the client has as an actor, so only players on this world are answered.
    /// StopInspect (sub 2) needs no answer. 0.589 has no request (its parser differs; never sent to 0.589 clients).
    /// </summary>
    public static class Inspect
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// RequestInspectPlayer (sub 3, <see cref="InspectRequestInspectPlayer"/>): a body too short for the character
        /// (<paramref name="truncated"/>) is counted as unanswered, as the old switch did; else <see cref="Start"/>.
        /// </summary>
        public static void Request(Player player, ulong character, bool truncated)
        {
            if (truncated)
                Unanswered(InspectSub.RequestInspectPlayer);
            else
                Start(player, character);
        }

        /// <summary>A sub the server does not handle (or a short request): counted as unanswered.</summary>
        public static void Unanswered(uint sub) => Network.OpcodeStats.Unanswered("Inspect", sub);

        /// <summary>StartInspect for a player on this world (also used by the dev command "inspect").</summary>
        public static void Start(Player player, ulong character)
        {
            if (PlayerManager.FindByGuid(character) is not Player target || target.Inventory == null)
            {
                // A player no longer here: the client's own "[player] is not online at this." (L175; nothing for a guid
                // that is no character).
                if (character != player.PlayerGuid && PlayerManager.FindByGuid(character) == null)
                    TargetNotOnline.Tell(player, character);
                log.Debug($"{player.CharacterName} asked to inspect 0x{character:X}, who isn't here.");
                return;
            }
            List<ulong> sites = Claims.All().Where(c => c.OwnerGuid == target.PlayerGuid).Select(c => c.Id).ToList();
            var equipped = new List<(uint Slot, CharacterItemModel Item, byte[] Definition)>();
            foreach (CharacterItemModel item in target.Inventory.Items.Where(i => i.Container == Inventory.Inventory.EquippedContainer))
                if (Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId) is { RawData: not null } definition)
                    equipped.Add((definition.EquipSlotId, item, definition.RawData));
            player.Send(new InspectStartInspect
            {
                Character = target.PlayerGuid,
                // profile entries: none (L28)
                LuminaryScore = Achievements.LuminaryScore(target.PlayerGuid),
                BuildSiteCount = (uint)sites.Count,
                BuildSites = sites,
                Bio = target.Bio ?? "",
                // +0x110 and +0x11c: 0 (L28)
                Equipped = equipped.Select(e => InspectEquippedItem.Of(e.Slot, Inventory.Inventory.ToPacket(e.Item), e.Definition)).ToList(),
            });
            log.Info($"{player.CharacterName} inspects {target.CharacterName} ({sites.Count} site(s), {equipped.Count} equipped item(s)).");
        }
    }
}
