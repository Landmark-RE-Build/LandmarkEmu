// MemorySocialStore.cs: an in-memory social database for tests that run the social service (SocialHub) in process
// (moved out of Rules/MutualFriendRuleTests.cs for the Ignore pilot's goldens, rewrite step W0.7).

namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The social service's store (<see cref="ISocialStore"/>) in memory: the directory, friends and ignore lists are kept;
    /// guilds and mail are empty and their writes do nothing. Called from the hub's work loop and from the test (locked).
    /// </summary>
    public sealed class MemorySocialStore : ISocialStore
    {
        private readonly object sync = new();
        private readonly Dictionary<ulong, SocialCharacterModel> characters = new();
        private readonly List<(ulong Character, ulong Friend)> friends = new();
        private readonly Dictionary<ulong, Dictionary<ulong, string>> ignores = new();

        public SocialCharacterModel GetCharacter(ulong guid) { lock (sync) return characters.GetValueOrDefault(guid); }
        public IReadOnlyList<SocialCharacterModel> GetCharacters(IReadOnlyCollection<ulong> guids)
        { lock (sync) return guids.Where(characters.ContainsKey).Select(g => characters[g]).ToList(); }
        public SocialCharacterModel FindCharacterByName(string name)
        {
            lock (sync)
                return characters.Values.FirstOrDefault(c => c.DeletedAt == null && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        public void UpsertCharacter(ulong guid, ulong accountId, string name, bool deleted = false)
        {
            lock (sync)
            {
                if (!characters.TryGetValue(guid, out SocialCharacterModel c))
                    characters[guid] = c = new SocialCharacterModel { Guid = guid };
                c.AccountId = accountId;
                c.Name = name;
                if (deleted)
                    c.DeletedAt = DateTime.UtcNow;
            }
        }
        public void RecordLastSeen(ulong guid, ulong world, uint zone, DateTime? lastOnline, uint zoneNameText = 0, uint worldNameText = 0) { }
        public IReadOnlyList<ulong> GetFriends(ulong character) { lock (sync) return friends.Where(f => f.Character == character).Select(f => f.Friend).ToList(); }
        public IReadOnlyList<ulong> GetFriendOf(ulong character) { lock (sync) return friends.Where(f => f.Friend == character).Select(f => f.Character).ToList(); }
        public bool AddFriend(ulong character, ulong friend)
        {
            lock (sync)
            {
                if (friends.Contains((character, friend)))
                    return false;
                friends.Add((character, friend));
                return true;
            }
        }
        public bool RemoveFriend(ulong character, ulong friend) { lock (sync) return friends.Remove((character, friend)); }
        public IReadOnlyDictionary<ulong, string> GetIgnores(ulong character)
        { lock (sync) return ignores.TryGetValue(character, out var list) ? new Dictionary<ulong, string>(list) : new Dictionary<ulong, string>(); }
        public bool AddIgnore(ulong character, ulong ignored, string name)
        {
            lock (sync)
            {
                if (!ignores.TryGetValue(character, out var list))
                    ignores[character] = list = new Dictionary<ulong, string>();
                return list.TryAdd(ignored, name);
            }
        }
        public bool RemoveIgnore(ulong character, ulong ignored) { lock (sync) return ignores.TryGetValue(character, out var list) && list.Remove(ignored); }
        public IReadOnlyList<SocialGuildModel> GetGuilds() => Array.Empty<SocialGuildModel>();
        public IReadOnlyList<SocialGuildMemberModel> GetGuildMembers() => Array.Empty<SocialGuildMemberModel>();
        public void SaveGuild(SocialGuildModel guild) { }
        public void DeleteGuild(ulong guildId) { }
        public void SetGuildMember(ulong character, ulong guildId, uint rankId) { }
        public void RemoveGuildMember(ulong character) { }
        public IReadOnlyList<SocialMailModel> GetInbox(ulong recipient, int max) => Array.Empty<SocialMailModel>();
        public SocialMailModel GetMail(ulong id, ulong recipient) => null;
        public int CountInbox(ulong recipient) => 0;
        public bool HasMailToken(ulong token) => false;
        public void AddMail(IReadOnlyCollection<SocialMailModel> mail) { }
        public void MarkMailRead(ulong id) { }
        public bool DeleteMail(ulong id, ulong recipient) => false;
        public int DeleteExpiredMail(ulong recipient, DateTime cutoff) => 0;
        public void SetMailAttachmentsTaken(ulong mailId, IReadOnlyCollection<uint> slots) { }
        public bool HasWaitingMailItem(ulong recipient, uint itemDefinition) => false;
    }
}
