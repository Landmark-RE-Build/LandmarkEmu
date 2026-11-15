// Guilds.Queries.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// Lookups: a character's guild, a guild by name or id, rank levels, rank names and permission checks, and a guild's
// online members.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>
        /// Rank order (level: 1 highest) and what each may do besides viewing invites. The leader has every permission;
        /// officers invite, kick and promote / demote members and set the message of the day.
        /// </summary>
        private static uint LevelOf(uint rank) => rank == LeaderRank ? 1u : rank == OfficerRank ? 2u : 3u;

        /// <summary>A rank's level in this guild (1 highest; an unknown rank counts as the lowest).</summary>
        private static uint Level(Guild guild, uint rank) => guild.Ranks.FirstOrDefault(r => r.Id == rank)?.Level ?? 99u;

        /// <summary>Permission names a rank can hold (client checks them by name, FUN_1439960b0).</summary>
        /// <summary>The guild a character is in (0 = none).</summary>
        public static ulong GuildIdOf(ulong character)
        {
            EnsureLoaded();
            lock (sync)
                return guildOf.GetValueOrDefault(character);
        }

        /// <summary>The id of the guild with this name (case-insensitive; 0 = none).</summary>
        public static ulong GuildIdByName(string name)
        {
            name = name?.Trim() ?? "";
            lock (sync)
            {
                EnsureLoaded();
                return guilds.Values.FirstOrDefault(g => string.Equals(g.Model.Name, name, StringComparison.OrdinalIgnoreCase))?.Model.Id ?? 0;
            }
        }

        /// <summary>A guild's name (null when there is no such guild).</summary>
        public static string GuildName(ulong guildId)
        {
            lock (sync)
            {
                EnsureLoaded();
                return guilds.TryGetValue(guildId, out Guild guild) ? guild.Model.Name : null;
            }
        }

        /// <summary>
        /// The guild a character belongs to, or null.
        /// </summary>
        private static Guild GuildOf(ulong characterId)
            => guildOf.TryGetValue(characterId, out ulong id) && guilds.TryGetValue(id, out Guild guild) ? guild : null;

        private static uint? RankByName(string name) => name?.Trim().ToLowerInvariant() switch
        {
            "leader" => LeaderRank,
            "officer" => OfficerRank,
            "member" => MemberRank,
            _ => null
        };

        /// <summary>
        /// Does a member hold a rank permission? Only two ranks exist so far: the leader has them all, members can only view
        /// invites.
        /// </summary>
        private static bool Has(Guild guild, ulong characterId, string permission)
            => guild.Members.TryGetValue(characterId, out var member)
                && (member.Rank == LeaderRank || permission == "ViewGuildInvites"
                    || guild.Ranks.FirstOrDefault(r => r.Id == member.Rank)?.Permissions.Contains(permission) == true);

        /// <summary>
        /// The guild's members who are online now.
        /// </summary>
        private static List<Player> OnlineMembers(Guild guild)
        {
            List<ulong> ids;
            lock (sync)
                ids = guild.Members.Keys.ToList();
            return ids.Select(PlayerManager.FindByGuid).Where(s => s != null).ToList();
        }
    }
}
