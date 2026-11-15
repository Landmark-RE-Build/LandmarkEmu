// Guilds.Ranks.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// Ranks and their order: the default ranks, ranks stored as JSON, the rank editor (GuildUpdateRank), promoting /
// demoting members and handing on the leadership.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>The three ranks every guild starts with (Leader 1, Officer 3, Member 2).</summary>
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
                // Guilds saved before the chat permissions existed: the leader holds every permission, the stock
                // Officer rank gets officer chat (it never had any of the three, and the rank editor can't add them).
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
        /// Sets the message of the day (needs UpdateMotd; at most 500 characters), saves it and sends it to online members.
        /// </summary>
        /// <summary>
        /// GuildUpdateRank from the guild window (0x0E; Lua Guild.RankAdd / RankSetName / RankAddPermission /
        /// RankRemovePermission / RankToggleAllPermissions / RankRemove, FUN_143508990 …): u64 guild, the edited rank as
        /// the client now has it {u32 level, string name, u32, string, u32, u32 n × permission, u32, u32, u32 n × {…},
        /// string, u32 rank id (0 = new)}, u32 action (1 set, 2 remove). Needs ModifyRanks. The leader's rank keeps every
        /// permission; the Leader and Member ranks can't be removed; members of a removed rank become Members. Every
        /// online member gets the rank back (action 1, or 2 when removed).
        /// </summary>
        private static void UpdateRank(Player session, GuildUpdateRankRequest request)
        {
            ulong guildId = request.GuildId;
            uint level = request.Level;
            string name = (request.Name ?? "").Trim();
            var permissions = request.Permissions.ToList();
            uint skip = request.ExtraCount;
            if (skip != 0)
            {
                log.Debug($"Guild rank update from {session.CharacterName} with {skip} extra entries: {BitConverter.ToString(request.Source.ToArray())}");
                return;
            }
            uint rankId = request.RankId;
            uint action = request.Action;
            Guild guild;
            Rank changed;
            bool created = false;
            var moved = new List<ulong>();
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || guild.Model.Id != guildId || !Has(guild, session.PlayerGuid, "ModifyRanks"))
                    return;
                Rank existing = guild.Ranks.FirstOrDefault(x => x.Id == rankId);
                // A member below the leader who was given ModifyRanks edits only the ranks below their own, keeps the ranks
                // they set below their own, and grants only permissions they have [I: live's rule is not traced yet]. Before,
                // such an officer could give their own rank DisbandGuild, TransferGuildLeadership or KickFromGuild and
                // level 2, or strip the ranks above them.
                uint editorRank = guild.Members[session.PlayerGuid].Rank;
                if (editorRank != LeaderRank)
                {
                    uint own = Level(guild, editorRank);
                    if (existing != null && Level(guild, existing.Id) <= own)
                    {
                        log.Info($"{session.CharacterName} may not change guild {guild.Model.Id}'s rank {existing.Id} (not below their own).");
                        return;
                    }
                    level = Math.Max(level, own + 1);
                    permissions = permissions.Where(p => Has(guild, session.PlayerGuid, p)).ToList();
                }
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
                    if (name.Length == 0 || name.Length > 32 || guild.Ranks.Any(x => x.Id != rankId && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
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
                    // The leader stays at the top with every permission; other ranks sit below it.
                    existing.Level = existing.Id == LeaderRank ? 1u : Math.Clamp(level, 2u, 20u);
                    existing.Permissions = existing.Id == LeaderRank ? AllPermissions.ToList() : allowed;
                    changed = existing;
                }
            }
            SaveRanks(guild);
            foreach (ulong m in moved)
                Db.Characters.SaveFields(new GuildMemberModel { CharacterId = m, GuildId = guild.Model.Id },
                    model => model.RankId = MemberRank, nameof(GuildMemberModel.RankId));
            SendToMembers(guild, BuildRank(guild.Model.Id, changed.Id, changed.Level, changed.Name, changed.Permissions.ToArray(), action == 2 ? 2u : 1u));
            if (moved.Count > 0)
                ResendGuild(guild);
            AddLog(guild, action == 2 ? LogDeleteRank : created ? LogCreateRank : LogUpdateRank, session.CharacterName, "", changed.Id);
            log.Info($"{session.CharacterName} {(action == 2 ? "removed" : "set")} guild {guild.Model.Id} rank {changed.Id} '{changed.Name}' "
                + $"(level {changed.Level}, {changed.Permissions.Count} permissions).");
        }

        private static void SaveRanks(Guild guild)
        {
            string json;
            lock (sync)
                json = System.Text.Json.JsonSerializer.Serialize(guild.Ranks);
            guild.Model.Ranks = json;
            ulong id = guild.Model.Id;
            Db.Characters.SaveFields(new GuildModel { Id = id },
                model => model.Ranks = json, nameof(GuildModel.Ranks));
        }

        /// <summary>
        /// GuildChangeMemberRank (0x0A; Lua Guild.PromoteMember / DemoteMember → ChangeMemberRank FUN_143507e30, writer
        /// FUN_142e442b0): u64 guild, u64 member, string, u64, string (arg 3), u32, string (arg 4), u8, u8, u32. Needs
        /// ChangeMemberRank and a member below the changer. A rank named in the strings is used when it is one of ours;
        /// otherwise the member moves one step (Member ↔ Officer). The guild gets ChangeMemberRank back (reader
        /// FUN_142e457c0: u64 guild, u64 member, string, u64 by, string by name, u32 rank) and the roster updates.
        /// </summary>
        private static void ChangeRank(Player session, GuildChangeMemberRankRequest request)
        {
            ulong target = request.MemberGuid;
            string a = request.Rank;
            string b = request.Comment;
            log.Info($"{session.CharacterName}: guild rank change for 0x{target:X} ('{a}', '{b}').");
            Guild guild;
            uint newRank, oldRank = 0;
            string name;
            bool transfer = false;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || !Has(guild, session.PlayerGuid, "ChangeMemberRank")
                    || !guild.Members.TryGetValue(target, out var member)
                    || Level(guild, member.Rank) <= Level(guild, guild.Members[session.PlayerGuid].Rank))
                {
                    Notify(session, NotifyChangeRankFailed, guild?.Model.Name ?? "");
                    return;
                }
                uint? named = new[] { a, b }.Select(n => guild.Ranks.FirstOrDefault(r => string.Equals(r.Name, n?.Trim(), StringComparison.OrdinalIgnoreCase))?.Id ?? RankByName(n))
                    .FirstOrDefault(x => x != null && x != member.Rank);
                newRank = named ?? (member.Rank == MemberRank ? OfficerRank : MemberRank);
                // The leader's confirmed "Transfer Guild Leadership" (GuildRankChanges): handled below, outside the lock.
                transfer = GuildRankChanges.IsLeadershipTransfer(newRank, guild.Members[session.PlayerGuid].Rank,
                    guild.Model.LeaderId == session.PlayerGuid, LeaderRank);
                // Nobody else becomes leader this way, nor reaches the changer's own rank unless they lead.
                if (!transfer && (newRank == LeaderRank || (Level(guild, newRank) <= Level(guild, guild.Members[session.PlayerGuid].Rank)
                    && guild.Members[session.PlayerGuid].Rank != LeaderRank)))
                {
                    Notify(session, NotifyChangeRankFailed, guild.Model.Name);
                    return;
                }
                name = member.Name;
                oldRank = member.Rank;
                if (!transfer)
                    guild.Members[target] = (member.Name, newRank);
            }
            if (transfer)
            {
                TransferLeadership(session, guild, target);
                return;
            }
            uint rank = newRank;
            Db.Characters.SaveFields(new GuildMemberModel { CharacterId = target },
                model => model.RankId = rank, nameof(GuildMemberModel.RankId));
            SendToMembers(guild, BuildChangeRank(guild.Model.Id, target, name, session.PlayerGuid, session.CharacterName ?? "", rank));
            // Level 1 is the top: a smaller level is a promotion.
            bool promoted;
            lock (sync)
                promoted = Level(guild, rank) < Level(guild, oldRank);
            AddLog(guild, promoted ? LogPromoted : LogDemoted, session.CharacterName, name, 0, rank);
            log.Info($"{session.CharacterName} set {name}'s guild rank to {guild.Ranks.FirstOrDefault(r => r.Id == rank)?.Name ?? rank.ToString()}.");
        }

        /// <summary>
        /// The leader hands the guild on (<see cref="GuildRankChanges"/>): the member becomes leader, the old leader takes
        /// the member's former rank [I], both rank changes go to the guild, the log gets Guild.NewLeader, and everyone gets
        /// the guild again (its leader field).
        /// </summary>
        private static void TransferLeadership(Player session, Guild guild, ulong target)
        {
            string name, leaderName;
            uint formerRank;
            lock (sync)
            {
                var member = guild.Members[target];
                name = member.Name;
                formerRank = GuildRankChanges.FormerLeaderRank(member.Rank, LeaderRank, MemberRank);
                leaderName = guild.Members[session.PlayerGuid].Name;
                guild.Members[target] = (member.Name, LeaderRank);
                guild.Members[session.PlayerGuid] = (leaderName, formerRank);
                guild.Model.LeaderId = target;
            }
            ulong guildId = guild.Model.Id, leader = session.PlayerGuid;
            Db.Characters.Save(c =>
            {
                var model = new GuildModel { Id = guildId };
                c.Guild.Attach(model);
                model.LeaderId = target;
                c.MarkModified(model, nameof(model.LeaderId));
                foreach ((ulong who, uint rank) in new[] { (target, LeaderRank), (leader, formerRank) })
                {
                    var row = new GuildMemberModel { CharacterId = who };
                    c.GuildMember.Attach(row);
                    row.RankId = rank;
                    c.MarkModified(row, nameof(row.RankId));
                }
            });
            foreach ((ulong who, string whoName, uint rank) in new[] { (target, name, LeaderRank), (leader, leaderName, formerRank) })
                SendToMembers(guild, BuildChangeRank(guildId, who, whoName, leader, session.CharacterName ?? "", rank));
            AddLog(guild, LogNewLeader, "", name);
            ResendGuild(guild);
            log.Info($"{session.CharacterName} handed the leadership of guild {guildId} to {name}.");
        }
    }
}
