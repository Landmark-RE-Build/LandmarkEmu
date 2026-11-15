namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Friends lists (stored per direction in character_friend; an accepted request fills both lists, <see cref="Mutual"/>).
    /// FriendBase 0x4D, u8 sub (client dispatcher in ClientFriendsDataManager; the layouts are the packet models of
    /// LandmarkEmulator.Protocol, Messages/Friend/, and the popup <see cref="CommandConfirmFriendRequest"/>):
    /// - 1 List {u32 count, FriendData × count} (FUN_14348cf60), sent once on world entry.
    /// - 2 Online {string name, u64 guid, bool} / 3 Offline {u64 guid}: sent only to players who list the one who
    ///   came or went.
    /// - 6 Add {FriendData} / 7 Remove {u64 guid}.
    /// FriendData (FUN_14348c040): name {3 × u32, string first, string last}, u64 guid, bool online; offline: u64
    /// last online (unix seconds); online: 4 × u32, bool (true skips 3 × u32), u32, bool, 5 × u32; then a string.
    /// Requests are Command 0x1E subs: 0x10 AddFriendRequest {string name, u64 guid} (by name from "/friend add Name",
    /// or empty name + guid from a player's menu), 0x12 RemoveFriendRequest {identity, u64 guid} (by name, or by guid from the menu), and the confirmation round trip
    /// 0x13 ConfirmFriendRequest (to the one asked) / 0x14 ConfirmFriendResponse (their answer), see
    /// <see cref="HandleAdd"/>.
    /// Part of the social service: callers outside it use <see cref="Social.SocialServices"/> (LocalSocialService runs
    /// this code; social-service.md §6 step 1).
    /// </summary>
    public static partial class Friends
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// FriendMessage (sub 8, reader FUN_14348c3a0, handler FUN_143492e90): {u8 code, u64 guid, name block player,
        /// name block new name}; the client shows its own text for the code with the name as [*player*]: 0x0C
        /// "Friend request failed.  Player [player] does not exist." (UI.FriendRequestInvalidName). Adding yourself or
        /// someone already listed the client refuses itself before sending (FUN_142cb1460: FriendYourself,
        /// FriendAlreadyOnList).
        /// </summary>
        private const byte MessageInvalidName = 0x0C;
        /// <summary>
        /// The other FriendMessage codes of a request (0.695 handler FUN_143542b80): 1 UI.FriendRequestAccepted "[*player*]
        /// has accepted your friend request." (9500), 2 UI.FriendRequestDeclined (9501), 3 UI.FriendRequestTimedOut "Your
        /// friend request for [*player*] has timed out." (9502), 5 UI.FriendRequested "Friend request sent to [*player*]."
        /// (9503), 8 NoFriendSpam.
        /// </summary>
        public const byte MessageAccepted = 1, MessageDeclined = 2, MessageTimedOut = 3, MessageRequested = 5, MessageNoSpam = 8;
        /// <summary>How long a request waits for its answer (ours, as group invites: the client has no timer of its own).</summary>
        public static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(2);
        /// <summary>Requests waiting for an answer: (asker, asked) → when they lapse.</summary>
        private static readonly Dictionary<(ulong From, ulong To), DateTime> pending = new();
        /// <summary>Client text 560713 "[*player*] has been removed from your friends list." (key FriendRemoved).</summary>
        private const uint FriendRemovedText = 560713;
        private const int MaxFriends = 200;

        /// <summary>World entry: the player's list, and an "online" note to everyone who lists them.</summary>
        public static void Enter(Player session)
        {
            var friends = Db.Characters.GetFriends(session.PlayerGuid);
            var online = OnlineByGuid();
            session.Send(new FriendList
            {
                Friends = friends.Select(f => FriendData.Of(f.Id, f.Name, online.ContainsKey(f.Id), f.LastOnline)).ToList(),
            });

            Watchers(session.PlayerGuid, online).SendToAll(new FriendOnline { Name = session.CharacterName, Guid = session.PlayerGuid });

            // Friend requests still waiting for this player come again: the client handed its unanswered popups to the
            // server at UI shutdown (ListNotifications) and gets them back no other way, so a relog lost the popup
            // (trace/0695/phaseE4-seen.md F1; the social service does the same, FriendService.Entered).
            List<ulong> askers;
            lock (pending)
                askers = pending.Where(p => p.Key.To == session.PlayerGuid && p.Value > GameClock.UtcNow).Select(p => p.Key.From).ToList();
            if (askers.Count > 0)
            {
                var names = Db.Characters.GetCharacterNames(askers);
                foreach (ulong asker in askers)
                    session.Send(ConfirmRequest(asker, online.TryGetValue(asker, out Player a) ? a.CharacterName : names.GetValueOrDefault(asker) ?? ""));
            }
        }

        /// <summary>World exit: an "offline" note to everyone who lists the player.</summary>
        public static void Leave(Player session)
        {
            Watchers(session.PlayerGuid, OnlineByGuid()).SendToAll(new FriendOffline { Guid = session.PlayerGuid });
        }

        /// <summary>
        /// AddFriendRequest (Command 0x10 {string name, u64 guid}): "/friend add Name" sends a name, the player menu sends a
        /// guid. The one asked has to agree (TASKS 5.4): live sent them CommandPacketConfirmFriendRequest (0x13), which the
        /// 0.695 client shows as a GAQ "Friend Invite" popup (handler case 0x13 → FUN_1433da6a0, GaqItemFriendInvite; its
        /// Accept / Refuse send 0x14 with 1 / 0, FUN_1433da1c0 / FUN_1433da270; with the player's own "Automatically Refuse
        /// Friend Requests" option, /autofriendsoff, the client refuses by itself). The asker gets FriendMessage 5 "Friend
        /// request sent to [player]."; the answer arrives in <see cref="HandleResponse"/>. Who is asked while offline:
        /// FriendMessage 3 "timed out" at once [I: the popup needs a client to show it]. Admin force-add adds without asking:
        /// <see cref="HandleAdminForce"/>.
        /// </summary>
        public static void HandleAdd(Player session, string requested, ulong guid)
        {
            string name = requested?.Trim() ?? "";
            var database = Db.Characters;
            CharacterModel target = name.Length > 0 ? database.FindCharacterByName(name)
                : guid != 0 ? database.GetCharacterById(guid).GetAwaiter().GetResult() : null;
            if (target?.DeleteTime != null)
                target = null;
            if (target == null)
            {
                session.Send(Message(MessageInvalidName, 0, name));
                log.Info($"{session.CharacterName} tried to add a friend named \"{name}\": no such player.");
                return;
            }
            if (target.Id == session.PlayerGuid)
            {
                SystemMessages.Show(session, 560744);   // FriendYourself: "You already think of yourself as a friend."
                return;
            }
            var friends = database.GetFriends(session.PlayerGuid);
            if (friends.Any(f => f.Id == target.Id))
            {
                SystemMessages.Show(session, 560710, ("player", target.Name));   // FriendAlreadyOnList
                return;
            }
            if (friends.Count >= MaxFriends)
            {
                Chat.System(session, "Your friends list is full.");
                return;
            }

            var online = OnlineByGuid();
            if (!online.TryGetValue(target.Id, out Player asked))
            {
                session.Send(Message(MessageTimedOut, target.Id, target.Name));
                log.Info($"{session.CharacterName} asked {target.Name} to be friends: offline, timed out at once.");
                return;
            }
            var key = (session.PlayerGuid, target.Id);
            lock (pending)
            {
                if (pending.TryGetValue(key, out DateTime lapses) && lapses > GameClock.UtcNow)
                {
                    session.Send(Message(MessageNoSpam, target.Id, target.Name));
                    return;
                }
                pending[key] = GameClock.UtcNow + RequestTimeout;
            }
            asked.Send(ConfirmRequest(session.PlayerGuid, session.CharacterName));
            session.Send(Message(MessageRequested, target.Id, target.Name));
            log.Info($"{session.CharacterName} asked {target.Name} to be friends.");
            ulong askerId = session.PlayerGuid;
            _ = GameClock.Delay(RequestTimeout).ContinueWith(_ =>
            {
                lock (pending)
                {
                    if (!pending.TryGetValue(key, out DateTime lapses) || lapses > GameClock.UtcNow)
                        return;
                    pending.Remove(key);
                }
                if (OnlineByGuid().TryGetValue(askerId, out Player asker))
                    asker.Send(Message(MessageTimedOut, target.Id, target.Name));
            });
        }

        /// <summary>The friend request popup to the one asked (Command 0x1E sub 0x13; its layout is the model's,
        /// <see cref="CommandConfirmFriendRequest"/>).</summary>
        public static CommandConfirmFriendRequest ConfirmRequest(ulong asker, string askerName) => CommandConfirmFriendRequest.Of(asker, askerName);

        /// <summary>
        /// ConfirmFriendResponse (Command 0x14, from the one asked; <see cref="CommandConfirmFriendResponse"/>: the asker and
        /// the answer, <see cref="CommandConfirmFriendResponse.TryGetAnswer"/>). Accepted: the asker's list gets them (FriendAdd) and
        /// FriendMessage 1, and, mutual (<see cref="Mutual"/>, live), their list gets the asker (FriendAdd with the asker's
        /// online state; the client shows "[asker] has been added as a friend."); caps and ignores as
        /// Internal/Social/FriendAccept.cs. Refused: FriendMessage 2. An answer to no waiting request (lapsed) is ignored.
        /// </summary>
        public static void HandleResponse(Player session, CommandConfirmFriendResponse response)
        {
            string body = BitConverter.ToString(response.Source.ToArray());
            if (!response.TryGetAnswer(out bool accepted))
            {
                log.Warn($"{session.CharacterName}: unreadable ConfirmFriendResponse {body}");
                return;
            }
            ulong askerId = response.Asker;
            log.Debug($"{session.CharacterName} ConfirmFriendResponse {body}");
            lock (pending)
                if (!pending.Remove((askerId, session.PlayerGuid)))
                {
                    log.Info($"{session.CharacterName} answered a friend request from {askerId:X} that no longer waits.");
                    return;
                }
            OnlineByGuid().TryGetValue(askerId, out Player asker);
            if (!accepted)
            {
                asker?.Send(Message(MessageDeclined, session.PlayerGuid, session.CharacterName));
                log.Info($"{session.CharacterName} declined {askerId:X}'s friend request.");
                return;
            }
            bool mutual = Mutual;
            ulong accepterId = session.PlayerGuid;
            var database = Db.Characters;
            FriendAcceptPlan plan;
            CharacterModel askerRow;
            try
            {
                askerRow = database.GetCharacterById(askerId).GetAwaiter().GetResult();
                bool askerIgnores, accepterIgnores;
                using (var context = database.NewContext())
                {
                    askerIgnores = context.CharacterIgnore.Any(i => i.CharacterId == askerId && i.IgnoredId == accepterId);
                    accepterIgnores = context.CharacterIgnore.Any(i => i.CharacterId == accepterId && i.IgnoredId == askerId);
                }
                plan = FriendAccept.Decide(mutual, askerId, accepterId, database.GetFriends(askerId).Select(f => f.Id).ToList(),
                    database.GetFriends(accepterId).Select(f => f.Id).ToList(), askerIgnores, accepterIgnores);
                if (plan.Blocked)
                {
                    log.Info($"{session.CharacterName} accepted {askerId:X}'s friend request, but one of them ignores the other: nothing added.");
                    return;
                }
                if (plan.AddToAccepter && askerRow == null)
                    plan = plan with { AddToAccepter = false };
                // Both rows in one save: the asker lists the one who accepted; mutual (live), they list the asker too.
                if (plan.Changes)
                    database.Save(c =>
                    {
                        if (plan.AddToAsker)
                            c.CharacterFriend.Add(new CharacterFriendModel { CharacterId = askerId, FriendId = accepterId });
                        if (plan.AddToAccepter)
                            c.CharacterFriend.Add(new CharacterFriendModel { CharacterId = accepterId, FriendId = askerId });
                    }).GetAwaiter().GetResult();
            }
            catch (Exception e)
            {
                log.Error(e, $"{session.CharacterName} accepted {askerId:X}'s friend request: reading or saving the friends lists failed.");
                return;
            }
            if (plan.AddToAsker)
                asker?.Send(new FriendAdd { Friend = FriendData.Of(accepterId, session.CharacterName, true, null) });
            if (plan.AddToAccepter)
            {
                lock (pending)
                    pending.Remove((accepterId, askerId));
                session.Send(new FriendAdd { Friend = FriendData.Of(askerId, asker?.CharacterName ?? askerRow.Name, asker != null, askerRow.LastOnline) });
            }
            if (plan.AskerFull && asker != null)
                Chat.System(asker, "Your friends list is full.");
            if (plan.AccepterFull)
                Chat.System(session, "Your friends list is full.");
            if (plan.Changes)
                asker?.Send(Message(MessageAccepted, accepterId, session.CharacterName));
            log.Info($"{session.CharacterName} accepted {askerId:X}'s friend request ({(mutual ? "mutual" : "one-way")}: "
                + $"to the asker's list {(plan.AddToAsker ? "added" : plan.AskerFull ? "full" : "already there")}"
                + (mutual ? $", the asker to theirs {(plan.AddToAccepter ? "added" : plan.AccepterFull ? "full" : "already there")}" : "") + ").");
        }

        /// <summary>
        /// An accepted request makes the friendship mutual (setting FriendRequestsMutual, FRIEND_REQUESTS_MUTUAL, default
        /// true = live; read at each answer); false = one-way lists. Rules in Internal/Social/FriendAccept.cs.
        /// </summary>
        public static bool Mutual => WorldConfig.Current?.FriendRequestsMutual ?? true;

        /// <summary>A request's result line (<see cref="FriendMessage"/>, sub 8) with the player as [*player*].</summary>
        private static FriendMessage Message(byte code, ulong guid, string player) => FriendMessage.Of(code, guid, player);

        /// <summary>
        /// RemoveFriendRequest (<see cref="CommandRemoveFriendRequest"/>): the name from the friends window / "/friend
        /// remove" (Ui.RemoveFriend), the guid from the player right-click menu (Ui.RemoveFriendByGuid), joined by
        /// Internal/Social/FriendRemoveRequest.Of. One-sided: only the remover's list loses the row [I].
        /// </summary>
        public static void HandleRemove(Player session, FriendRemoveRequest remove)
        {
            var database = Db.Characters;
            CharacterModel friend = remove.Find(database.GetFriends(session.PlayerGuid), f => f.Id, f => f.Name);
            if (friend == null)
            {
                log.Debug($"{session.CharacterName} removed \"{remove.Name}\" ({remove.Guid:X}), who is not on the friends list.");
                return;
            }

            ulong characterId = session.PlayerGuid, friendId = friend.Id;
            database.Save(c => c.CharacterFriend.Remove(new CharacterFriendModel { CharacterId = characterId, FriendId = friendId }));
            SendRemoved(session, friend);
            log.Info($"{session.CharacterName} removed {friend.Name} as a friend.");
        }

        /// <summary>FriendBase sub 7 Remove and text 560713 to the list's owner.</summary>
        private static void SendRemoved(Player session, CharacterModel friend)
        {
            ulong friendId = friend.Id;
            // The client drops the row (Character.FriendsList) and means to say "[X] has been removed from your friends
            // list." (FUN_143493b70 → FUN_143353000 with key "UI.FriendRemoved"), but this client's CodeStringMappings.txt
            // (the only source of its key lookup, FUN_142c78c20) has that text as "FriendRemoved", so the lookup finds
            // nothing and the line never shows. The server shows the same text by id through the client's
            // system-message path (PacketShowSystemMessage, text 560713, [*player*]).
            session.Send(new FriendRemove { Guid = friendId });
            SystemMessages.Show(session, FriendRemovedText, ("player", friend.Name));
        }

        /// <summary>
        /// Admin /friend forceadd | remove &lt;target&gt; [source] in-process (0x1E/0x4CF / 0x4D0; rules and layout in
        /// Internal/Social/AdminFriends.cs, the same the social service applies): the source is any living character,
        /// online or not (empty = the admin). Force-add saves the row and, with the source online, sends them FriendAdd
        /// (sub 6) with the friend's online state; force-remove deletes the row and sends the source sub 7 + text 560713,
        /// as <see cref="HandleRemove"/>. Online / offline notes need nothing more here: <see cref="Watchers"/> reads
        /// character_friend each time. The outcome goes to <see cref="AdminCommands.ReportFriendResult"/> only once the
        /// database has the change.
        /// </summary>
        public static void HandleAdminForce(Player admin, ushort commandSub, AdminFriends.Request command)
        {
            ushort sub = commandSub;
            if (command == null)
            {
                AdminCommands.ReportFriendResult(admin, sub, AdminFriendOutcome.Unreadable, "", admin.CharacterName, true);
                return;
            }
            var database = Db.Characters;
            string sourceName = command.Source.Length > 0 ? command.Source : admin.CharacterName ?? "";
            string targetName = command.Target;
            CharacterModel source = null;
            AdminFriendOutcome outcome;
            try
            {
                source = sourceName.Length > 0 ? database.FindCharacterByName(sourceName) : null;
                if (source != null)
                    sourceName = source.Name;
                List<CharacterModel> friends = source != null ? database.GetFriends(source.Id) : new List<CharacterModel>();
                var online = OnlineByGuid();
                Player owner = source != null && online.TryGetValue(source.Id, out Player s) ? s : null;
                if (sub == AdminFriends.ForceAddSub)
                {
                    CharacterModel target = targetName.Length > 0 ? database.FindCharacterByName(targetName) : null;
                    if (target != null)
                        targetName = target.Name;
                    outcome = AdminFriends.DecideAdd(source?.Id, target?.Id, friends.Select(f => f.Id).ToList());
                    if (outcome == AdminFriendOutcome.Added)
                    {
                        ulong characterId = source.Id, friendId = target.Id;
                        database.Save(c => c.CharacterFriend.Add(new CharacterFriendModel { CharacterId = characterId, FriendId = friendId }))
                            .GetAwaiter().GetResult();
                        lock (pending)
                            pending.Remove((characterId, friendId));
                        owner?.Send(new FriendAdd { Friend = FriendData.Of(target.Id, target.Name, online.ContainsKey(target.Id), target.LastOnline) });
                    }
                }
                else
                {
                    outcome = AdminFriends.DecideRemove(source?.Id, targetName, friends, f => f.Name, out CharacterModel friend);
                    if (outcome == AdminFriendOutcome.Removed)
                    {
                        targetName = friend.Name;
                        ulong characterId = source.Id, friendId = friend.Id;
                        database.Save(c => c.CharacterFriend.Remove(new CharacterFriendModel { CharacterId = characterId, FriendId = friendId }))
                            .GetAwaiter().GetResult();
                        if (owner != null)
                            SendRemoved(owner, friend);
                    }
                }
            }
            catch (Exception e)
            {
                log.Error(e, $"Admin {admin.CharacterName} /friend {AdminFriends.Verb(sub)} {targetName} [{sourceName}]: reading or saving the friends list failed.");
                outcome = AdminFriendOutcome.Failed;
            }
            bool sourceIsAdmin = source != null ? source.Id == admin.PlayerGuid
                : string.Equals(sourceName, admin.CharacterName, StringComparison.OrdinalIgnoreCase);
            AdminCommands.ReportFriendResult(admin, sub, outcome, targetName, sourceName, sourceIsAdmin);
        }

        /// <summary>The names of an admin force-add / force-remove, or null when its body ended early (answered "could not be read").</summary>
        public static AdminFriends.Request AdminRequest(CommandForceFriendRequest request)
            => request.Truncated ? null : AdminFriends.Of(request.Target.First, request.Target.Last,
                request.HasOwner ? request.Owner.First : null, request.HasOwner ? request.Owner.Last : null);

        /// <summary>
        /// A character was deleted (TASKS 6.42; P4624, 13 Apr 2016: deleted characters leave friend and guild lists):
        /// its rows go from character_friend in both directions, and owners online drop it
        /// from their list (sub 7 Remove, as a manual removal, without the "removed" line). Idempotent.
        /// </summary>
        public static void CharacterDeleted(ulong characterId)
        {
            var database = Db.Characters;
            List<ulong> owners = database.GetFriendOf(characterId);
            database.Save(c => c.CharacterFriend.RemoveRange(c.CharacterFriend.Where(f => f.CharacterId == characterId || f.FriendId == characterId)))
                .ContinueWith(t => log.Error(t.Exception, $"Failed to drop deleted character {characterId:X} from friends lists."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            var online = OnlineByGuid();
            ZonePacket remove = ZonePacket.Of(new FriendRemove { Guid = characterId });
            foreach (ulong owner in owners)
                if (online.TryGetValue(owner, out Player session))
                    session.Send(remove);
            if (owners.Count > 0)
                log.Info($"Deleted character {characterId:X} removed from {owners.Count} friends list(s).");
        }

        /// <summary>
        /// Online players by character guid.
        /// </summary>
        private static Dictionary<ulong, Player> OnlineByGuid()
        {
            var online = new Dictionary<ulong, Player>();
            foreach (Player s in PlayerManager.Snapshot())
                online[s.PlayerGuid] = s;
            return online;
        }

        /// <summary>
        /// Online players who have this character on their friends list (one database index lookup).
        /// </summary>
        private static IEnumerable<Player> Watchers(ulong guid, Dictionary<ulong, Player> online)
        {
            foreach (ulong watcher in Db.Characters.GetFriendOf(guid))
                if (watcher != guid && online.TryGetValue(watcher, out Player s))
                    yield return s;
        }

    }
}
