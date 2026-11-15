// GuildService.Chat.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// Guild and officer chat: who hears a line on any world, and muting members on either channel.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        private bool IsMuted(ulong guild, ushort channel, ulong member)
        {
            if (!mutes.TryGetValue((guild, channel, member), out DateTime until))
                return false;
            if (until > DateTime.UtcNow)
                return true;
            mutes.Remove((guild, channel, member));
            return false;
        }

        /// <summary>
        /// Who hears a guild (5) or officer (6) line from <paramref name="sender"/>: the guild's members online on any
        /// world (officer chat: those whose rank has JoinOfficerChat, and only when the sender's has it). Empty with
        /// <paramref name="muted"/> set when the sender is muted on that channel.
        /// </summary>
        public List<OnlineCharacter> ChatAudience(ulong sender, ushort channel, out bool muted)
        {
            muted = false;
            Guild guild = GuildOf(sender);
            if (guild == null)
                return new List<OnlineCharacter>();
            if (IsMuted(guild.Model.Id, channel, sender))
            {
                muted = true;
                return new List<OnlineCharacter>();
            }
            if (channel == OfficerChatChannel)
                return Has(guild, sender, JoinOfficerChat)
                    ? Online(guild.Members.Keys.Where(m => Has(guild, m, JoinOfficerChat)))
                    : new List<OnlineCharacter>();
            return Online(guild.Members.Keys);
        }

        /// <summary>
        /// GuildRequestMutePlayer (0x10): {u64 guild, u32 channel (5 / 6), u32 minutes (-1 = until unmuted), string member,
        /// string requester, u8 mute}. Needs MuteGuildChat / MuteOfficerChat and a member below the requester.
        /// </summary>
        private void Mute(OnlineCharacter player, GuildRequestMutePlayer request)
        {
            ulong guildId = request.GuildId;
            uint channel = request.Channel;
            uint minutes = request.Minutes;
            string name = (request.Member ?? "").Trim();
            bool mute = request.Mute;
            string permission = channel == ChatChannel ? MuteGuildChat : channel == OfficerChatChannel ? MuteOfficerChat : null;
            Guild guild = GuildOf(player.Guid);
            if (guild == null || guild.Model.Id != guildId || permission == null || !Has(guild, player.Guid, permission))
                return;
            ulong target = guild.Members.FirstOrDefault(m => string.Equals(m.Value.Name, name, StringComparison.OrdinalIgnoreCase)).Key;
            if (target == 0 || target == player.Guid
                || Level(guild, guild.Members[player.Guid].Rank) >= Level(guild, guild.Members[target].Rank))
            {
                hub.SendTo(player, ClientPackets.SystemLine(target == 0 ? $"{name} is not in your guild." : "You cannot mute that member."));
                return;
            }
            var key = (guildId, (ushort)channel, target);
            if (mute)
                mutes[key] = minutes == uint.MaxValue || minutes == 0 ? DateTime.MaxValue : DateTime.UtcNow.AddMinutes(minutes);
            else
                mutes.Remove(key);
            string where = channel == ChatChannel ? "guild chat" : "officer chat";
            hub.SendTo(player, ClientPackets.SystemLine(mute ? $"{name} is muted in {where}." : $"{name} is no longer muted in {where}."));
            if (hub.Presence.Find(target) is { Connected: true } muted)
                hub.SendTo(muted, ClientPackets.SystemLine(mute ? $"You have been muted in {where}." : $"You are no longer muted in {where}."));
            PushZoneState(new[] { target });
            log.Info($"{player} {(mute ? "muted" : "unmuted")} {name} in guild {guildId} channel {channel}"
                + (mute && minutes != uint.MaxValue && minutes != 0 ? $" for {minutes} min." : "."));
        }
    }
}
