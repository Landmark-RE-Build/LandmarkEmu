// GuildService.Queries.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// Lookups: a character's guild, rank levels, rank names and permission checks, the connected characters among a guild's
// members, and the guild fields of SocialStateForZone.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        // ---- What the zone needs ---------------------------------------------------------------------------------------

        /// <summary>The guild fields of SocialStateForZone for a character: guild id, flags, guild name.</summary>
        public (ulong GuildId, uint Flags, string Name) ZoneState(ulong character)
        {
            Guild guild = GuildOf(character);
            if (guild == null)
                return (0, 0, "");
            uint flags = 0;
            if (Has(guild, character, JoinOfficerChat))
                flags |= SocialStateForZone.JoinOfficerChat;
            if (IsMuted(guild.Model.Id, ChatChannel, character))
                flags |= SocialStateForZone.GuildChatMuted;
            if (IsMuted(guild.Model.Id, OfficerChatChannel, character))
                flags |= SocialStateForZone.OfficerChatMuted;
            return (guild.Model.Id, flags, guild.Model.Name);
        }

        // ---- Helpers -------------------------------------------------------------------------------------------------

        private static uint? RankByName(string name) => name?.Trim().ToLowerInvariant() switch
        {
            "leader" => LeaderRank,
            "officer" => OfficerRank,
            "member" => MemberRank,
            _ => null
        };

        private Guild GuildOf(ulong character)
            => guildOf.TryGetValue(character, out ulong id) && guilds.TryGetValue(id, out Guild guild) ? guild : null;

        private static uint Level(Guild guild, uint rank) => guild.Ranks.FirstOrDefault(r => r.Id == rank)?.Level ?? 99u;

        private static bool Has(Guild guild, ulong character, string permission)
            => guild.Members.TryGetValue(character, out var member)
                && (member.Rank == LeaderRank || permission == "ViewGuildInvites"
                    || guild.Ranks.FirstOrDefault(r => r.Id == member.Rank)?.Permissions.Contains(permission) == true);

        /// <summary>The connected characters among these guids.</summary>
        private List<OnlineCharacter> Online(IEnumerable<ulong> guids)
            => guids.Select(hub.Presence.Find).Where(c => c is { Connected: true }).ToList();
    }
}
