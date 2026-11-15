// WorldSession.Network.cs: part of the partial class WorldSession (main file: WorldSession.cs).
//
// The session's packet traffic: the movement relay queue, raw developer packets, the event queue run at each tick,
// Flush, disconnect and link close, zone packet dispatch to the handlers, opcode bytes, enqueueing messages, the client
// clock, sending (with the wire timing log), and the client's packets as they arrive (FromClient, Receive).

namespace LandmarkEmulator.WorldServer.Network
{
    public partial class WorldSession
    {
        // T-KIRMMIN-WIRE-TIMING (logging only): t=0 at first SendSelfToClient SOE-pack.
        private long? _wireT0Ms;
        private long? _wireZoneDoneMs;
        private long? _wireClientIsReadyMs;

        public void QueueMovement(uint transientId, byte[] movement)
        {
            lock (pendingMovement)
                pendingMovement[(transientId, movement[0])] = movement;
        }

        /// <summary>
        /// Queues a raw zone packet (opcode bytes included), for developer experiments. Sent exactly as given: not
        /// translated for 0.695 clients. Internal since rewrite step W3.6 (the raw send API is closed): its callers are on
        /// the raw-site allow-list (LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt: the dev tools, the
        /// service tunnels and the WorldEditing relay); every other send is a model.
        /// </summary>
        internal void SendRaw(byte[] packet) => rawPackets.Enqueue(packet);

        /// <summary>
        /// Sends a new-form model the way <see cref="SendRaw"/> sends bytes (Phase 4 core step 2, docs/packets/recipe.md
        /// "Sending"): its whole wire packet (<see cref="ZoneWire.Encode(ZonePacket)"/>: the family header, then the body)
        /// joins the raw queue, which <see cref="Flush"/> sends before the movement relays and the queued packets, without
        /// the send log or OpcodeStats, as a raw packet always went. For the server-to-client sends whose place ahead of
        /// the queue matters (WorldEditing 0x10C: the cursor lines and PlayEffect go out before the cell updates queued in
        /// the same tick); a site that built these bytes by hand and called SendRaw keeps its bytes and its order. Every
        /// other model goes through <see cref="Send(ZoneMessage)"/>. A model without a [ZoneMessage] is not sent (logged).
        /// </summary>
        public void SendImmediate(ZoneMessage message)
        {
            if (!ZonePacket.TryOf(message, out ZonePacket packet))
            {
                log.Warn($"Failed to send {message.GetType().Name}: it has no [ZoneMessage].");
                return;
            }
            SendImmediate(packet);
        }

        /// <summary><see cref="SendImmediate(ZoneMessage)"/> of a packet built once (<see cref="ZonePacket.Of"/>) for many
        /// sessions: each gets the same wire bytes.</summary>
        public void SendImmediate(ZonePacket packet) => rawPackets.Enqueue(ZoneWire.Encode(packet));

        /// <summary>Queues work to run on this session's next <see cref="Flush"/> once it can (e.g. after a database task).</summary>
        public void EnqueueEvent(IEvent gameEvent)
        {
            if (gameEvent == null)
                return;
            lock (eventLock)
                events.Enqueue(gameEvent);
        }

        private void RunEvents()
        {
            lock (eventLock)
            {
                while (events.TryPeek(out IEvent next))
                {
                    if (!next.CanExecute())
                        break;
                    events.Dequeue();
                    try
                    {
                        next.Execute();
                    }
                    catch (Exception exception)
                    {
                        log.Error(exception);
                    }
                }
            }
        }

        /// <summary>
        /// Once per tick (the gateway's update, while both halves share this process): runs queued events, lets the player
        /// do what is due before sending (<see cref="Player.TickBeforeSend"/>), sends the queued packets to the client (raw
        /// dev packets, the newest movement of each other player, then the queue) and lets the player save the position
        /// now and then (<see cref="Player.TickAfterSend"/>).
        /// </summary>
        public void Flush()
        {
            RunEvents();
            Player.TickBeforeSend();
            bool canSend = Link.CanSend && !Disconnected;
            while (canSend && rawPackets.TryDequeue(out byte[] raw))
                Link.Send(raw);

            if (canSend)
            {
                lock (pendingMovement)
                {
                    // Each mover's bodies oldest first (MovementFanout.InTimeOrder, L179).
                    foreach (((uint transientId, _), byte[] movement) in MovementFanout.InTimeOrder(pendingMovement, m => m))
                        Send(new PlayerUpdatePosition { TransientId = transientId, Movement = movement });
                    pendingMovement.Clear();
                }
            }

            while (canSend && outgoingPackets.TryDequeue(out ZonePacket packet))
                SendPacket(packet);

            Player.TickAfterSend();
        }

