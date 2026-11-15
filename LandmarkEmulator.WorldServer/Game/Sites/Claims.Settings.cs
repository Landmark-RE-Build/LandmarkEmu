// Claims.Settings.cs: part of the partial class Claims (main file: Claims.cs).
//
// The owner's site settings: tags, time of day, music, name and welcome message (applied once typing pauses, checked
// against the client's word blacklist), and the dev rename.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>
        /// The site's tags (Build Site Management): saved and sent to everyone on the landscape as ClaimInfoUpdate kind 4,
        /// which puts the record's first string into the site's tags (client claim +0x3e8) and has the client re-ask
        /// whether it may vote for contests ("Claims;Contests"). Tags starting with "contest_" are the client's own
        /// contest markers. A site published to the gallery keeps its listing's tags in step (Commerce).
        /// </summary>
        public static void SetTags(Player player, ulong claimId, string tags)
        {
            Player session = player;
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null)
                return;
            tags = (tags ?? "").Trim();
            if (tags.Length > MaxTags)
                tags = tags[..MaxTags];
            claim.Tags = tags;
            ulong id = claim.Id;
            Db.World.SaveFields(new ClaimModel { Id = id },
                model => model.Tags = tags, nameof(ClaimModel.Tags));
            ZonePacket update = ZonePacket.Of(InfoUpdate(claim, InfoTags));
            PlayerManager.InZone(claim.ZoneId).Where(o => o != session).SendToAll(update);
            if (session.ZoneId != claim.ZoneId)
                session.Send(update);
            log.Info($"{session.CharacterName} set site {id} tags to \"{tags}\".");
        }

        /// <summary>
        /// The site's time-of-day settings (Site Management, the build-mode time panel), saved and sent to everyone who
        /// sees the site. Who may: the 0.695 client sends ClaimsPacketSetClaimTime only when the player has bit 0x10 on the
        /// site (FUN_142dd15d0: FUN_142d98cc0(claim, player, 0x10), Ultimate Power, <see cref="PermissionBuild"/>; the
        /// 0.589 FUN_142d33d30 had no check) and applies the change on its own screen first, so the server accepts the owner
        /// and Ultimate Power builders alike. Anyone else gets the client's Claim.SetTime.Error (577525 "You cannot change
        /// the Time Settings on this Build Site.", a key no client code names) and the site's current time back. Until
        /// 2026-10-26 only the owner was accepted and a builder's change was dropped silently (trace/0695/phaseE3-text.md F1).
        /// </summary>
        internal static bool MaySetTime(ClaimModel claim, ulong player) => (PermissionsFor(claim, player) & PermissionBuild) == PermissionBuild;

        public static void SetTime(Player player, ulong claimId, int hour, float rate, int visitorHour, float visitorRate)
        {
            Player session = player;
            ClaimModel claim = claimId != 0 ? Get(claimId)
                : ClaimAt(session.ZoneId, session.Position) is ulong here ? Get(here) : OwnedClaim(session, 0);
            if (claim == null)
                return;
            if (!MaySetTime(claim, session.PlayerGuid))
            {
                log.Info($"{session.CharacterName} may not set the time of site {claim.Id}: refused.");
                SystemMessages.ShowKey(session, "Claim.SetTime.Error");
                session.Send(InfoUpdate(claim, InfoTime));
                return;
            }
            // Hours as the client applies them on walking in (FUN_143d939c0): -1 = the world clock ("Game Time" / "Custom
            // Speed" in the build-mode time panel), -2 = the player's own PC clock (FUN_143d93bc0; no menu entry in 0.695,
            // Lua only), 0-23 = time stopped at that hour. Anything else is treated as the world clock.
            static int Hour(int h) => h is >= -2 and <= 23 ? h : -1;
            // Speeds as the client clamps them (FUN_143d93b90: 0.25 - 1000; the panel's slider runs 1 - 1000, BuildModeTimeWidget
            // container.as; dev post "Claim Time Controls": time can run up to 1000 times faster). Until 2026-10-18 the
            // server reset anything over 100 to 1 and sent that back at once (ClaimInfoUpdate 0x15), so Custom Speed above
            // 100 never took.
            static float Rate(float r) => float.IsFinite(r) ? Math.Clamp(r, 0.25f, 1000f) : 1f;
            (claim.TimeHour, claim.TimeRate) = (Hour(hour), Rate(rate));
            (claim.VisitorTimeHour, claim.VisitorTimeRate) = (Hour(visitorHour), Rate(visitorRate));
            ulong id = claim.Id;
            (int h1, float r1, int h2, float r2) = (claim.TimeHour, claim.TimeRate, claim.VisitorTimeHour, claim.VisitorTimeRate);
            Db.World.Save(c =>
            {
                var model = new ClaimModel { Id = id };
                c.Claim.Attach(model);
                (model.TimeHour, model.TimeRate, model.VisitorTimeHour, model.VisitorTimeRate) = (h1, r1, h2, r2);
                c.MarkModified(model, nameof(model.TimeHour), nameof(model.TimeRate), nameof(model.VisitorTimeHour), nameof(model.VisitorTimeRate));
            });
            log.Info($"{session.CharacterName} set site {id} time: owner {h1} h ×{r1}, visitors {h2} h ×{r2}.");
            // Only the time block changes: the small info update instead of the whole site record.
            PlayerManager.InZone(claim.ZoneId).SendToAll(InfoUpdate(claim, InfoTime));
        }

        /// <summary>The client keeps at most 128 characters of a site's tags (FUN_142d33950).</summary>
        private const int MaxTags = 128;

        /// <summary>
        /// The music a site plays for players walking in (client claim +0xf4, played by FUN_142d29390 through
        /// FUN_14347e590): chosen by the owner in Build Site Management, kept as the owner's <see cref="Unlocks.SiteMusic"/>
        /// (one site per player). 0 = the area's own music.
        /// </summary>
        private static uint MusicOf(ClaimModel claim)
            => Unlocks.ValuesOfAnyone(claim.OwnerGuid, Unlocks.SiteMusic).FirstOrDefault();

        /// <summary>The owner picked the site's music: save it and tell everyone on the landscape (ClaimInfoUpdate 0x16).</summary>
        public static void SetMusic(Player session, ulong claimId, uint music)
        {
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null)
                return;
            Unlocks.Set(session, Unlocks.SiteMusic, music);
            PlayerManager.InZone(claim.ZoneId).SendToAll(InfoUpdate(claim, InfoMusic));
            log.Info($"{session.CharacterName} set site {claim.Id} music to {music}.");
        }

        /// <summary>Dev/testing: renames the player's first site through <see cref="SetName"/>.</summary>
        public static void DevRename(Player session, string name)
        {
            ClaimModel claim;
            lock (sync)
                claim = claims.FirstOrDefault(c => c.OwnerGuid == session.PlayerGuid);
            if (claim != null)
                SetName(session, claim.Id, name);
        }

        /// <summary>Longest site name the client keeps (it truncates to 128 characters itself).</summary>
        private const int MaxNameLength = 128;

        /// <summary>
        /// SetItemName (0x2A) from Build Site Management: the owner renames a site. The client has already shown the new
        /// name; the server checks it (owner, length, control characters, the client's word blacklist), saves it and
        /// sends the site to everyone. A refused name is put back with the same AOI update.
        /// </summary>
        private static void SetName(Player session, ulong claimId, string name)
        {
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null)
                return;
            // Site names show in other players' notification lines: typed rich-text tokens made harmless (L54).
            name = Shared.Game.RichTextTokens.Neutralize((name ?? "").Trim());
            string problem = name.Length == 0 ? "A build site needs a name."
                : name.Length > MaxNameLength ? $"Build site names can be at most {MaxNameLength} characters."
                : name.Any(char.IsControl) ? "That name has characters that aren't allowed."
                : IsBlacklisted(name) ? "That name isn't allowed." : null;
            if (problem != null)
            {
                Chat.System(session, problem);
                Resend(claim);
                return;
            }
            claim.Name = name;
            ulong id = claim.Id;
            Db.World.SaveFields(new ClaimModel { Id = id },
                model => model.Name = name, nameof(ClaimModel.Name));
            log.Info($"{session.CharacterName} renamed claim {id} to \"{name}\".");
            Resend(claim);
            Achievements.Progress(session, Achievements.CustomizeSiteName);
        }

        /// <summary>
        /// The site name and welcome message boxes send their text on every keystroke. Each change is applied (checked,
        /// saved, sent to everyone) only once typing has paused for <see cref="TypingPause"/>, so a half-typed name isn't
        /// refused and a sentence isn't broadcast letter by letter.
        /// </summary>
        /// <summary>SetItemName (0x2A): the new name is applied (<see cref="SetName"/>) once typing has paused.</summary>
        public static void Rename(Player player, ulong claimId, string name)
        {
            Player session = player;
            AfterTyping(claimId, false, () => SetName(session, claimId, name));
        }

        /// <summary>SetItemDescription (0x2B): the new welcome message is applied (<see cref="SetDescription"/>) once typing
        /// has paused.</summary>
        public static void Describe(Player player, ulong claimId, string text)
        {
            Player session = player;
            AfterTyping(claimId, true, () => SetDescription(session, claimId, text));
        }

        private static void AfterTyping(ulong claimId, bool description, Action apply)
        {
            long stamp = typingStamps.AddOrUpdate((claimId, description), 1, (_, v) => v + 1);
            GameClock.Delay(TypingPause).ContinueWith(_ =>
            {
                if (typingStamps.TryGetValue((claimId, description), out long latest) && latest == stamp)
                    apply();
            });
        }

        /// <summary>Longest welcome message kept (the column is 512 characters).</summary>
        private const int MaxDescriptionLength = 512;

        /// <summary>
        /// SetItemDescription (0x2B): the owner's welcome message ("Your Build Site's Epic Story"). Checked like names
        /// (line breaks allowed), saved and sent to everyone with the site.
        /// </summary>
        private static void SetDescription(Player session, ulong claimId, string text)
        {
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null)
                return;
            text = (text ?? "").Trim();
            string problem = text.Length > MaxDescriptionLength ? $"Welcome messages can be at most {MaxDescriptionLength} characters."
                : text.Any(c => char.IsControl(c) && c != '\n' && c != '\r') ? "That message has characters that aren't allowed."
                : IsBlacklisted(text) ? "That message isn't allowed." : null;
            if (problem != null)
            {
                Chat.System(session, problem);
                Resend(claim);
                return;
            }
            claim.Description = text;
            ulong id = claim.Id;
            Db.World.SaveFields(new ClaimModel { Id = id },
                model => model.Description = text, nameof(ClaimModel.Description));
            log.Info($"{session.CharacterName} set claim {id}'s welcome message.");
            Resend(claim);
        }

        /// <summary>
        /// The client's word blacklist (BlackListEntries.txt, through the shared GameTables facade), as used for character
        /// names. No table loaded (tests, tools): nothing is blocked.
        /// </summary>
        private static bool IsBlacklisted(string text) =>
            GameTables.BlackList?.Entries.Any(e =>
                e.RequiresExactMatch ? string.Equals(text, e.Word, StringComparison.OrdinalIgnoreCase)
                    : text.Contains(e.Word, StringComparison.OrdinalIgnoreCase)) ?? false;
    }
}
