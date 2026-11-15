// Guilds.Settings.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// The guild's own texts: description, GuildGameData app data (tag, recruiting) and the message of the day.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>
        /// GuildDescriptionUpdate (0x0F; Lua Guild.SetDescription FUN_143506e40, also RankSetDescription FUN_143509470,
        /// which in 0.589 sends the same packet with no rank in it): u64 guild, three strings, the text in the one that
        /// isn't empty. Needs UpdateDesc; the guild's members get the guild again (Description is in its core).
        /// </summary>
        private static void SetDescription(Player session, GuildDescriptionUpdate request)
        {
            ulong guildId = request.GuildId;
            string text = Shared.Game.RichTextTokens.Neutralize(
                new[] { request.Text1, request.Text2, request.Text3 }.LastOrDefault(x => !string.IsNullOrEmpty(x)) ?? "");
            if (text.Length > 1000)
                text = text.Substring(0, 1000);
            Guild guild;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || guild.Model.Id != guildId || !Has(guild, session.PlayerGuid, "UpdateDesc"))
                    return;
                guild.Model.Description = text;
            }
            Db.Characters.SaveFields(new GuildModel { Id = guildId },
                model => model.Description = text, nameof(GuildModel.Description));
            ResendGuild(guild);
            log.Info($"{session.CharacterName} set guild {guildId}'s description.");
        }

        /// <summary>
        /// GuildUpdateAppDataField (0x11; Lua Guild.SetTag FUN_143506b50): u64 guild, string — the whole GuildGameData XML (GuildEmblem, RecruitZinger, RecruitDescription, RatingReq, OpenToApps, GuildKeywords
        /// = the tag). Needs UpdateDesc; stored as is and sent back in the guild core.
        /// </summary>
        private static void SetAppData(Player session, GuildUpdateAppDataField request)
        {
            ulong guildId = request.GuildId;
            string xml = request.Xml ?? "";
            if (xml.Length > 2000 || !xml.TrimStart().StartsWith("<GuildGameData"))
                return;
            Guild guild;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || guild.Model.Id != guildId || !Has(guild, session.PlayerGuid, "UpdateDesc"))
                    return;
                guild.Model.AppData = xml;
            }
            Db.Characters.SaveFields(new GuildModel { Id = guildId },
                model => model.AppData = xml, nameof(GuildModel.AppData));
            ResendGuild(guild);
            log.Info($"{session.CharacterName} set guild {guildId}'s app data ({xml.Length} chars).");
        }


        private static void SetMotd(Player session, string motd)
        {
            motd = motd.Length > 500 ? motd.Substring(0, 500) : motd;
            Guild guild;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || !Has(guild, session.PlayerGuid, "UpdateMotd"))
                    return;
                guild.Model.Motd = motd;
            }
            ulong id = guild.Model.Id;
            Db.Characters.SaveFields(new GuildModel { Id = id },
                model => model.Motd = motd, nameof(GuildModel.Motd));
            SendToMembers(guild, new GuildMotdUpdate { GuildId = id, Motd = motd, By = session.CharacterName });
        }
    }
}