        /// <summary>Ends the connection (logout, kick, duplicate login): the gateway closes it and calls <see cref="LinkClosed"/>.</summary>
        public void OnDisconnect()
        {
            if (Link.Closed)
                LinkClosed();
            else
                Link.Close();
        }

        /// <summary>The connection is gone (ConnectionClosed): the player leaves the world and is saved (<see cref="Player.LeftWorld"/>). Runs once.</summary>
        public void LinkClosed()
        {
            if (closed)
                return;
            closed = true;
            ZoneSessions.Remove(this);
            Game.Sessions.PlayerManager.Leave(Player);
            Player.LeftWorld();
        }

        private void HandleZonePacket(ZonePacket packet)
        {
            // The telemetry reports were taken here until Phase 4 core step 3; Receive asks BeforeModel before the
            // new-form dispatcher now (same packets, same order: no telemetry family had a new-form model).
            IReadable message = ZoneMessageManager.Instance.GetZoneMessage(packet.Opcode, ClientProtocol);
            if (message == null)
            {
                log.Warn($"Received Zone packet that was unreadable {packet.Opcode}(0x{packet.Opcode:X}) : {BitConverter.ToString(packet.Data)}");
                return;
            }

            log.Debug($"Received Zone packet {packet.Opcode}(0x{packet.Opcode:X})");

            var reader = new GamePacketReader(packet.Data);
            try
            {
                message.Read(reader);
            }
            catch (Exception exception)
            {
                // A malformed packet is dropped; it must not end this tick's network update for every session.
                log.Warn($"Unreadable Zone packet {packet.Opcode}(0x{packet.Opcode:X}) from {Player.CharacterName}: {exception.Message}");
                return;
            }
            if (reader.BytesRemaining > 0)
                log.Warn($"Failed to read entire contents of Zone packet {packet.Opcode} ({reader.BytesRemaining} bytes remaining)");

            ZoneMessageHandlerDelegate handlerInfo = ZoneMessageManager.Instance.GetZoneMessageHandler(packet.Opcode, ClientProtocol);
            if (handlerInfo == null)
            {
                Network.OpcodeStats.Unanswered($"no handler {packet.Opcode}", 0);
                log.Warn($"Unhandled Zone packet {packet.Opcode}(0x{packet.Opcode:X}).");
                return;
            }

            if (!MessageHandlers.Run(log, () => handlerInfo.Invoke(this, message)))
                OnDisconnect();
        }

        public void EnqueueMessage(IWritable message)
        {
            // A new-form model goes out with its family header, as Send does (Phase 4 core-unblock): a lane can move a
            // model this alias still sends (ActionManagerUpdateSlot and ClientUpdateItemDelete from Player*.cs, other
            // lanes' sites) to the new form without the callers changing in the same commit. The legacy models take the
            // path below, as before.
            if (message is ZoneMessage model && ZoneMessageManager.Instance.Registry.Keys.ContainsKey(message.GetType()))
            {
                Send(model);
                return;
            }
            if (!ZoneMessageManager.Instance.GetOpcode(message, out ZoneMessageOpcode opcode))
            {
                log.Warn("Failed to send message with no attribute!");
                return;
            }

            outgoingPackets.Enqueue(new ZonePacket(opcode, message, ZoneMessageManager.Instance.HasPrependedSize(opcode)));
        }

        /// <summary>
        /// Queues a body as bytes under <paramref name="opcode"/>. Internal since rewrite step W3.6 (the raw send API is
        /// closed): its callers are on the raw-site allow-list (LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt:
        /// a dev tool and the service tunnels); code outside the world server that has bytes to send wraps them in a
        /// <see cref="RawZoneMessage"/> (ZonePacket.Of, then Send), which the raw-site ratchet counts too. Game code
        /// sends models.
        /// </summary>
        internal void EnqueueMessage(ZoneMessageOpcode opcode, byte[] data)
            => outgoingPackets.Enqueue(new ZonePacket(opcode, data));

