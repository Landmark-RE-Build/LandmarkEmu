// Guilds.Chat.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// Guild and officer chat: who hears a line (online members, officers with JoinOfficerChat), and muting members on
// either channel.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>
        /// Officer chat (channel 6): the online members of the sender's guild whose rank has JoinOfficerChat - the same
        /// members whose client joined the channel. Nobody when the sender can't use it.
        /// </summary>
        public static List<Player> OfficersOf(Player session)
        {
            Guild guild;
            lock (sync)
            {
                EnsureLoaded();
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || !Has(guild, session.PlayerGuid, JoinOfficerChat))
                    return new List<Player>();
            }
            List<Player> online = OnlineMembers(guild);
            lock (sync)
                return online.Where(s => Has(guild, s.PlayerGuid, JoinOfficerChat)).ToList();
        }

        /// <summary>Is this member muted on guild channel 5 / 6? (Chat drops their lines.)</summary>
        public static bool IsMuted(Player session, ushort channel)
        {
            lock (sync)
            {
                ulong guild = guildOf.GetValueOrDefault(session.PlayerGuid);
                if (guild == 0 || !mutes.TryGetValue((guild, channel, session.PlayerGuid), out DateTime until))
                    return false;
                if (until > GameClock.UtcNow)
                    return true;
                mutes.Remove((guild, channel, session.PlayerGuid));
                return false;
            }
        }

        /// <summary>
        /// GuildRequestMutePlayer (0x10; "/guild_debug mute_member &lt;guild id&gt; &lt;member guid&gt; [guildchat] [minutes]"
        /// and unmute_member — both ids are parsed as decimal numbers (FUN_1432dc490 / FUN_142d04f30), "guildchat" picks
        /// channel 5 and anything else channel 6; chat command FUN_1432fbb50 -> FUN_142e5ae70, serializer FUN_142e44450): {u64 guild, u32 channel (5 guild /
        /// 6 officer), u32 duration (-1 = until unmuted), string member name, string requester name, u8 mute}. The client
        /// sends it only when the requester's rank has MuteGuildChat / MuteOfficerChat and is above the member's rank
        /// (else "Guild.InsufficientRank"); the server checks the same. The client has no reply text for it, so the
        /// result is a plain system line.
        /// </summary>
        private static void Mute(Player session, GuildRequestMutePlayer request)
        {
            ulong guildId = request.GuildId;
            uint channel = request.Channel;
            uint minutes = request.Minutes;
            string name = (request.Member ?? "").Trim();
            bool mute = request.Mute;
            string permission = channel == ChatChannel ? MuteGuildChat : channel == OfficerChatChannel ? MuteOfficerChat : null;
            ulong target;
            lock (sync)
            {
                Guild guild = GuildOf(session.PlayerGuid);
                if (guild == null || guild.Model.Id != guildId || permission == null || !Has(guild, session.PlayerGuid, permission))
                    return;
                target = guild.Members.FirstOrDefault(m => string.Equals(m.Value.Name, name, StringComparison.OrdinalIgnoreCase)).Key;
                if (target == 0 || target == session.PlayerGuid
                    || Level(guild, guild.Members[session.PlayerGuid].Rank) >= Level(guild, guild.Members[target].Rank))
                {
                    Chat.System(session, target == 0 ? $"{name} is not in your guild." : "You cannot mute that member.");
                    return;
                }
                var key = (guildId, (ushort)channel, target);
                if (mute)
                    mutes[key] = minutes == uint.MaxValue || minutes == 0 ? DateTime.MaxValue : GameClock.UtcNow.AddMinutes(minutes);
                else
                    mutes.Remove(key);
            }
            string where = channel == ChatChannel ? "guild chat" : "officer chat";
            Chat.System(session, mute ? $"{name} is muted in {where}." : $"{name} is no longer muted in {where}.");
            Player muted = PlayerManager.FindByGuid(target);
            if (muted != null)
                Chat.System(muted, mute ? $"You have been muted in {where}." : $"You are no longer muted in {where}.");
            log.Info($"{session.CharacterName} {(mute ? "muted" : "unmuted")} {name} in guild {guildId} channel {channel}"
                + (mute && minutes != uint.MaxValue && minutes != 0 ? $" for {minutes} min." : "."));
        }

        /// <summary>The online members of the player's guild (guild chat).</summary>
        public static List<Player> MembersOf(Player session)
        {
            Guild guild;
            lock (sync)
            {
                EnsureLoaded();
                guild = GuildOf(session.PlayerGuid);
            }
            return guild == null ? new List<Player>() : OnlineMembers(guild);
        }
    }
}
