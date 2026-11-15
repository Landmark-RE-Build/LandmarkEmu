namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Player chat rooms (/join room [password], /leave room; wiki Chat: /join makes or enters a channel in a new tab).
    /// ChatBase 0x13 with a u16 sub, on the World channel (the models in Protocol/Zone/Messages/Chat/):
    /// - C→S 0x0A JoinRoomRequest {string room, string password} (FUN_1432ba400; typed through the command runner the
    ///   password can arrive inside the room string, "room password"); 0x0C LeaveRoomRequest {string room, bool}.
    /// - S→C 0x0B JoinRoomResponse / 0x0D LeaveRoomResponse {string room, u32 result} (readers FUN_1432aa140 / 210):
    ///   1 = Success; errors are the client's PlayerPublicChat table (FUN_143ab0000 / 143aaffe0 / 143ab0020: 8 already in
    ///   room, 12 invalid password, 15 in too many rooms, 19 room name inappropriate, 22 room no longer exists, 23 not in
    ///   room ...), shown by FUN_1432c0770 with its text.
    /// - S→C 0x09 RoomInfoNotification {string room, u32 n, n × ChatUser {u64 guid, name block}, u32 kind} (reader
    ///   FUN_1432aa2e0, room manager FUN_14357d8d0): kind 1 = you entered (the full user list; the client opens the room's
    ///   tab), 2 = users joined, 5 = a user left (the player themselves: the room closes), 7 = room destroyed,
    ///   8 = ownership granted.
    /// Messages to a room are PacketChat channel 10 with the room's name as the last trailing string (writer
    /// FUN_1432a93e0); <see cref="Chat"/> relays them to the room's members only.
    /// Part of the social service: callers outside it use <see cref="Social.SocialServices"/> (LocalSocialService runs
    /// this code; social-service.md §6 step 1).
    /// </summary>
    public static partial class ChatRooms
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>The chat channel of player rooms.</summary>
        public const ushort RoomChannel = 10;
        public const uint RoomNameInappropriate = 19;
        private const uint Success = 1, AlreadyInRoom = 8, InvalidPassword = 12, InTooManyRooms = 15, RoomNameTooLong = 17,
            PasswordTooLong = 18, LeaveRoomNotFound = 22, LeaveNotInRoom = 23;
        private const uint KindEntered = PlayerPublicChatRoomInfoNotification.KindEntered,
            KindUsersJoined = PlayerPublicChatRoomInfoNotification.KindUsersJoined, KindUserLeft = PlayerPublicChatRoomInfoNotification.KindUserLeft;
        /// <summary>
        /// Client constants Chat.PlayerPublicMaxChatRooms 10, Chat.MaxRoomNameCharLength 32 (FUN_143aafcf0),
        /// Chat.MaxRoomPasswordCharLength 32 (FUN_143aafd90).
        /// </summary>
        private const int MaxRoomsPerPlayer = 10, MaxNameLength = 32, MaxPasswordLength = 32;

        private sealed class Room
        {
            public string Name;
            public string Password;
            public ulong Owner;
            public readonly List<Player> Members = new();
        }

        private static readonly object sync = new();
        private static readonly Dictionary<string, Room> rooms = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// PlayerPublicChatJoinRoomRequest (0x0A): join (or make) a room; a password typed inside the room string
        /// ("room password") is split off when the password field is empty.
        /// </summary>
        public static void JoinRoom(Player player, PlayerPublicChatJoinRoomRequest request)
            => Run(player, ChatSub.JoinRoomRequest, () =>
            {
                string name = request.Room.Trim();
                string password = request.Password.Trim();
                int space = name.IndexOf(' ');
                if (password.Length == 0 && space > 0)
                    (name, password) = (name[..space], name[(space + 1)..].Trim());
                Join(player, name, password);
            });

        /// <summary>PlayerPublicChatLeaveRoomRequest (0x0C): leave a room.</summary>
        public static void LeaveRoom(Player player, PlayerPublicChatLeaveRoomRequest request)
            => Run(player, ChatSub.LeaveRoomRequest, () => Leave(player, request.Room.Trim()));

        /// <summary>Runs a room request inside the old catch: an exception is still the "Unreadable chat room request" line.</summary>
        private static void Run(Player player, uint sub, Action request)
        {
            try
            {
                request();
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable chat room request {sub} from {player.CharacterName}: {e.Message}");
            }
        }

        private static void Join(Player session, string name, string password)
        {
            uint result;
            Room room = null;
            List<Player> others = null;
            lock (sync)
            {
                rooms.TryGetValue(name, out room);
                result = name.Length == 0 || name.Length > MaxNameLength ? RoomNameTooLong
                    : password.Length > MaxPasswordLength ? PasswordTooLong
                    : IsBlacklisted(name) ? RoomNameInappropriate
                    : room != null && room.Members.Contains(session) ? AlreadyInRoom
                    : rooms.Values.Count(r => r.Members.Contains(session)) >= MaxRoomsPerPlayer ? InTooManyRooms
                    : room != null && room.Password.Length > 0 && room.Password != password ? InvalidPassword
                    : Success;
                if (result == Success)
                {
                    if (room == null)
                        rooms[name] = room = new Room { Name = name, Password = password, Owner = session.PlayerGuid };
                    others = room.Members.ToList();
                    room.Members.Add(session);
                }
            }
            SendJoinResult(session, room?.Name ?? name, result);
            if (result != Success)
                return;
            List<Player> everyone;
            lock (sync)
                everyone = room.Members.ToList();
            session.Send(Info(room.Name, everyone, KindEntered));
            others.SendToAll(ZonePacket.Of(Info(room.Name, new[] { session }, KindUsersJoined)));
            log.Info($"{session.CharacterName} joined chat room '{room.Name}' ({everyone.Count} member(s)).");
        }

        private static void Leave(Player session, string name)
        {
            Room room;
            List<Player> members = null;
            uint result;
            lock (sync)
            {
                result = !rooms.TryGetValue(name, out room) ? LeaveRoomNotFound
                    : !room.Members.Contains(session) ? LeaveNotInRoom : Success;
                if (result == Success)
                {
                    members = room.Members.ToList();
                    room.Members.Remove(session);
                    if (room.Members.Count == 0)
                        rooms.Remove(room.Name);
                }
            }
            session.Send(new PlayerPublicChatLeaveRoomResponse { Room = room?.Name ?? name, Result = result });
            if (result != Success)
                return;
            // The leaver's client closes the room on the response itself (a "user left" about themselves then finds no
            // room: "Room no longer exists"); the others are told.
            members.Where(m => m != session).SendToAll(ZonePacket.Of(Info(room.Name, new[] { session }, KindUserLeft)));
            log.Info($"{session.CharacterName} left chat room '{room.Name}'.");
        }

        /// <summary>A player left the world: out of every room (the others see them leave).</summary>
        public static void Forget(Player session)
        {
            List<string> names;
            lock (sync)
                names = rooms.Values.Where(r => r.Members.Contains(session)).Select(r => r.Name).ToList();
            foreach (string name in names)
            {
                List<Player> remaining;
                lock (sync)
                {
                    if (!rooms.TryGetValue(name, out Room room))
                        continue;
                    room.Members.Remove(session);
                    remaining = room.Members.ToList();
                    if (remaining.Count == 0)
                        rooms.Remove(name);
                }
                remaining.SendToAll(ZonePacket.Of(Info(name, new[] { session }, KindUserLeft)));
            }
        }

        /// <summary>The members of a room the sender belongs to (empty when the room doesn't exist or they aren't in it).</summary>
        public static List<Player> MembersFor(Player sender, string name)
        {
            lock (sync)
                return rooms.TryGetValue(name ?? "", out Room room) && room.Members.Contains(sender) ? room.Members.ToList()
                    : new List<Player>();
        }

        /// <summary>PlayerPublicChatJoinRoomResponse (0x0B): the answer to a join.</summary>
        public static void SendJoinResult(Player session, string name, uint result)
            => session.Send(new PlayerPublicChatJoinRoomResponse { Room = name, Result = result });

        /// <summary>PlayerPublicChatRoomInfoNotification (0x09) about the given users.</summary>
        private static PlayerPublicChatRoomInfoNotification Info(string name, IEnumerable<Player> users, uint kind)
            => new() { Room = name, Users = users.Select(u => ChatUser.Of(u.PlayerGuid, u.CharacterName)).ToList(), Kind = kind };

        /// <summary>
        /// The client's word blacklist (BlackListEntries.txt, through the GameTables facade, step S10): a word marked exact
        /// matches the whole text, any other word a part of it (case ignored). No table loaded (tests, tools): nothing is.
        /// </summary>
        public static bool IsBlacklisted(string text) =>
            GameTables.BlackList?.Entries.Any(e =>
                e.RequiresExactMatch ? string.Equals(text, e.Word, StringComparison.OrdinalIgnoreCase)
                    : text.Contains(e.Word, StringComparison.OrdinalIgnoreCase)) ?? false;
    }
}