        /// <summary>
        /// Queues a model (rewrite step W0.5, docs/refactor-plan.md "Packet models"): a new-form model with its family
        /// header, a legacy one with its opcode (as <see cref="EnqueueMessage(IWritable)"/>, which stays as an alias until
        /// the cleanup). A model without a [ZoneMessage] is not sent (logged).
        /// </summary>
        public void Send(ZoneMessage message)
        {
            if (!ZonePacket.TryOf(message, out ZonePacket packet))
            {
                log.Warn($"Failed to send {message.GetType().Name}: it has no [ZoneMessage].");
                return;
            }
            outgoingPackets.Enqueue(packet);
        }

        /// <summary>Queues a packet built once (<see cref="ZonePacket.Of"/>): the same bytes for every session it goes to.</summary>
        public void Send(ZonePacket packet) => outgoingPackets.Enqueue(packet);

        private uint clientClockMs;

        /// <summary>
        /// Notes the client's own game clock from a KeepAlive (0x63): the client sends FUN_142cd2690, its timeGetTime
        /// clock plus the server sync offset (BaseClient +0x32be0 → +0x3c), the clock its timed HUD elements compare
        /// against (the KeepAlive sender in the 0.695 main loop, part_0065.c "PacketKeepAlive") [P].
        /// </summary>
        public void NoteClientClock(uint ms)
        {
            clientClockMs = ms;
            System.Threading.Interlocked.Exchange(ref clientClockAt, GameClock.TickCount64);
        }

        /// <summary>The client's game clock now (ms), from the last KeepAlive plus the time since; null before the first.</summary>
        public uint? ClientClockNow
        {
            get
            {
                long at = System.Threading.Interlocked.Read(ref clientClockAt);
                return at < 0 ? null : unchecked(clientClockMs + (uint)(GameClock.TickCount64 - at));
            }
        }

        private void SendPacket(ZonePacket packet)
        {
            List<byte> data = new();
            var writer = new GamePacketWriter(data);

            writer.WriteBytes(packet.Header ?? ZoneOpcodeCodec.GetOpcodeBytes(packet.Opcode));
            writer.WriteBytes(packet.Data);
            OpcodeStats.Sent(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(data));

            // Movement relays are many per second per player; logging each one costs more than sending it.
            if (packet.Opcode == ZoneMessageOpcode.PlayerUpdatePosition)
                movementOut.Mark(Player.CharacterName);
            else
            {
                log.Debug($"Sending packet {packet.Opcode}(0x{packet.Opcode:X})");
                log.Trace($"{BitConverter.ToString(packet.Data)}");
            }

            // #region agent log — T-KIRMMIN-WIRE-TIMING (enter-SOE / PackTunnel; not UDP socket)
            long nowMs = GameClock.UtcNowOffset.ToUnixTimeMilliseconds();
            if (packet.Opcode == ZoneMessageOpcode.SendSelfToClient && _wireT0Ms == null)
            {
                _wireT0Ms = nowMs;
                log.Info($"WIRE-TIMING SendSelfToClient t=0 utcMs={nowMs}");
            }
            else if (_wireT0Ms != null
                && (packet.Opcode == ZoneMessageOpcode.ZoneDoneSendingInitialData
                    || packet.Opcode == ZoneMessageOpcode.TerrainCellModifiedCellManifest
                    || packet.Opcode == ZoneMessageOpcode.ActivityBase))
            {
                long sinceT0 = nowMs - _wireT0Ms.Value;
                long sinceReady = _wireClientIsReadyMs.HasValue ? nowMs - _wireClientIsReadyMs.Value : -1;
                long sinceZoneDone = _wireZoneDoneMs.HasValue ? nowMs - _wireZoneDoneMs.Value : -1;
                if (packet.Opcode == ZoneMessageOpcode.ZoneDoneSendingInitialData)
                    _wireZoneDoneMs = nowMs;
                log.Info($"WIRE-TIMING {packet.Opcode}(0x{packet.Opcode:X}) enterSoeMs={sinceT0} sinceReadyMs={sinceReady} sinceZoneDoneMs={sinceZoneDone} utcMs={nowMs} liveReadyToZoneDone=1263 liveZoneDoneToA00=7286");
            }
            // #endregion

            Link.Send(data.ToArray());
        }

