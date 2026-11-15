namespace LandmarkEmulator.WorldServer.Network
{
    /// <summary>
    /// The zone side of one connected character: its game state, the handlers' view of the client, and the packets
    /// queued for it. The connection itself is the gateway's (<see cref="ClientSession"/> in this process today; its own
    /// process later, trace/architecture/gateway-service.md): this session talks to it only through
    /// <see cref="Link"/>, and gets the client's packets — as the 0.695 client sent them (the server speaks its
    /// numbering natively, docs/protocol.md §1.6), past the transport flood limits — through <see cref="FromClient"/>.
    /// </summary>
    public partial class WorldSession
    {
        private static readonly NLog.ILogger log = NLog.LogManager.GetCurrentClassLogger();

        /// <summary>The connection to the client (gateway side).</summary>
        public IClientLink Link { get; }
        public Database.Auth.Model.AccountModel Account { get; }
        public ClientProtocol ClientProtocol { get; }
        public string ClientBuild { get; }

        /// <summary>
        /// The server ticket this client logged in with. The login server starts it with "R" when the client signed in
        /// with a relogin key (back from character select in the same running client); see
        /// Game.Inventory.ItemDefinitionManager.SendLoginList.
        /// </summary>
        public string LoginTicket { get; }

        /// <summary>
        /// The player of this connection (rewrite step P2, docs/refactor-plan.md "The Player entity"): made by the
        /// constructor, after every initialiser of the session, never null and never replaced. The player's state moved
        /// into it in steps P3a-P3f (the session's forwarders went in step P6: tools/refactor/player_facade.txt lists the
        /// moved members under [player-only]). Its initialisers draw the transient id
        /// and the cast key seed (step P3e), so both are still drawn as the session is made, with nothing drawn between.
        /// </summary>
        public Player Player { get; }

        /// <summary>The connection has ended (closed by the client, timed out, or closed by the server).</summary>
        public bool Disconnected => closed || Link.Closed;
        private bool closed;

        /// <summary>
        /// A newer login of the same character took over (<see cref="Game.Sessions.PlayerManager.ReplaceOlderSessions"/>): this
        /// session has left the world and is being closed; it never enters the world again (a late ClientIsReady from its
        /// client would otherwise kick the newer login).
        /// </summary>
        public bool Replaced { get; internal set; }

        // Other sessions enqueue here too (spawns, movement relay), hence concurrent.
        private readonly System.Collections.Concurrent.ConcurrentQueue<ZonePacket> outgoingPackets = new();

        public WorldSession(IClientLink link, Database.Auth.Model.AccountModel account, string clientBuild, ClientProtocol protocol,
            string loginTicket)
        {
            Link = link;
            Account = account;
            ClientBuild = clientBuild;
            ClientProtocol = protocol;
            LoginTicket = loginTicket ?? "";
            Player = new Player(this);
        }

        /// <summary>Chat flood guard (see Game.Social.Chat.Handle) and how often the player is told about it.</summary>
        public global::LandmarkEmulator.Shared.Game.RateLimiter ChatLimiter { get; } = new(5, 1 / 1.5);
        public global::LandmarkEmulator.Shared.Game.RateLimiter ChatWarnLimiter { get; } = new(1, 1 / 10.0);

        /// <summary>
        /// Actions that are written to the database or disk (Links added or removed): bursts of 30, 10 a second — far
        /// above what the Links window sends, low enough that a modified client can't keep the database busy.
        /// </summary>
        public global::LandmarkEmulator.Shared.Game.RateLimiter StorageLimiter { get; } = new(30, 10);
        /// <summary>Contest entries (screenshots are written to disk): 2 at once, then one every 30 seconds.</summary>
        public global::LandmarkEmulator.Shared.Game.RateLimiter ContestLimiter { get; } = new(2, 1 / 30.0);
        /// <summary>Bug / build site reports (saved to disk): 2 at once, then one a minute.</summary>
        public global::LandmarkEmulator.Shared.Game.RateLimiter ReportLimiter { get; } = new(2, 1 / 60.0);

        // Other players' movement waiting to be sent, keyed by (transient id, update type): only the newest of each is
        // kept, so a burst of updates between ticks costs one packet per kind; sent in body-time order per mover (L179).
        private readonly Dictionary<(uint, byte), byte[]> pendingMovement = new();
        private readonly MovementTiming movementOut = new("sent to");

        private readonly System.Collections.Concurrent.ConcurrentQueue<byte[]> rawPackets = new();

        private readonly object eventLock = new();
        private readonly Queue<IEvent> events = new();

        private long clientClockAt = -1;
    }
}
