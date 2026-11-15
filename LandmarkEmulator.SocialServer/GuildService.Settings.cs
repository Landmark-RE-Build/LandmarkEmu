// GuildService.Settings.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// The guild's own texts: description, GuildGameData app data (tag, recruiting) and the message of the day.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        /// <summary>GuildDescriptionUpdate (0x0F): u64 guild, three strings, the text in the one that isn't empty. Needs UpdateDesc.</summary>
        private void SetDescription(OnlineCharacter player, GuildDescriptionUpdate request)
        {
            ulong guildId = request.GuildId;
            string text = LandmarkEmulator.Shared.Game.RichTextTokens.Neutralize(
                new[] { request.Text1, request.Text2, request.Text3 }.LastOrDefault(x => !string.IsNullOrEmpty(x)) ?? "");
            if (text.Length > 1000)
                text = text.Substring(0, 1000);
            Guild guild = GuildOf(player.Guid);
            if (guild == null || guild.Model.Id != guildId || !Has(guild, player.Guid, "UpdateDesc"))
                return;
            guild.Model.Description = text;
            SaveGuild(guild);
            ResendGuild(guild);
            log.Info($"{player} set guild {guildId}'s description.");
        }

        /// <summary>GuildUpdateAppDataField (0x11): u64 guild, the GuildGameData XML. Needs UpdateDesc.</summary>
        private void SetAppData(OnlineCharacter player, GuildUpdateAppDataField request)
        {
            ulong guildId = request.GuildId;
            string xml = request.Xml ?? "";
            if (xml.Length > 2000 || !xml.TrimStart().StartsWith("<GuildGameData"))
                return;
            Guild guild = GuildOf(player.Guid);
            if (guild == null || guild.Model.Id != guildId || !Has(guild, player.Guid, "UpdateDesc"))
                return;
            guild.Model.AppData = xml;
            SaveGuild(guild);
            ResendGuild(guild);
            log.Info($"{player} set guild {guildId}'s app data ({xml.Length} chars).");
        }

        /// <summary>Message of the day (needs UpdateMotd; at most 500 characters).</summary>
        private void SetMotd(OnlineCharacter player, string motd)
        {
            motd = motd.Length > 500 ? motd.Substring(0, 500) : motd;
            Guild guild = GuildOf(player.Guid);
            if (guild == null || !Has(guild, player.Guid, "UpdateMotd"))
                return;
            guild.Model.Motd = motd;
            SaveGuild(guild);
            ulong id = guild.Model.Id;
            SendToMembers(guild, new GuildMotdUpdate { GuildId = id, Motd = motd, By = player.Name });
        }
    }
}
