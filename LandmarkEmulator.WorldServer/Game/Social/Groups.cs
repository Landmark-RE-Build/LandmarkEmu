namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Player groups. GroupsBase 0x2B, u8 sub, then per packet (client dispatcher FUN_142d4c840 / 0.695 FUN_142deaa10,
    /// one reader per packet, all "same" in 0.695: coverage-695.md §0x2B; layouts in the packet models,
    /// LandmarkEmulator.Protocol Messages/Groups/, which the social service sends too, so both paths send the same bytes):
    /// - 1 Invite {u32 result, u32, u32, invite} (FUN_142d45ad0). Client → server: "/invite Name" (result 1).
    ///   Server → client with result 1 shows "X invites you to a group" (FUN_142d4da90).
    ///   invite (FUN_142d3eb10): u64, u32 raid flag, inviter player, invitee player, u32.
    ///   player (FUN_142d3fdc0): u64 guid, name {3 × u32, first, last}, u8.
    /// - 2 Join {u32 result, u32, u32, u32, invite} (FUN_142d45bf0): the invitee's answer.
    /// - 0x11 AddGroup {u32, group} (FUN_142d4ca90): group (FUN_142d3e830): key {u32 id, u64, u8}, u8, string,
    ///   u32, u32 n + n × {u64 guid, member}, u32, bool.
    /// - 0x12 AddMember {u32, u32 group id, member} (FUN_142d45590). member (FUN_142d3ebe0): player, 5 × u32,
    ///   3 × u32, 2 bools, u32, u64, 4 × u32, 3 × u32, 4 × u32, u64, 2 × u32, bool, u32 n + n × 3 × u32.
    /// Packets go only to the members of the group concerned.
    /// <para>
    /// Two ways to run (TASKS B.9, social-service.md §10):
    /// </para>
    /// <list type="bullet">
    /// <item><b>In-process</b> (no SOCIAL_ADDRESS): the groups of this world live here, in memory; a group ends when its
    /// last member leaves; a logout leaves the group at once. Unchanged from before the social service.</item>
    /// <item><b>With the social service</b> (<see cref="Social.SocialServices.Groups"/> set): groups are shared by every
    /// world (P4906: "You no longer have to be on the same world to remove a group member from your group"). The
    /// client's invite / join / leave / kick / disband / set-owner requests go to the service, which answers the clients
    /// itself; this zone keeps what needs the game or positions: it writes the party-frame record of its grouped players
    /// (health, energy, landscape, position: <see cref="MemberRecord"/>) and publishes it on change; the Chaos Cavern
    /// group trip (content invite 0x24 / accept 0x26), group loot and gathering shares, and the Outposts crystal choice
    /// use the members on this world only (<see cref="MembersOf"/>).</item>
    /// </list>
    /// </summary>
    public static partial class Groups
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// A party holds four people (2016 wiki, Party page; forum posts say the same). The client has
        /// no size constant of its own (the party frame list grows with its data source), so this is the server's rule.
        /// </summary>
        public const int MaxMembers = 4;
        private static readonly TimeSpan InviteLifetime = TimeSpan.FromMinutes(2);

        private class Group
        {
            public uint Id;
            public ulong Leader;
            public readonly List<Player> Members = new();
        }

        private static readonly object sync = new();
        private static readonly Dictionary<uint, Group> groups = new();
        private static readonly Dictionary<Player, Group> groupOf = new();
        /// <summary>Invitee → (inviter, when).</summary>
        private static readonly Dictionary<Player, (Player Inviter, DateTime At)> invites = new();
        private static uint nextGroupId;

        /// <summary>
        /// The members of the player's group (empty when not in one). With the social service: the members on this
        /// world (the player included) — everything the zone does with them needs them here (party chat, which reaches
        /// every world, goes through the service while it is reachable).
        /// </summary>
        public static List<Player> MembersOf(Player session)
        {
            if (Social.SocialServices.Groups is { } service)
                return service.Of(session.PlayerGuid) is { } view
                    ? view.Members.Select(PlayerManager.FindByGuid).Where(m => m != null).ToList()
                    : new List<Player>();
            lock (sync)
                return groupOf.TryGetValue(session, out Group group) ? group.Members.ToList() : new List<Player>();
        }

        /// <summary>
        /// The player's group as guids: its leader and every member (the player included; with the social service, the
        /// members on every world). Null when not in a group. For the right-click menus (<see cref="RightClickMenus"/>).
        /// </summary>
        public static (ulong Leader, IReadOnlyList<ulong> Members)? StateOf(Player session)
        {
            if (Social.SocialServices.Groups is { } service)
                return service.Of(session.PlayerGuid) is { } view ? (view.Leader, view.Members) : null;
            lock (sync)
                return groupOf.TryGetValue(session, out Group group)
                    ? (group.Leader, group.Members.Select(m => m.PlayerGuid).ToList())
                    : null;
        }

        /// <summary>Is the player in a group with at least one other member (on any world, with the social service)?
        /// For the "grouped" goals.</summary>
        public static bool IsGrouped(Player session)
        {
            if (Social.SocialServices.Groups is { } service)
                return service.Of(session.PlayerGuid) is { } view && view.Members.Count > 1;
            return MembersOf(session).Count > 1;
        }

        /// <summary>The player's party members on the same landscape within <paramref name="range"/> metres (not the player).</summary>
        public static List<Player> NearbyMembers(Player session, float range)
            => MembersOf(session).Where(m => m != session && !m.Disconnected && m.ZoneId == session.ZoneId
                && System.Numerics.Vector3.Distance(m.Position, session.Position) <= range).ToList();

        /// <summary>
        /// A GroupsBase sub without a packet model (the family's fallback, Network/Handlers/Social/GroupsHandler): the
        /// server has no answer for it; it is counted and logged. Every sub the server reads comes as its model.
        /// </summary>
        public static void Unanswered(Player session, SubMessage message)
        {
            byte sub = (byte)message.Sub;
            Network.OpcodeStats.Unanswered("Groups", sub);
            log.Debug($"Group packet 0x{sub:X2} from {session.CharacterName}: {BitConverter.ToString(message.Body.ToArray())}");
        }

        /// <summary>
        /// With the social service: the request goes to it unchanged (ClientRequestForward 0x2B / the client's sub). An
        /// invite or a join carries the requester's member record first, so the service has every member's party-frame
        /// row when the group forms. While the service is unreachable the player gets a line (ours; no client text for a
        /// group service outage found) and nothing changes.
        /// </summary>
        private static void ForwardToService(Social.IGroupService service, Player session, byte sub, byte[] body)
        {
            byte[] record = null;
            int locationOffset = 0;
            if (sub == GroupsSub.Invite || sub == GroupsSub.Join)
                record = MemberRecord(session, out locationOffset);
            if (service.Request(session, sub, body, record, locationOffset))
                return;
            Chat.System(session, "Groups are unavailable right now; please try again in a moment.");
            log.Warn($"Social service unreachable: group request 0x{sub:X2} from {session.CharacterName} dropped.");
        }

        /// <summary>
        /// Invite (sub 1, <see cref="GroupInviteRequest"/>): with the social service it goes there (the bytes the client
        /// sent, after the inviter's member record), else <see cref="Invite(Player, ulong, string)"/> here with the
        /// invitee's guid and trimmed first name. A body that does not read never gets here: the dispatcher drops it.
        /// </summary>
        public static void Invite(Player player, GroupInviteRequest request)
        {
            Player session = player;
            if (Social.SocialServices.Groups is { } service)
            {
                ForwardToService(service, session, (byte)GroupsSub.Invite, request.Source.ToArray());
                return;
            }
            Invite(session, request.Invitee.Guid, request.Invitee.Name.First.Trim());
        }

        /// <summary>
        /// Invite in process ("/invite Name" or "/party invite Name"): finds the named player online, refuses when they
        /// are already grouped or are the inviter, and shows them the invite popup (sub 1 with result 1). The answer comes
        /// back as a Join (see <see cref="Join(Player, GroupJoinRequest)"/>).
        /// </summary>
        private static void Invite(Player session, ulong targetGuid, string name)
        {
            // "/invite Name" names the player; the right-click menu (Groups.GroupInviteByGuid) gives only the guid.
            Player target = name.Length > 0
                ? PlayerManager.Snapshot().FirstOrDefault(p => string.Equals(p.CharacterName, name, StringComparison.OrdinalIgnoreCase))
                : PlayerManager.FindByGuid(targetGuid);
            if (target == null)
            {
                InviteResult(session, GroupInvite.BadInvitee, targetGuid, name);
                return;
            }
            if (target == session || Social.SocialServices.IgnoreCache.Refuses(target, session))
                return;
            uint refusal = uint.MaxValue;
            lock (sync)
            {
                if (groupOf.ContainsKey(target))
                    refusal = GroupInvite.AlreadyInGroup;
                else if (groupOf.TryGetValue(session, out Group own) && own.Members.Count >= MaxMembers)
                    refusal = GroupInvite.GroupFull;
                else if (invites.TryGetValue(target, out var pending) && GameClock.UtcNow - pending.At <= InviteLifetime)
                    refusal = GroupInvite.AlreadyInvited;
                else
                    invites[target] = (session, GameClock.UtcNow);
            }
            if (refusal != uint.MaxValue)
            {
                InviteResult(session, refusal, target.PlayerGuid, target.CharacterName);
                log.Info($"{session.CharacterName} could not invite {target.CharacterName}: invite result {refusal}.");
                return;
            }
            target.Send(GroupInvite.Invitation(session.PlayerGuid, session.CharacterName, target.PlayerGuid, target.CharacterName));
            InviteResult(session, GroupInvite.Success, target.PlayerGuid, target.CharacterName);
            log.Info($"{session.CharacterName} invited {target.CharacterName} to a group.");
        }

        /// <summary>
        /// Join (sub 2, <see cref="GroupJoinRequest"/>): the invitee's Accept / Decline on the invite popup (Game Action
        /// Queue GaqItemGroupInvite → FUN_143350700 → FUN_142d535a0, writer FUN_142d3d9c0): u32 1 (header,
        /// FUN_142b79760), u32 0, u32 response (1 accept, 2 decline), u32, the invite as received. The client sends it
        /// only when the stored invite is valid (see <see cref="GroupInvite.Invitation"/>). With the social service it
        /// goes there (the bytes the client sent, after the joiner's member record); a body too short for the response
        /// reads as a decline.
        /// </summary>
        public static void Join(Player player, GroupJoinRequest request)
        {
            Player session = player;
            if (Social.SocialServices.Groups is { } service)
            {
                ForwardToService(service, session, (byte)GroupsSub.Join, request.Source.ToArray());
                return;
            }
            log.Debug($"Group join from {session.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            Answer(session, request.Response == 1 ? AcceptChoice : 0);
        }

        /// <summary>The answer <see cref="Answer"/> takes as Accept.</summary>
        public const uint AcceptChoice = 4;

        /// <summary>The invitee answered the invite popup: Accept joins, anything else declines.</summary>
        public static void Answer(Player session, uint choice)
        {
            log.Debug($"{session.CharacterName} answered a popup: {choice}.");
            Player inviter;
            lock (sync)
            {
                bool valid = invites.Remove(session, out var invite) && GameClock.UtcNow - invite.At <= InviteLifetime;
                inviter = invite.Inviter;
                if (!valid)
                {
                    if (choice == AcceptChoice)
                        JoinResult(session, GroupJoin.BadInvitation, inviter);
                    return;
                }
            }
            if (choice != AcceptChoice)
            {
                InviteResult(inviter, GroupInvite.Declined, session.PlayerGuid, session.CharacterName);
                log.Info($"{session.CharacterName} declined {inviter.CharacterName}'s group invitation.");
                return;
            }
            if (inviter.Disconnected || PlayerManager.FindByGuid(inviter.PlayerGuid) != inviter)
                return;

            Group group;
            List<Player> existing;
            lock (sync)
            {
                if (groupOf.ContainsKey(session))
                    return;
                if (!groupOf.TryGetValue(inviter, out group))
                {
                    group = new Group { Id = ++nextGroupId, Leader = inviter.PlayerGuid };
                    group.Members.Add(inviter);
                    groups[group.Id] = group;
                    groupOf[inviter] = group;
                }
                if (group.Members.Count >= MaxMembers)
                {
                    JoinResult(session, GroupJoin.GroupFull, inviter);
                    return;
                }
                existing = group.Members.ToList();
                group.Members.Add(session);
                groupOf[session] = group;
            }

            // The newcomer gets the whole group; members already in it get the newcomer (a first-time inviter gets
            // the whole group too, as it is new to them as well).
            session.Send(BuildAddGroup(group));
            ZonePacket added = ZonePacket.Of(new GroupAddMember { GroupId = group.Id, Member = MemberOf(session) });
            foreach (Player member in existing)
                if (existing.Count == 1)
                    member.Send(BuildAddGroup(group));
                else
                    member.Send(added);
            JoinResult(session, GroupJoin.Success, inviter);
            Achievements.GroupJoined(session);
            if (existing.Count == 1)
                Achievements.GroupJoined(existing[0]);
            log.Info($"{session.CharacterName} joined group {group.Id} ({group.Members.Count} members).");
        }

        /// <summary>
        /// Leaving (or logging out): everyone is told; a group left with one member ends. With the social service this is
        /// only the logout (PlayerManager.Leave): the service keeps the member in the group for its leave grace (a world
        /// change keeps the group) and takes them out when it runs out; here only the party-frame bookkeeping goes.
        /// </summary>
        public static void Leave(Player session)
        {
            if (Social.SocialServices.Groups != null)
            {
                lock (sync)
                    lastRows.Remove(session);
                return;
            }
            Remove(session, GroupRemoveMember.Left, 0);
        }

        /// <summary>
        /// Takes a player out of their group (left, kicked or disconnected). The others get RemoveMember with the reason; a
        /// group left with one member is removed (RemoveGroup, "too small"); when the leader left, the next member is promoted
        /// and everyone is told (SetGroupOwner).
        /// </summary>
        private static void Remove(Player session, uint reason, ulong by)
        {
            bool wasLeader;
            Group group;
            List<Player> rest;
            lock (sync)
            {
                invites.Remove(session);
                if (!groupOf.Remove(session, out group))
                    return;
                group.Members.Remove(session);
                wasLeader = group.Leader == session.PlayerGuid;
                if (wasLeader && group.Members.Count > 0)
                    group.Leader = group.Members[0].PlayerGuid;
                rest = group.Members.ToList();
                if (rest.Count <= 1)
                {
                    groups.Remove(group.Id);
                    foreach (Player member in rest)
                        groupOf.Remove(member);
                }
            }
            ZonePacket removed = ZonePacket.Of(GroupRemoveMember.Of(session.PlayerGuid, reason, by));
            session.Send(removed);
            ZonePacket note = rest.Count <= 1 ? ZonePacket.Of(GroupRemoveGroup.Of(group.Id, GroupRemoveGroup.TooSmall)) : removed;
            rest.SendToAll(note);
            if (rest.Count > 1 && wasLeader)
                rest.SendToAll(GroupSetGroupOwner.Applied(group.Leader));
            log.Info($"{session.CharacterName} left group {group.Id} (reason {reason}).");
        }

        /// <summary>
        /// Leave (sub 4, <see cref="GroupLeave"/>; the party window's Leave, "/party leave"): with the social service it
        /// goes there (the bytes the client sent), else the player leaves here (<see cref="Leave(Player)"/>).
        /// </summary>
        public static void Leave(Player session, GroupLeave request)
        {
            if (Social.SocialServices.Groups is { } service)
            {
                ForwardToService(service, session, (byte)GroupsSub.Leave, request.Source.ToArray());
                return;
            }
            log.Debug($"Group leave from {session.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            Leave(session);
        }

        /// <summary>
        /// Kick (sub 5, <see cref="GroupKick"/>; "/party kick Name"): with the social service it goes there (the bytes the
        /// client sent, whatever their length), else <see cref="Kick(Player, ulong)"/> here when the body held the kicked
        /// member.
        /// </summary>
        public static void Kick(Player session, GroupKick request)
        {
            if (Social.SocialServices.Groups is { } service)
            {
                ForwardToService(service, session, (byte)GroupsSub.Kick, request.Source.ToArray());
                return;
            }
            if (!request.Truncated)
                Kick(session, request.Kicked);
        }

        /// <summary>
        /// SetGroupOwner (sub 8, <see cref="GroupSetGroupOwnerRequest"/>; "/party promote Name"): with the social service
        /// it goes there (the bytes the client sent), else <see cref="SetOwner(Player, ulong)"/> here when the body held
        /// the new leader.
        /// </summary>
        public static void SetOwner(Player session, GroupSetGroupOwnerRequest request)
        {
            if (Social.SocialServices.Groups is { } service)
            {
                ForwardToService(service, session, (byte)GroupsSub.SetGroupOwner, request.Source.ToArray());
                return;
            }
            if (!request.Truncated)
                SetOwner(session, request.NewLeader);
        }

        /// <summary>
        /// Disband (sub 6, <see cref="GroupDisband"/>; "/party disband"): with the social service it goes there (the bytes
        /// the client sent), else the leader ends the group here (<see cref="Disband(Player)"/>).
        /// </summary>
        public static void Disband(Player session, GroupDisband request)
        {
            if (Social.SocialServices.Groups is { } service)
            {
                ForwardToService(service, session, (byte)GroupsSub.Disband, request.Source.ToArray());
                return;
            }
            log.Debug($"Group disband from {session.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            Disband(session);
        }

        /// <summary>
        /// AcceptTeleport (sub 0x26, <see cref="GroupAcceptTeleport"/>; the cavern trip dialog's Yes): zone-side in both
        /// modes, the trip is a teleport on this world (<see cref="Caves.AcceptGroupTrip"/>), when the body held the
        /// inviter.
        /// </summary>
        public static void AcceptTeleport(Player session, GroupAcceptTeleport request)
        {
            if (!request.Truncated)
                Caves.AcceptGroupTrip(session, request.Inviter);
        }

        /// <summary>Kick {u32, u32, u64 kicker, u64 kicked, u8} ("/party kick Name"): leader only.</summary>
        private static void Kick(Player session, ulong kicked)
        {
            Player target;
            lock (sync)
            {
                if (!groupOf.TryGetValue(session, out Group group) || group.Leader != session.PlayerGuid)
                    return;
                target = group.Members.FirstOrDefault(m => m.PlayerGuid == kicked && m != session);
            }
            if (target != null)
                Remove(target, GroupRemoveMember.Kicked, session.PlayerGuid);
        }

        /// <summary>
        /// SetGroupOwner (8, reader FUN_142d46230): u32 state (1 request, 2 applied, 3 error + u32 reason), u32 reason,
        /// u64 new leader, u32. The client applies state 2 to its current group (moves the crown).
        /// </summary>
        private static void SetOwner(Player session, ulong newLeader)
        {
            List<Player> members;
            lock (sync)
            {
                if (!groupOf.TryGetValue(session, out Group group) || group.Leader != session.PlayerGuid
                    || group.Members.All(m => m.PlayerGuid != newLeader))
                    return;
                group.Leader = newLeader;
                members = group.Members.ToList();
            }
            members.SendToAll(GroupSetGroupOwner.Applied(newLeader));
        }

        /// <summary>The leader ends the group for everyone.</summary>
        private static void Disband(Player session)
        {
            List<Player> members;
            Group group;
            lock (sync)
            {
                if (!groupOf.TryGetValue(session, out group) || group.Leader != session.PlayerGuid)
                    return;
                members = group.Members.ToList();
                groups.Remove(group.Id);
                foreach (Player member in members)
                    groupOf.Remove(member);
            }
            members.SendToAll(GroupRemoveGroup.Of(group.Id, GroupRemoveGroup.Disbanded));
            log.Info($"{session.CharacterName} disbanded group {group.Id}.");
        }

        /// <summary>A Join result for the joiner (see <see cref="GroupJoin.Success"/>); the inviter's name is [*source*].</summary>
        private static void JoinResult(Player joiner, uint code, Player inviter)
        {
            joiner.Send(GroupJoin.Result(code, inviter?.PlayerGuid ?? 0ul, inviter?.CharacterName ?? "", joiner.PlayerGuid, joiner.CharacterName));
            log.Debug($"{joiner.CharacterName}: join result {code}.");
        }

        /// <summary>
        /// A result line for an inviter (Invite type 2, the code at +0x18): the client shows its own text for the code
        /// with the invitee's name as [*target*].
        /// </summary>
        private static void InviteResult(Player inviter, uint code, ulong inviteeGuid, string inviteeName)
        {
            inviter.Send(GroupInvite.Result(code, inviter.PlayerGuid, inviter.CharacterName, inviteeGuid, inviteeName));
            log.Debug($"{inviter.CharacterName}: invite result {code} for {inviteeName}.");
        }

        /// <summary>
        /// Invitations nobody answered within <see cref="InviteLifetime"/> lapse: RemoveInvitation tells the inviter
        /// ("Your party invitation to [X] has expired.") and the invitee ("... from [X] has expired.", which also drops
        /// the pending popup). Called from <see cref="Update"/>.
        /// </summary>
        private static void ExpireInvites(DateTime now)
        {
            List<(Player Invitee, Player Inviter)> lapsed;
            lock (sync)
            {
                lapsed = invites.Where(i => now - i.Value.At > InviteLifetime).Select(i => (i.Key, i.Value.Inviter)).ToList();
                foreach (var (invitee, _) in lapsed)
                    invites.Remove(invitee);
            }
            foreach (var (invitee, inviter) in lapsed)
            {
                if (!inviter.Disconnected)
                    inviter.Send(GroupRemoveInvitation.Of(GroupRemoveInvitation.ExpiredTo,
                        inviter.PlayerGuid, inviter.CharacterName, invitee.PlayerGuid, invitee.CharacterName));
                if (!invitee.Disconnected)
                    invitee.Send(GroupRemoveInvitation.Of(GroupRemoveInvitation.ExpiredFrom,
                        inviter.PlayerGuid, inviter.CharacterName, invitee.PlayerGuid, invitee.CharacterName));
                log.Info($"{inviter.CharacterName}'s group invitation to {invitee.CharacterName} expired.");
            }
        }

        /// <summary>
        /// AddGroup (0x11): the whole group (id, leader, members) for a player who joined or formed it; opens the Party window.
        /// </summary>
        private static GroupAddGroup BuildAddGroup(Group group)
        {
            List<Player> members;
            lock (sync)
                members = group.Members.ToList();
            return new GroupAddGroup
            {
                GroupId = group.Id,
                Leader = group.Leader,
                Members = members.Select(m => new GroupMemberEntry { Guid = m.PlayerGuid, Member = MemberOf(m) }).ToList(),
            };
        }

        /// <summary>
        /// The group bonus range (m): the party frame's "InGroupBonusRange" is distance² &lt; R² with R from a client setting
        /// (DAT_145431198 +0x3f0), default DAT_144c41210 = 200.0 (FUN_142df41b0) [P]. Server rules that share something
        /// with nearby group members should use this so they agree with what the frame shows.
        /// </summary>
        public const float BonusRange = 200f;

        /// <summary>Are two group members within <see cref="BonusRange"/> of each other on the same landscape (the frame's rule)?</summary>
        public static bool InBonusRange(Player a, Player b)
            => a != null && b != null && a.ZoneId == b.ZoneId && System.Numerics.Vector3.DistanceSquared(a.Position, b.Position) < BonusRange * BonusRange;

        /// <summary>
        /// A member's party-frame record as bytes, for the social service (GroupMemberRow): <see cref="MemberOf"/>, and in
        /// <paramref name="locationOffset"/> where its world field starts (the service hides the location from members
        /// on other worlds there, SocialServer GroupService.HideLocation).
        /// </summary>
        internal static byte[] MemberRecord(Player member, out int locationOffset) => MemberOf(member).ToBytes(out locationOffset);

        /// <summary>
        /// A member's party-frame record (<see cref="GroupMember"/>, where the layout and the client's use of each field
        /// are described): the player (kind 0), world 1, the landscape's name text, the landscape id as the instance, the
        /// world's name text, the position, knocked out, and the health and energy bars; the status fields are sent as
        /// defaults.
        /// </summary>
        private static GroupMember MemberOf(Player member) => new()
        {
            Player = GroupPlayer.Of(member.PlayerGuid, member.CharacterName, 0),
            ZoneNameText = Landscapes.Get(member.ZoneId)?.NameText ?? 0u,
            Instance = member.ZoneId,
            WorldNameText = Landscapes.WorldNameText,
            Position = member.Position,
            KnockedOut = Health.IsDead(member),
            Resources =
            {
                new GroupMemberResource { Type = GroupMemberResource.Health, Current = Health.Current(member), Max = Health.Max(member) },
                new GroupMemberResource { Type = GroupMemberResource.Energy, Current = WeaponAttacks.EnergyOf(member), Max = CharacterResources.EnergyMax },
            },
        };

        /// <summary>What a member's row shows, to send an update only when it changed.</summary>
        private static (uint Hp, uint Energy, uint Zone, int X, int Z, bool Dead) RowOf(Player m)
            => (Health.Current(m), WeaponAttacks.EnergyOf(m) / 10, m.ZoneId, (int)(m.Position.X / 5), (int)(m.Position.Z / 5), Health.IsDead(m));

        private static readonly Dictionary<Player, (uint, uint, uint, int, int, bool)> lastRows = new();
        private static DateTime nextRowTick;

        /// <summary>
        /// Once a second: a member whose health, energy (in steps of 10), zone, position (5 m) or knocked-out state changed
        /// goes to the whole group again as UpdateMember (0x13, FUN_142d4fb50: u32, member — found by its guid), which the
        /// party frame shows (bars, distance, zone). With the social service the changed record goes to the service
        /// instead (<see cref="PublishRows"/>), which sends it to the members on every world.
        /// </summary>
        public static void Update()
        {
            DateTime now = GameClock.UtcNow;
            if (now < nextRowTick)
                return;
            nextRowTick = now.AddSeconds(1);
            if (Social.SocialServices.Groups is { } service)
            {
                PublishRows(service);
                return;
            }
            ExpireInvites(now);
            List<Group> all;
            lock (sync)
                all = groups.Values.ToList();
            foreach (Group group in all)
            {
                List<Player> members;
                lock (sync)
                    members = group.Members.ToList();
                foreach (Player m in members.Where(m => !m.Disconnected))
                {
                    var row = RowOf(m);
                    lock (sync)
                    {
                        if (lastRows.TryGetValue(m, out var last) && last == row)
                            continue;
                        lastRows[m] = row;
                    }
                    ZonePacket update = ZonePacket.Of(new GroupUpdateMember { Member = MemberOf(m) });
                    members.Where(x => !x.Disconnected).SendToAll(update);
                }
            }
            lock (sync)
                foreach (Player gone in lastRows.Keys.Where(s => s.Disconnected || !groupOf.ContainsKey(s)).ToList())
                    lastRows.Remove(gone);
        }

        /// <summary>
        /// With the social service, once a second: the record of every grouped player on this world whose row changed
        /// (same test as in-process) goes to the service (GroupMemberRow). Nothing while the service is unreachable (the
        /// rows are sent once it is back, as the remembered rows are only updated by a send that went out).
        /// </summary>
        private static void PublishRows(Social.IGroupService service)
        {
            if (!service.IsConnected)
                return;
            var grouped = new HashSet<Player>();
            foreach (ulong character in service.GroupedHere())
            {
                Player m = PlayerManager.FindByGuid(character);
                if (m == null || m.Disconnected)
                    continue;
                grouped.Add(m);
                var row = RowOf(m);
                lock (sync)
                    if (lastRows.TryGetValue(m, out var last) && last == row)
                        continue;
                byte[] record = MemberRecord(m, out int locationOffset);
                if (service.PublishRow(m, record, locationOffset))
                    lock (sync)
                        lastRows[m] = row;
            }
            lock (sync)
                foreach (Player gone in lastRows.Keys.Where(s => s.Disconnected || !grouped.Contains(s)).ToList())
                    lastRows.Remove(gone);
        }

        /// <summary>
        /// The social service described a character's group (GroupStateForZone; world thread, from RemoteGroups): the
        /// next row check sends a fresh record; "joined" runs the "join a group" goal (as Achievements.GroupJoined did
        /// for the joiner and a first-time inviter); on world entry, a group this zone still had for the character but
        /// the service doesn't (the service restarted) is ended for the client too — RemoveGroup reason 2 "invalid" (ours).
        /// </summary>
        internal static void ServiceState(ulong character, uint previousGroup, uint groupId, byte flags)
        {
            Player session = PlayerManager.FindByGuid(character);
            if (session == null)
                return;
            lock (sync)
                lastRows.Remove(session);
            if ((flags & GroupStateForZone.FlagEntry) != 0 && groupId == 0 && previousGroup != 0)
            {
                session.Send(GroupRemoveGroup.Of(previousGroup, GroupRemoveGroup.Invalid));
                log.Info($"{session.CharacterName}: group {previousGroup} is gone from the social service; the client was told.");
            }
            if ((flags & GroupStateForZone.FlagJoined) != 0)
                Achievements.GroupJoined(session);
        }


        /// <summary>
        /// The player's group id, or null when not in one (with the social service: the service's group id, shared by the
        /// members on every world).
        /// </summary>
        public static uint? IdOf(Player session)
        {
            if (Social.SocialServices.Groups is { } service)
                return service.Of(session.PlayerGuid)?.Id;
            lock (sync)
                return groupOf.TryGetValue(session, out Group group) ? group.Id : null;
        }

        /// <summary>
        /// The Chaos Cavern trip's offer (<see cref="GroupInviteToGroupContent"/>, sub 0x24): the client asks the member
        /// to join the inviter; Yes answers with <see cref="GroupAcceptTeleport"/> (sub 0x26). Zone-side in both modes:
        /// only members on this world are offered the trip (Caves.OfferGroupTrip uses <see cref="MembersOf"/>), since the
        /// trip is a teleport on this world.
        /// </summary>
        public static void SendContentInvite(Player member, Player inviter)
            => member.Send(GroupInviteToGroupContent.Of(inviter.PlayerGuid));

        /// <summary>
        /// The hidden "/party" sub-commands (0.695 command table 0x1446c3c48, FUN_142dd8450; no shipped UI calls their Lua
        /// natives) and the auto-party request (trace/0695/agent-l140.md §2, B3) [P for every layout, in the models]. They
        /// are answered minimally: live's party finder behind them was never shipped in Landmark's UI (no source describes
        /// it [I]), so nobody is matched; each answer is the client's own result text. Zone-side in both modes (these subs
        /// are not forwarded, GroupMessages.IsForwardedSub); with the social service the group (leader, members) comes from
        /// its view and mode-2 updates reach the members on this world only. Nothing is stored server-side: the flags and
        /// description live only in the members' clients.
        /// </summary>
        private static (uint GroupId, ulong Leader, List<Player> Members) LookingForMoreGroupOf(Player session)
        {
            if (Social.SocialServices.Groups is { } service)
            {
                var view = service.Of(session.PlayerGuid);
                return (view?.Id ?? 0, view?.Leader ?? 0, view == null ? new List<Player>()
                    : view.Members.Select(PlayerManager.FindByGuid).Where(m => m != null && !m.Disconnected).ToList());
            }
            lock (sync)
            {
                groupOf.TryGetValue(session, out Group group);
                return (group?.Id ?? 0, group?.Leader ?? 0, group?.Members.Where(m => !m.Disconnected).ToList() ?? new List<Player>());
            }
        }

        /// <summary>
        /// AutoGroup (sub 3, <see cref="GroupAutoGroupRequest"/>; "/party autoparty", Lua Groups.GroupAutoGroup): code 3
        /// when grouped, else 5 "no available group" (<see cref="GroupAutoGroup"/> mode 3, flags 0). Never 4, which leaves
        /// the client wait-listed.
        /// </summary>
        public static void AutoGroup(Player session, GroupAutoGroupRequest request)
        {
            var (groupId, _, _) = LookingForMoreGroupOf(session);
            uint code = groupId != 0 ? GroupAutoGroup.AlreadyInGroup : GroupAutoGroup.NoAvailableGroup;
            session.Send(new GroupAutoGroup { Mode = GroupAutoGroup.ModeMessage, Code = code });
            log.Info($"{session.CharacterName}: auto-party request answered with code {code}.");
        }

        /// <summary>
        /// SetGroupFlags (sub 7, <see cref="GroupSetGroupFlagsRequest"/>; "/party partyautoon|off, lfmon|off, lfmoptions"):
        /// the leader's flags go to every member in mode 2 (<see cref="GroupSetGroupFlags"/>, stored in the group record),
        /// then mode 3 code 0 to the leader ("…flags successfully set."); others get mode 3 code 3, or 2 when not grouped.
        /// A body too short for the flags sets them 0.
        /// </summary>
        public static void SetFlags(Player session, GroupSetGroupFlagsRequest request)
        {
            var (groupId, leader, members) = LookingForMoreGroupOf(session);
            bool grouped = groupId != 0;
            bool isLeader = grouped && leader == session.PlayerGuid;
            byte flags = request.Flags;
            if (isLeader)
            {
                members.SendToAll(new GroupSetGroupFlags { Mode = GroupAutoGroup.ModeApplied, Code = GroupSetGroupFlags.Success, Flags = flags });
                session.Send(new GroupSetGroupFlags { Mode = GroupAutoGroup.ModeMessage, Code = GroupSetGroupFlags.Success, Flags = flags });
            }
            else
                session.Send(new GroupSetGroupFlags
                {
                    Mode = GroupAutoGroup.ModeMessage,
                    Code = grouped ? GroupSetGroupFlags.NotGroupOwner : GroupSetGroupFlags.BadPlayerGroup,
                });
            log.Info($"{session.CharacterName}: party flags 0x{flags:X2} {(isLeader ? "set" : "refused")}.");
        }

        /// <summary>
        /// SetGroupDescription (sub 9, <see cref="GroupSetGroupDescriptionRequest"/>; "/party lfmoptions"): the same rules
        /// as <see cref="SetFlags"/> with the text (cut to the client's 127 characters) in mode 2 and an empty one in
        /// mode 3. An unreadable body is logged and sets the empty text.
        /// </summary>
        public static void SetDescription(Player session, GroupSetGroupDescriptionRequest request)
        {
            var (groupId, leader, members) = LookingForMoreGroupOf(session);
            bool grouped = groupId != 0;
            bool isLeader = grouped && leader == session.PlayerGuid;
            if (request.Truncated)
                log.Debug($"Unreadable party description from {session.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            string description = request.Description;
            if (description.Length > GroupSetGroupDescription.MaxLength)
                description = description[..GroupSetGroupDescription.MaxLength];   // the client's StringFixed<128>
            if (isLeader)
            {
                members.SendToAll(new GroupSetGroupDescription { Mode = GroupAutoGroup.ModeApplied, Code = GroupSetGroupFlags.Success, Description = description });
                session.Send(new GroupSetGroupDescription { Mode = GroupAutoGroup.ModeMessage, Code = GroupSetGroupFlags.Success });
            }
            else
                session.Send(new GroupSetGroupDescription
                {
                    Mode = GroupAutoGroup.ModeMessage,
                    Code = grouped ? GroupSetGroupFlags.NotGroupOwner : GroupSetGroupFlags.BadPlayerGroup,
                });
            log.Info($"{session.CharacterName}: party description {(isLeader ? "set" : "refused")}.");
        }

        /// <summary>
        /// FindLookingForMoreGroup (sub 0xD, <see cref="GroupFindLookingForMoreGroup"/>; "/party lfmsearch"): its reply 0x18
        /// is read and dropped by the client (FUN_142deb9a0), so nothing is sent.
        /// </summary>
        public static void FindLookingForMore(Player session, GroupFindLookingForMoreGroup request)
            => log.Debug($"{session.CharacterName}: /party lfmsearch {BitConverter.ToString(request.Source.ToArray())} (no reply: the client drops it).");

        /// <summary>
        /// GetGroupInfo (sub 0xE, <see cref="GroupGetGroupInfoRequest"/>; "/party getpartyinfo N"): code 0 for the player's
        /// own group, else 2 not found (<see cref="GroupGetGroupInfo"/>). A body too short for the id asks for group 0.
        /// </summary>
        public static void GetGroupInfo(Player session, GroupGetGroupInfoRequest request)
        {
            var (groupId, _, _) = LookingForMoreGroupOf(session);
            uint asked = request.GroupId;
            uint code = groupId != 0 && asked == groupId ? GroupGetGroupInfo.Success : GroupGetGroupInfo.GroupNotFound;
            session.Send(new GroupGetGroupInfo { Code = code });
            log.Info($"{session.CharacterName}: party info for {asked} answered with code {code}.");
        }

        /// <summary>
        /// JoinLookingForMore (sub 0x10, <see cref="GroupJoinLookingForMoreRequest"/>; "/party lfmjoin N"): 2 already in a
        /// party, else 3 group not found (<see cref="GroupJoinLookingForMore"/>).
        /// </summary>
        public static void JoinLookingForMore(Player session, GroupJoinLookingForMoreRequest request)
        {
            var (groupId, _, _) = LookingForMoreGroupOf(session);
            uint code = groupId != 0 ? GroupJoinLookingForMore.AlreadyInGroup : GroupJoinLookingForMore.GroupNotFound;
            session.Send(new GroupJoinLookingForMore { Code = code });
            log.Info($"{session.CharacterName}: /party lfmjoin answered with code {code}.");
        }
    }
}