        /// <summary>T-KIRMMIN-WIRE-TIMING: stamp ClientIsReady C→S relative to SendSelf t=0.</summary>
        public void MarkClientIsReadyWireTiming()
        {
            long nowMs = GameClock.UtcNowOffset.ToUnixTimeMilliseconds();
            _wireClientIsReadyMs = nowMs;
            long sinceT0 = _wireT0Ms.HasValue ? nowMs - _wireT0Ms.Value : -1;
            log.Info($"WIRE-TIMING ClientIsReady(C→S) sinceSendSelfMs={sinceT0} utcMs={nowMs}");
        }

        /// <summary>
        /// The new-form models first (rewrite step W0.4, docs/refactor-plan.md "Packet models": one dispatcher, then the
        /// legacy path): true when <see cref="ZoneMessageManager.Dispatcher"/> took the packet. A family with no new-form
        /// model or [ZoneFamily] class (every family, until the module lanes move them) is not taken, and the packet goes on
        /// through <see cref="ZoneOpcodeCodec.GetOpcode"/> and the legacy table exactly as before. What it does with a taken
        /// packet mirrors <see cref="HandleZonePacket"/>: the same debug line once a model (or the fallback) has the packet
        /// (rewrite step W0.7: a family that moves logs as it did), an unreadable or short packet is dropped with a warning,
        /// trailing bytes are a warning, no handler is counted unanswered, and the handler runs under the same exception
        /// policy.
        /// </summary>
        private bool DispatchNewForm(byte[] data)
        {
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            if (dispatcher == null)
                return false;
            ZoneDispatch<WorldSession> packet = dispatcher.Decode(this, data, Direction.ToServer);
            if (packet.Outcome is ZoneDispatchOutcome.Message or ZoneDispatchOutcome.NoHandler or ZoneDispatchOutcome.Unreadable
                or ZoneDispatchOutcome.Fallback)
                log.Debug($"Received Zone packet {packet.Family.Base} sub 0x{packet.Sub:X}");
            switch (packet.Outcome)
            {
                case ZoneDispatchOutcome.Legacy:
                    return false;
                case ZoneDispatchOutcome.ShortHeader:
                    log.Warn($"Zone packet {packet.Family.Base} shorter than its header from {Player.CharacterName}: {BitConverter.ToString(data)}");
                    return true;
                case ZoneDispatchOutcome.Unreadable:
                    log.Warn($"Unreadable Zone packet {packet.Family.Base} sub 0x{packet.Sub:X} from {Player.CharacterName}: {packet.Error.Message}");
                    return true;
                case ZoneDispatchOutcome.NoHandler:
                    Network.OpcodeStats.Unanswered(packet.Family.StatsName, packet.Sub);
                    log.Warn($"Unhandled Zone packet {packet.Message.GetType().Name} ({packet.Family.Base} sub 0x{packet.Sub:X}).");
                    return true;
            }
            if (packet.TrailingBytes > 0)
                log.Warn($"Failed to read entire contents of Zone packet {packet.Message.GetType().Name} ({packet.TrailingBytes} bytes remaining)");
            if (!MessageHandlers.Run(log, () => packet.Run(this)))
                OnDisconnect();
            return true;
        }

        /// <summary>
        /// A client packet from the gateway (TunnelPacketFromExternalConnection): movement on the PositionUpdate channel,
        /// otherwise a zone packet as the 0.695 client sent it, past the gateway's flood limits.
        /// </summary>
        public void FromClient(Channel channel, byte[] data)
        {
            if (Disconnected)
                return;
            Receive(channel, data);
        }

        /// <summary>
        /// A client packet that arrived before the client's own SOE Disconnect but was still waiting for the world thread
        /// when the connection ended (the in-process gateway, <see cref="ClientSession.OnRemoved"/>). The link already
        /// reads as closed, so <see cref="FromClient"/> would drop it; it is handled as long as the zone session has not
        /// left yet. The client sends its last packets and its Disconnect back to back — e.g. Exit Game saves the
        /// preference document (PreferencePacketClientXml, sender FUN_142d59850 on the Exit path, Game/Characters/Preferences.cs)
        /// right before the process exits (review 2026-10-18b #1). Nothing is sent back (Flush sends nothing once the
        /// link is closed); <see cref="Game.Sessions.PlayerManager.Enter"/> refuses a closed connection, so a last movement packet
        /// can't make a ghost.
        /// </summary>
        public void FromClientBeforeClose(Channel channel, byte[] data)
        {
            if (closed)
                return;
            Receive(channel, data);
        }

