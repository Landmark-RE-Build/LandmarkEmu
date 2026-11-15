// GuildService.Ranks.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// Ranks and their order: the default ranks, ranks stored as JSON, the rank editor (GuildUpdateRank), promoting /
// demoting members and handing on the leadership.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        private static List<Rank> DefaultRanks() => new()
        {
            new Rank { Id = LeaderRank, Level = 1, Name = "Leader", Permissions = AllPermissions.ToList() },
            new Rank { Id = OfficerRank, Level = 2, Name = "Officer", Permissions = OfficerPermissions.ToList() },
            new Rank { Id = MemberRank, Level = 3, Name = "Member", Permissions = new() { "ViewGuildInvites" } },
        };

        private static List<Rank> ParseRanks(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return DefaultRanks();
            try
            {
                var ranks = System.Text.Json.JsonSerializer.Deserialize<List<Rank>>(json);
                if (ranks == null || !ranks.Any(r => r.Id == LeaderRank) || !ranks.Any(r => r.Id == MemberRank))
                    return DefaultRanks();
                foreach (Rank rank in ranks)
                    if (rank.Id == LeaderRank)
                        rank.Permissions = AllPermissions.ToList();
                    else if (rank.Id == OfficerRank && !rank.Permissions.Any(x => x is JoinOfficerChat or MuteGuildChat or MuteOfficerChat))
                        rank.Permissions.AddRange(new[] { JoinOfficerChat, MuteGuildChat });
                return ranks;
            }
            catch (System.Text.Json.JsonException)
            {
                return DefaultRanks();
            }
        }

        /// <summary>
        /// GuildUpdateRank (0x0E): u64 guild, the edited rank {u32 level, string name, u32, string, u32, u32 n × permission,
        /// u32, u32, u32 n × {…}, string, u32 rank id (0 = new)}, u32 action (1 set, 2 remove). Needs ModifyRanks.
        /// </summary>
        private void UpdateRank(OnlineCharacter player, GuildUpdateRankRequest request)
        {
            ulong guildId = request.GuildId;
            uint level = request.Level;
            string name = (request.Name ?? "").Trim();
            var permissions = request.Permissions.ToList();
            if (request.ExtraCount != 0)
            {
                log.Debug($"Guild rank update from {player} with extra entries: {BitConverter.ToString(request.Source.ToArray())}");
                return;
            }
            uint rankId = request.RankId;
            uint action = request.Action;
            Guild guild = GuildOf(player.Guid);
            if (guild == null || guild.Model.Id != guildId || !Has(guild, player.Guid, "ModifyRanks"))
                return;
            Rank existing = guild.Ranks.FirstOrDefault(x => x.Id == rankId);
            // A member below the leader who was given ModifyRanks edits only the ranks below their own, keeps the ranks
            // they set below their own, and grants only permissions they have [I: live's rule is not traced yet]. Before,
            // such an officer could give their own rank DisbandGuild, TransferGuildLeadership or KickFromGuild and
            // level 2, or strip the ranks above them.
            uint editorRank = guild.Members[player.Guid].Rank;
            if (editorRank != LeaderRank)
            {
                uint own = Level(guild, editorRank);
                if (existing != null && Level(guild, existing.Id) <= own)
                {
                    log.Info($"{player} may not change guild {guild.Model.Id}'s rank {existing.Id} (not below their own).");
                    return;
                }
                level = Math.Max(level, own + 1);
                permissions = permissions.Where(p => Has(guild, player.Guid, p)).ToList();
            }
            var moved = new List<ulong>();
            Rank changed;
            bool created = false;
            if (action == 2)
            {
                if (existing == null || rankId == LeaderRank || rankId == MemberRank)
                    return;
                guild.Ranks.Remove(existing);
                foreach (var m in guild.Members.Where(m => m.Value.Rank == rankId).ToList())
                {
                    guild.Members[m.Key] = (m.Value.Name, MemberRank);
                    moved.Add(m.Key);
                }
                changed = existing;
            }
            else
            {
                if (name.Length == 0 || name.Length > 32
                    || guild.Ranks.Any(x => x.Id != rankId && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
                    return;
                var allowed = permissions.Where(AllPermissions.Contains).Distinct().ToList();
                if (existing == null)
                {
                    if (guild.Ranks.Count >= 10)
                        return;
                    existing = new Rank { Id = Math.Max(4u, guild.Ranks.Max(x => x.Id) + 1) };
                    guild.Ranks.Add(existing);
                    created = true;
                }
                existing.Name = name;
                existing.Level = existing.Id == LeaderRank ? 1u : Math.Clamp(level, 2u, 20u);
                existing.Permissions = existing.Id == LeaderRank ? AllPermissions.ToList() : allowed;
                changed = existing;
            }
            SaveGuild(guild);
            foreach (ulong m in moved)
                hub.Store.SetGuildMember(m, guild.Model.Id, MemberRank);
            SendToMembers(guild, BuildRank(guild.Model.Id, changed.Id, changed.Level, changed.Name, changed.Permissions.ToArray(),
                action == 2 ? 2u : 1u));
            if (moved.Count > 0)
                ResendGuild(guild);
            AddLog(guild, action == 2 ? LogDeleteRank : created ? LogCreateRank : LogUpdateRank, player.Name, "", changed.Id);
            // Officer chat follows the rank's permissions.
            PushZoneState(guild.Members.Keys);
            log.Info($"{player} {(action == 2 ? "removed" : "set")} guild {guild.Model.Id} rank {changed.Id} '{changed.Name}' "
                + $"(level {changed.Level}, {changed.Permissions.Count} permissions).");
        }

        /// <summary>
        /// GuildChangeMemberRank (0x0A): u64 guild, u64 member, string, u64, string, u32, string, u8, u8, u32. Needs
        /// ChangeMemberRank and a member below the changer; a named rank of ours is used, else one step Member ↔ Officer.
        /// </summary>
        private void ChangeRank(OnlineCharacter player, GuildChangeMemberRankRequest request)
        {
            ulong target = request.MemberGuid;
            string a = request.Rank;
            string b = request.Comment;
            Guild guild = GuildOf(player.Guid);
            if (guild == null || !Has(guild, player.Guid, "ChangeMemberRank")
                || !guild.Members.TryGetValue(target, out var member)
                || Level(guild, member.Rank) <= Level(guild, guild.Members[player.Guid].Rank))
            {
                Notify(player, NotifyChangeRankFailed, guild?.Model.Name ?? "");
                return;
            }
            uint? named = new[] { a, b }
                .Select(n => guild.Ranks.FirstOrDefault(x => string.Equals(x.Name, n?.Trim(), StringComparison.OrdinalIgnoreCase))?.Id ?? RankByName(n))
                .FirstOrDefault(x => x != null && x != member.Rank);
            uint newRank = named ?? (member.Rank == MemberRank ? OfficerRank : MemberRank);
            if (GuildRankChanges.IsLeadershipTransfer(newRank, guild.Members[player.Guid].Rank, guild.Model.LeaderGuid == player.Guid, LeaderRank))
            {
                TransferLeadership(player, guild, target);
                return;
            }
            if (newRank == LeaderRank || (Level(guild, newRank) <= Level(guild, guild.Members[player.Guid].Rank)
                && guild.Members[player.Guid].Rank != LeaderRank))
            {
                Notify(player, NotifyChangeRankFailed, guild.Model.Name);
                return;
            }
            uint oldRank = member.Rank;
            guild.Members[target] = (member.Name, newRank);
            hub.Store.SetGuildMember(target, guild.Model.Id, newRank);
            // Level 1 is the top: a smaller level is a promotion.
            AddLog(guild, Level(guild, newRank) < Level(guild, oldRank) ? LogPromoted : LogDemoted, player.Name, member.Name, 0, newRank);
            // The packet's tail (string +0x68, bool +0x80, bool +0x81, u32 +0x84) is the model's: the client drops a body that
            // stops short, so without it no member's roster moved until a relog (phaseE3-wire-b.md F1).
            SendToMembers(guild, ChangeRankMessage(guild.Model.Id, target, member.Name, player.Guid, player.Name, newRank));
            PushZoneState(new[] { target });
            log.Info($"{player} set {member.Name}'s guild rank to {guild.Ranks.FirstOrDefault(x => x.Id == newRank)?.Name ?? newRank.ToString()}.");
        }

        /// <summary>
        /// The leader hands the guild on (<see cref="GuildRankChanges"/>): the member becomes leader, the old leader takes
        /// the member's former rank [I], both rank changes go to the guild, the log gets Guild.NewLeader, and everyone gets
        /// the guild again (its leader field).
        /// </summary>
        private void TransferLeadership(OnlineCharacter player, Guild guild, ulong target)
        {
            var member = guild.Members[target];
            uint formerRank = GuildRankChanges.FormerLeaderRank(member.Rank, LeaderRank, MemberRank);
            guild.Members[target] = (member.Name, LeaderRank);
            guild.Members[player.Guid] = (guild.Members[player.Guid].Name, formerRank);
            guild.Model.LeaderGuid = target;
            hub.Store.SetGuildMember(target, guild.Model.Id, LeaderRank);
            hub.Store.SetGuildMember(player.Guid, guild.Model.Id, formerRank);
            foreach ((ulong who, string name, uint rank) in new[] { (target, member.Name, LeaderRank), (player.Guid, player.Name, formerRank) })
                SendToMembers(guild, ChangeRankMessage(guild.Model.Id, who, name, player.Guid, player.Name, rank));
            AddLog(guild, LogNewLeader, "", member.Name);
            SaveGuild(guild);
            ResendGuild(guild);
            PushZoneState(new[] { target, player.Guid });
            log.Info($"{player} handed the leadership of guild {guild.Model.Id} to {member.Name}.");
        }
    }
}