        /// <summary>
        /// One client packet, in the receive path's fixed order (rewrite step H4, docs/refactor-plan.md "Handlers"): the
        /// pre-dispatch handlers registered with <see cref="ZonePreDispatchAttribute"/> are asked at their stage
        /// (<see cref="ZonePreDispatchStage"/>; the dispatcher refuses two for one stage):
        /// <list type="number">
        ///   <item>the PositionUpdate channel: movement, always taken (Network/Handlers/Core/MovementHandler);</item>
        ///   <item>a zone packet is counted as received (<see cref="OpcodeStats.Received"/>), then BeforeOpcode: the
        ///     WorldEditing 0x10C build cursor fast path (Network/Handlers/Construction/WorldEditingHandler);</item>
        ///   <item>BeforeModel, for a packet whose legacy opcode the codec knows: the telemetry and external-service reports
        ///     (Network/Handlers/Core/TelemetryHandler), with the body after the codec's header;</item>
        ///   <item>the new-form models (<see cref="DispatchNewForm"/>), then the legacy opcode codec;</item>
        ///   <item>an unknown opcode: UnknownOpcode (the same WorldEditing test once more), else it is counted unanswered;</item>
        ///   <item>a known one: <see cref="HandleZonePacket"/>, the legacy model lookup.</item>
        /// </list>
        /// BeforeModel ran inside <see cref="HandleZonePacket"/>, after the new-form dispatcher, until Phase 4 core step 3.
        /// No telemetry family had a new-form model or a family class, so the dispatcher never took one of its packets
        /// and the move changes nothing; it lets a telemetry family get client-to-server models (they are reached once
        /// the family leaves <c>Telemetry.IsTelemetry</c>; docs/packets/recipe.md "Telemetry families").
        /// </summary>
        private void Receive(Channel channel, byte[] data)
        {
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            if (channel == Channel.PositionUpdate)
            {
                dispatcher.PreDispatch(ZonePreDispatchStage.PositionUpdateChannel, this, data);
                return;
            }

            OpcodeStats.Received(data);
            if (dispatcher.PreDispatch(ZonePreDispatchStage.BeforeOpcode, this, data))
                return;
            (ZoneMessageOpcode? opcode, int offset) = ZoneOpcodeCodec.GetOpcode(data);
            byte[] body = null;
            if (opcode != null)
            {
                // Telemetry and external-service reports (Lua metrics, WallOfData, social share, …): recorded, never
                // answered, before any model is read, new-form or legacy (the BeforeModel pre-dispatch handler).
                body = new Span<byte>(data, offset, data.Length - offset).ToArray();
                if (dispatcher.PreDispatch(this, (ZoneMessageOpcode)opcode, body))
                    return;
            }
            if (DispatchNewForm(data))
                return;
            data = body ?? new Span<byte>(data, offset, data.Length - offset).ToArray();

            if (opcode == null)
            {
                if (dispatcher.PreDispatch(ZonePreDispatchStage.UnknownOpcode, this, data))
                    return;
                // The bases 0x104-0x117 that used to be read here as raw bytes (SocialShare 0x104, HeroicMovement 0x105,
                // MarketplaceImage 0x107, ToolBase 0x117) have enum values in their wire form since b653b73, so GetOpcode
                // finds them and they go through HandleZonePacket: telemetry (Game.Operations.Telemetry), Game.Combat.HeroicMovement,
                // Game.Construction.Templates.HandleImage and Building.Tools. WarpNetwork 0x113 is WarpNetworkWire (WarpNetworkHandler).
                Network.OpcodeStats.Unanswered("raw 0x" + (data.Length >= 2 ? $"{data[1]:X2}{data[0]:X2}" : "?"), data.Length > 2 ? data[2] : -1);
                log.Warn($"Unknown Zone Packet : {BitConverter.ToString(data)}");
                return;
            }

            var packet = new ZonePacket((ZoneMessageOpcode)opcode, data);
            HandleZonePacket(packet);
        }
    }
}
