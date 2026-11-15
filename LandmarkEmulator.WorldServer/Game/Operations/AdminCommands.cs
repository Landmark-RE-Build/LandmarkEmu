namespace LandmarkEmulator.WorldServer.Game.Operations
{
    /// <summary>
    /// The admin slash commands of the unmodified retail client. They are unlocked by the admin-player flag the server
    /// sends in SendSelfToClient (<c>IsAdminMaybe</c>, player +0x7b0d8 in 0.695; set for WorldServer.json "Admins",
    /// <see cref="Admin.IsAdmin"/>) and arrive as subs of the Command family (0x1E, u16 sub) — live's zone server
    /// ("ZoneCommand" handler group, the packet class names' PTR_s_ZoneCommand) answered them. Every sub is gated here
    /// again with <see cref="Admin.IsAdmin"/>: a flagged client is the only one that sends them, but a modified client
    /// could, so a non-admin's command is refused and logged.
    /// Layouts come from the 0.695 client's packet writers (trace/0695/admin-commands-695.md has each one with its
    /// function; [P] proven from the writer, [I] inferred) and are the packet models of
    /// LandmarkEmulator.Protocol/Zone/Messages/Command/ (one per sub; the handlers are in
    /// Network/Handlers/Core/CommandHandler.cs, which hand each command to <see cref="Run"/>). The common writer prefix is
    /// FUN_142c12ce0: u16 opcode 0x1E, u16 sub; strings are u32 length + UTF-8 bytes (FUN_142d4b510); u64 guids are
    /// written whole (FUN_142c02460).
    /// </summary>
    public static partial class AdminCommands
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Runs one admin command, read by its model (the handlers in Network/Handlers/Core/CommandHandler.cs). The gate: only a
        /// player in WorldServer.json "Admins" may run any of them; anyone else is logged (the retail client never sends these
        /// without the flag). Then a body that ended early (the model's Truncated) fails as the old hand-written reads failed
        /// after the gate, unless <paramref name="shortBodyFails"/> is false (the command answers a short body itself); a
        /// command that throws fails the same way: logged as an error and the admin told in chat.
        /// </summary>
        public static void Run(Player session, uint commandSub, ZoneMessage request, Action command, bool shortBodyFails = true)
        {
            if (!Admin.IsAdmin(session))
            {
                log.Warn($"{session.CharacterName} sent admin command 0x{commandSub:X} without being an admin (refused): {BitConverter.ToString(request.Source.ToArray())}");
                return;
            }
            try
            {
                if (shortBodyFails && request.Truncated)
                    Failed(session, commandSub, request, null);
                else
                    command();
            }
            catch (Exception exception)
            {
                Failed(session, commandSub, request, exception);
            }
        }

        /// <summary>The failure path of <see cref="Run"/>: the error with the body as it came, and a chat line to the admin.</summary>
        private static void Failed(Player session, uint commandSub, ZoneMessage request, Exception exception)
        {
            string body = BitConverter.ToString(request.Source.ToArray());
            if (exception != null)
                log.Error(exception, $"Admin command 0x{commandSub:X} from {session.CharacterName} failed: {body}");
            else
                log.Error($"Admin command 0x{commandSub:X} from {session.CharacterName} failed: {body} (the body ends early)");
            Chat.System(session, $"Admin command 0x{commandSub:X} failed on the server (see the server log).");
        }

        // ------------------------------------------------------------------------------------------------------------
        // Target resolution shared by the commands

        /// <summary>
        /// The client's "no guid" value (DAT_145462af8, the invalid-guid global): the commands put it in the guid field
        /// when the admin typed a name or had no admin target. The global lies in .bss (past the raw size 0x21fa00 of
        /// .data) and has 123 RIP-relative reads / compares but no write, LEA or pointer anywhere in the 0.695 exe
        /// (agent-leads-sweep.md L105, ripref.py + refscan.py), so its value is 0 [P]. All-ones is kept as a defensive
        /// alias only (no client sends it).
        /// </summary>
        private static bool NoGuid(ulong guid) => guid == 0 || guid == ulong.MaxValue;

        /// <summary>
        /// An online player by guid, else by name: exact (case-insensitive) first, then a unique prefix, then a unique
        /// substring ("/goto ... Accepts partial strings", the client's usage text).
        /// </summary>
        private static Player FindOnline(ulong guid, string name)
        {
            if (!NoGuid(guid) && PlayerManager.FindByGuid(guid) is Player byGuid)
                return byGuid;
            name = (name ?? "").Trim();
            if (name.Length == 0)
                return null;
            List<Player> online = PlayerManager.Snapshot().Where(p => !p.Disconnected && p.CharacterName != null).ToList();
            Player exact = online.FirstOrDefault(p => string.Equals(p.CharacterName, name, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
                return exact;
            var prefix = online.Where(p => p.CharacterName.StartsWith(name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (prefix.Count == 1)
                return prefix[0];
            var contains = online.Where(p => p.CharacterName.Contains(name, StringComparison.OrdinalIgnoreCase)).ToList();
            return contains.Count == 1 ? contains[0] : null;
        }

        /// <summary>A character (online or not) by guid or exact name, from the character database.</summary>
        private static CharacterModel FindCharacter(ulong guid, string name)
        {
            var database = Db.Characters;
            CharacterModel character = null;
            if (!NoGuid(guid))
                character = database.GetCharacterById(guid).GetAwaiter().GetResult();
            if (character == null && !string.IsNullOrWhiteSpace(name))
                character = database.FindCharacterByName(name.Trim());
            return character?.DeleteTime == null ? character : null;
        }

        // ------------------------------------------------------------------------------------------------------------
        // 1. /goto, /warp

        /// <summary>
        /// /goto [player|npc] &lt;name/guid&gt; — <see cref="CommandGotoRequest"/> 0x1E / 0x42E (layout there), sent by the
        /// client's command function FUN_1433a7d70. The client refuses to send it while mounted ("You must exit your vehicle
        /// to use the /goto command."). The server moves the admin next to the player, landscape change included
        /// (<see cref="Teleport.ToZone"/>, the same path as dev "tpto").
        /// </summary>
        public static void Goto(Player session, ulong guid, string name)
        {
            Player target = FindOnline(guid, name);
            if (target == null)
            {
                Chat.System(session, $"/goto: no online player matches \"{name}\"{(NoGuid(guid) ? "" : $" / guid {guid}")}.");
                log.Info($"{session.CharacterName} /goto {name} ({guid}): not found online.");
                return;
            }
            if (target == session)
            {
                Chat.System(session, "/goto: that is you.");
                return;
            }
            Vector3 spot = target.Position + new Vector3(1f, 0f, 0f);
            Teleport.ToZone(session, spot, target.ZoneId);
            Chat.System(session, $"Warping to {target.CharacterName} (landscape {target.ZoneId}, {spot.X:0.#}, {spot.Y:0.#}, {spot.Z:0.#}).");
            log.Info($"Admin {session.CharacterName} /goto {target.CharacterName} on {target.ZoneId} at {spot}.");
        }

        /// <summary>
        /// /goto waypoint [name/guid] (also "way") — <see cref="CommandGotoWapointRequest"/> 0x1E / 0x430 (layout there).
        /// Live warped the admin to that
        /// player's map waypoint. The server keeps no player waypoints yet (the map waypoint is placed client-side and
        /// no packet carrying it has been traced: OPEN-LEADS L104), so this is logged and answered with a chat line.
        /// </summary>
        public static void GotoWaypoint(Player session, ulong guid, string name)
        {
            log.Info($"Admin {session.CharacterName} /goto waypoint guid {guid} name \"{name}\": waypoints are not kept on the server yet (L104).");
            Chat.System(session, "/goto waypoint: the server does not know player waypoints yet.");
        }

        // ------------------------------------------------------------------------------------------------------------
        // 2. /target, /gm target

        /// <summary>
        /// /target &lt;name/guid&gt; (and /gm target) — AdminPacketVerifyAdminTarget 0x1E / 0x4B5. The client
        /// (FUN_1433a7420) first looks for the character among the entities it can see (FUN_142f853f0 by name,
        /// FUN_142cd1cb0 by guid) and sets the admin target itself; only when it is not in view it asks the server
        /// (<see cref="CommandVerifyAdminTargetRequest"/>). The reply is the same sub, <see cref="CommandVerifyAdminTarget"/>:
        /// the client sets the admin target to its guid. The admin target then feeds
        /// /goto, /ammo add, /profile ... (their "Admin Target Compatible" usage text).
        /// Any character counts, online or not (the character database), as live's target was a guid.
        /// "/target clear" is client-side ("Admin Target Cleared.").
        /// </summary>
        public static void VerifyTarget(Player session, ulong guid, string name)
        {
            CharacterModel character = FindCharacter(guid, name);
            if (character == null)
            {
                // The client's own text for a miss is "Could not locate target." (local lookups); no reply means the
                // target stays as it was.
                Chat.System(session, $"Could not locate target \"{name}\".");
                log.Info($"Admin {session.CharacterName} /target {name} ({guid}): no such character.");
                return;
            }
            session.Send(new CommandVerifyAdminTarget { Guid = character.Id, Name = character.Name ?? "" });
            log.Info($"Admin {session.CharacterName} /target {character.Name} = guid {character.Id}.");
        }

        // ------------------------------------------------------------------------------------------------------------
        // 3. /hideme

        /// <summary>Admins hidden from the other players (guids); checked by <see cref="PlayerManager"/>.</summary>
        private static readonly HashSet<ulong> hidden = new();

        /// <summary>Is this player hidden from everyone else (/hideme)?</summary>
        public static bool IsHidden(Player session)
        {
            lock (hidden)
                return session != null && hidden.Contains(session.PlayerGuid);
        }

        /// <summary>
        /// /hideme [on|off] — <see cref="CommandHideMe"/> 0x1E / 0x458 (layout there; an empty body is "off"). The server takes the admin out of everyone else's view
        /// (PlayerUpdateRemovePlayer, as a landscape change does) and keeps them out while hidden: no introduction to
        /// players arriving later, no movement fan-out; unhiding introduces them again (<see cref="PlayerManager.Reshow"/>).
        /// The admin's own client keeps its character.
        /// </summary>
        public static void HideMe(Player session, bool hide)
        {
            SetHidden(session, hide);
            Chat.System(session, hide ? "You are now hidden from other players." : "You are visible to other players again.");
            log.Info($"Admin {session.CharacterName} /hideme {(hide ? "on" : "off")}.");
        }

        private static void SetHidden(Player session, bool hide)
        {
            lock (hidden)
            {
                if (hide)
                    hidden.Add(session.PlayerGuid);
                else
                    hidden.Remove(session.PlayerGuid);
            }
            // Reshow removes the player from everyone on the landscape and introduces them again — the introduction is
            // skipped while hidden, so the same call hides and unhides.
            PlayerManager.Reshow(session);
        }

        /// <summary>A hidden admin that logs out is forgotten (the flag is per session, not saved).</summary>
        public static void Leave(Player session)
        {
            lock (hidden)
                hidden.Remove(session.PlayerGuid);
            lock (runSpeeds)
                runSpeeds.Remove(session.PlayerGuid);
        }

        // ------------------------------------------------------------------------------------------------------------
        // 4. /runspeed

        /// <summary>Admin run speeds (m/s) that replace the movement-speed stat (cStatTypeMovementSpeed 5).</summary>
        private static readonly Dictionary<ulong, float> runSpeeds = new();

        /// <summary>The admin's chosen run speed, or null for the normal stat (<see cref="Abilities.CalculatedStats"/>).</summary>
        public static float? RunSpeedOf(Player session)
        {
            lock (runSpeeds)
                return session != null && runSpeeds.TryGetValue(session.PlayerGuid, out float speed) ? speed : null;
        }

        /// <summary>
        /// /runspeed inc|dec &lt;n&gt; | default | &lt;speed&gt; — <see cref="CommandRunSpeed"/> 0x1E / 0x4D8 (command
        /// FUN_1433b2a20): the run speed in metres per second the client worked out ("run speed is %.2f meters/sec": the controller's current speed, vfunc +0xC0). What the command
        /// sends (agent-leads-sweep.md L105) [P]:
        /// <list type="bullet">
        /// <item>"default" sends <b>0.0</b> (LAB_1433b2ec5 sets both locals to 0) — the client's own "reset" value;</item>
        /// <item>"inc n" sends the current speed + n and "dec n" the current speed − n, both floored at DAT_144c410f0 =
        /// f32 1.0 (.rdata bytes 00 00 80 3F);</item>
        /// <item>an absolute n below 0 is sent as 0, so a typed "/runspeed 0" also means default.</item>
        /// </list>
        /// The client prints "Player run speed set to %.3f" itself and keeps the value (DAT_145439f60, 0 = no override;
        /// offline it prints "Player run speed reset to default." for 0). So the server treats 0 (anything under 0.001) as
        /// <b>remove the override</b>, as does the normal speed itself; before this, 0 was stored as a 0 m/s run speed and pinned the admin in place. Any other speed is
        /// applied as the calculated movement-speed stat (5; the client's default is 12, DefaultCalculatedStats) and the
        /// stats are re-sent [I: the stat is what the server has for run speed; live's zone server may have changed the
        /// controller directly]. The client can also read this sub back (see the model) — not sent.
        /// </summary>
        public static void Runspeed(Player session, float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0f || speed > 1000f)
            {
                Chat.System(session, $"/runspeed: {speed} is out of range.");
                return;
            }
            float normal = DefaultCalculatedStats.Player.FirstOrDefault(s => s.StatId == 5).Value;
            bool reset = speed < 0.001f || Math.Abs(speed - normal) < 0.001f;
            lock (runSpeeds)
            {
                if (reset)
                    runSpeeds.Remove(session.PlayerGuid);
                else
                    runSpeeds[session.PlayerGuid] = speed;
            }
            session.SendCalculatedStats();
            if (speed < 0.001f)
                Chat.System(session, $"Run speed reset to default ({normal:0.##} m/s).");
            log.Info($"Admin {session.CharacterName} /runspeed {(reset ? "default" : speed.ToString("0.###"))} (stat 5; normal {normal}).");
        }

        // ------------------------------------------------------------------------------------------------------------
        // 5. /gametime, /servertime, /zonetime, /clienttime

        /// <summary>
        /// /servertime (FUN_1433b3d00, tunnel channel 1 = world) and /zonetime (FUN_1433b7350, channel 0 = zone):
        /// hour &lt;h&gt; | pause | sync | warp &lt;n&gt; — <see cref="CommandGameTime"/> 0x1E / 0x429 (layout and what the
        /// command fills in there). So: +0x20 = toggle pause,
        /// +0x21 = resync, +0x22 = hour (0xFF none; /servertime checks 0-24), +0x23 / +0x24 = 0xFF (never set by the
        /// command: minute / second by position [I]), +0x28 = game seconds per real second (0 none). Both commands go
        /// to the same world clock here; everyone online is re-synced (GameTimeSync) after a change.
        /// </summary>
        public static void GameTime(Player session, byte pause, byte sync, byte hour, byte minute, byte second, float warp,
            ReadOnlyMemory<byte> source)
        {
            string what;
            if (pause != 0)
            {
                WorldClock.SetPaused(!WorldClock.Paused);
                what = WorldClock.Paused ? "paused" : "resumed";
            }
            else if (sync != 0)
                what = "re-synced";
            else if (hour != 0xFF)
            {
                double h = hour + (minute != 0xFF ? minute / 60.0 : 0) + (second != 0xFF ? second / 3600.0 : 0);
                WorldClock.SetHour(h % 24);
                what = $"set to {hour:00}:{(minute != 0xFF ? minute : 0):00}";
            }
            else if (warp != 0f && !float.IsNaN(warp) && !float.IsInfinity(warp))
            {
                WorldClock.SetRate(warp);
                what = $"warp {WorldClock.Rate:0.##} game s per real s";
            }
            else
            {
                log.Info($"Admin {session.CharacterName} /gametime with no change: {BitConverter.ToString(source.ToArray())}");
                return;
            }
            SyncEveryone();
            Chat.System(session, $"World time {what}: now {WorldClock.SecondsOfDay / 3600:0.00} h{(WorldClock.Paused ? " (paused)" : "")}.");
            log.Info($"Admin {session.CharacterName} /gametime: {what}; clock {WorldClock.SecondsOfDay / 3600:F2} h, rate {WorldClock.CycleSpeed}.");
        }

        /// <summary>Sends the world clock to everyone online (the GameTimeSync the client asks for periodically).</summary>
        private static void SyncEveryone()
        {
            foreach (Player player in PlayerManager.Snapshot().Where(p => !p.Disconnected))
                player.Send(new GameTimeSync
                {
                    Time = WorldClock.SyncTime(Sessions.ClientClock.LastClientTime),
                    CycleSpeed = WorldClock.CycleSpeed,
                    Paused = false,
                });
        }

        /// <summary>
        /// /clienttime set|hour|pause|sync|warp|advance|reverse — <see cref="CommandClientTimeRequest"/> 0x1E / 0x42A
        /// (command FUN_1433b55e0; layout there). The client reads the same sub back (<see cref="CommandClientTime"/>) and
        /// applies it to its own clock, ClientGameTimeManager
        /// DAT_1454319a0 (constructor FUN_1431da650): the 7-entry jump table at 0x1433ba644 (cases 0x1433ba349, 36b,
        /// 3dd, 3f9, 44f, 48d, 531; agent-leads-sweep.md L106) [P]:
        /// <list type="table">
        /// <item><term>1 set</term><description>SetTime(a, b, c, false) — integers h, m, s (vtable +0x28)</description></item>
        /// <item><term>2 hour</term><description>f32 a hours → h = int(a) % 24, m = int(a·60) % 60, s = int(a·3600) % 60</description></item>
        /// <item><term>3 pause</term><description>toggles paused (+0xc0)</description></item>
        /// <item><term>4 sync</term><description>clears the warp flag (+0xc1) and paused, rate (+0xb4) = 8.0</description></item>
        /// <item><term>5 warp</term><description>if f32 a ≠ 0: warp flag on, rate = a game s per real s</description></item>
        /// <item><term>6 advance</term><description>now + a·3600 s (f32 a hours; constant 3600.0 at 0x144722210)</description></item>
        /// <item><term>7 reverse</term><description>now − a·3600 s, mod 86400</description></item>
        /// </list>
        /// So the command changes only the admin's own client clock, and live's zone server answered by echoing the
        /// packet to the sender [I: the client has a reader and handler for the sub and no other source of it]. The
        /// server echoes valid modes unchanged; it refuses mode 0 / &gt; 7 and NaN / infinite floats (the client would
        /// drop the first and corrupt its clock with the second). The client's default rate 8.0 (DAT_144722208, a
        /// double; a setting with hash −0x7e31ddd1 could override it) is the server's
        /// <see cref="WorldClock.DefaultCycleSpeed"/>. The next GameTimeSync (handler FUN_1431dace0: sets the time, rate
        /// +0xb4 and paused unconditionally) puts the client back on the world clock, so a /clienttime change lasts until
        /// then. For "sync" the server sends that GameTimeSync right after the echo, so the client rejoins the world
        /// clock at once, not just its default rate [I: the name; the client's own case only resets the rate].
        /// </summary>
        public static void ClientTime(Player session, uint mode, uint a, uint b, uint c)
        {
            float fa = BitConverter.Int32BitsToSingle((int)a);
            string what;
            switch (mode)
            {
                case 1: what = $"set to {a:00}:{b:00}:{c:00}"; break;
                case 2: what = $"hour {fa:0.##}"; break;
                case 3: what = "pause toggled"; break;
                case 4: what = "synced to the world clock"; break;
                case 5: what = fa != 0f ? $"warp {fa:0.##} game s per real s" : "warp 0 (ignored by the client)"; break;
                case 6: what = $"advanced {fa:0.##} h"; break;
                case 7: what = $"reversed {fa:0.##} h"; break;
                default:
                    Chat.System(session, $"/clienttime: mode {mode} is not one the client knows (1-7).");
                    log.Info($"Admin {session.CharacterName} /clienttime mode {mode}: refused.");
                    return;
            }
            if ((mode is 2 or 5 or 6 or 7) && (float.IsNaN(fa) || float.IsInfinity(fa)))
            {
                Chat.System(session, "/clienttime: the value is not a number.");
                return;
            }
            session.Send(new CommandClientTime { Mode = mode, A = a, B = b, C = c });
            if (mode == 4)
                session.Send(new GameTimeSync
                {
                    Time = WorldClock.SyncTime(Sessions.ClientClock.LastClientTime),
                    CycleSpeed = WorldClock.CycleSpeed,
                    Paused = false,
                });
            Chat.System(session, $"Client time {what} (your client only; the next time sync restores the world clock).");
            log.Info($"Admin {session.CharacterName} /clienttime {what} ({a:X8} {b:X8} {c:X8}): echoed to the client.");
        }

        // ------------------------------------------------------------------------------------------------------------
        // 6. /prop

        /// <summary>
        /// /prop &lt;prop id&gt; — <see cref="CommandSpawnProp"/> 0x1E / 0x4EA (layout there). The server puts a free prop
        /// there (<see cref="Props.PlaceAdmin"/>) owned by the admin, persisted, shown to the landscape.
        /// </summary>
        public static void SpawnProp(Player session, uint count, IReadOnlyList<CommandSpawnPropEntry> props, bool propsTruncated)
        {
            if (count > 64)
            {
                Chat.System(session, $"/prop: {count} props in one command is too many.");
                return;
            }
            foreach (CommandSpawnPropEntry prop in props)
            {
                uint propId = prop.PropId;
                var position = new Vector3(prop.X, prop.Y, prop.Z);
                var rotation = new Vector4(prop.RotationX, prop.RotationY, prop.RotationZ, prop.RotationW);
                var scale = new Vector4(prop.ScaleX, prop.ScaleY, prop.ScaleZ, prop.ScaleW);
                ulong guid = Props.PlaceAdmin(session, propId, position, rotation, scale);
                if (guid == 0)
                    Chat.System(session, $"/prop: prop {propId} has no model (not placed).");
                else
                    Chat.System(session, $"Prop {propId} placed as 0x{guid:X} at {position.X:0.#}, {position.Y:0.#}, {position.Z:0.#}.");
                log.Info($"Admin {session.CharacterName} /prop {propId} at {position} rot {rotation} scale {scale}: guid 0x{guid:X}.");
            }
            // The old read went prop by prop and threw at the one the body cut off, after placing those before it.
            if (propsTruncated)
                throw new EndOfStreamException($"The /prop body ends inside prop {props.Count + 1} of {count}.");
        }

        /// <summary>
        /// /prop reset_zone_and_wipe_db_forever_with_no_undo — <see cref="CommandDeleteAllProps"/> 0x1E / 0x4ED (header
        /// only). Live wiped every prop of the zone. Refused here: logged with who
        /// tried, nothing deleted (a dev-only wipe stays a server-side operation).
        /// </summary>
        public static void DeleteAllProps(Player session)
        {
            log.Warn($"Admin {session.CharacterName} asked to delete ALL props on landscape {session.ZoneId} (0x4ED): refused.");
            Chat.System(session, "Deleting all props is disabled on this server.");
        }

        // ------------------------------------------------------------------------------------------------------------
        // 7. Decoded and logged: no matching server feature yet (or the semantics are not proven)

        /// <summary>
        /// /vehicle &lt;vehicle id&gt; [auto mount] [faction id] — <see cref="CommandSpawnVehicle"/> 0x1E / 0x49C (layout
        /// there). Vehicles are not
        /// built on the server (no vehicle module yet: OPEN-LEADS L107), so this is logged with its fields.
        /// </summary>
        public static void SpawnVehicle(Player session, uint vehicleId, byte faction, Vector3 position, float yaw, float unused, bool autoMount)
        {
            log.Info($"Admin {session.CharacterName} /vehicle {vehicleId} faction {faction} at {position} yaw {yaw:0.##} ({unused}) autoMount {autoMount}: vehicles are not built yet (L107).");
            Chat.System(session, $"/vehicle {vehicleId}: vehicles are not on this server yet.");
        }

        /// <summary>
        /// /setmodel &lt;model id&gt; — <see cref="CommandSetModel"/> 0x1E / 0x4F0 (layout there). The target (the admin when no admin target is set) is
        /// shown as that Models.txt model to everyone on the landscape: PlayerUpdate UpdateTemporaryAppearance 0x26 / 9,
        /// the only client path into ProxiedCharacter::SwitchToTemporaryAppearance (<see cref="TemporaryAppearance"/>).
        /// <c>/setmodel 0</c> brings the own body back (RemoveTemporaryAppearance 0x26 / 0xA). Until 2026-10-26 logged only.
        /// </summary>
        public static void SetModel(Player session, ulong target, uint modelId)
        {
            Player who = NoGuid(target) ? session : PlayerManager.FindByGuid(target);
            if (who == null)
            {
                log.Info($"Admin {session.CharacterName} /setmodel {modelId} for {target}: no such player online.");
                Chat.System(session, $"/setmodel {modelId}: that player is not online.");
                return;
            }
            log.Info($"Admin {session.CharacterName} /setmodel {modelId} for {who.CharacterName}.");
            TemporaryAppearance.Set(who, modelId);
            Chat.System(session, modelId == 0
                ? $"/setmodel: {who.CharacterName} has their own body again."
                : $"/setmodel {modelId}: {who.CharacterName} is shown as model {modelId}.");
        }

        /// <summary>
        /// /ammo add &lt;count&gt; [ammo slot] [equipment slot] | addto &lt;name/guid&gt; &lt;count&gt; [slot] [slot] —
        /// <see cref="CommandAddAmmo"/> 0x1E / 0x499 (layout there). There is no ammo system in Landmark's shipped weapons (OPEN-LEADS L107):
        /// logged.
        /// </summary>
        public static void AddAmmo(Player session, string name, ulong target, uint count, uint ammoSlot, uint equipSlot)
        {
            log.Info($"Admin {session.CharacterName} /ammo {count} to \"{name}\" / {target} (ammo slot {(int)ammoSlot}, equipment slot {(int)equipSlot}): no ammo system (L107).");
            Chat.System(session, "/ammo: there is no ammo on this server.");
        }

        /// <summary>
        /// /weaponset profile|equip|cycle|dump|select ... — <see cref="CommandWeaponSet"/> 0x1E / 0x4EE (layout there).
        /// Weapon-set
        /// profiles are not a server feature here (the hotbar loadouts are the client's): logged.
        /// </summary>
        public static void WeaponSet(Player session, ulong target, string command, string args)
        {
            log.Info($"Admin {session.CharacterName} /weaponset {command} [{args}] for {(NoGuid(target) ? "self" : target.ToString())}: not built (L107).");
            Chat.System(session, $"/weaponset {command}: not built on this server yet.");
        }

        /// <summary>
        /// /placedeffect &lt;command&gt; &lt;args&gt; — <see cref="CommandPlacedEffect"/> 0x1E / 0x4EF (layout there). The
        /// sub-commands are server-side strings
        /// the client never names (OPEN-LEADS L107): logged.
        /// </summary>
        public static void PlacedEffect(Player session, ulong target, string command, string args)
        {
            log.Info($"Admin {session.CharacterName} /placedeffect {command} [{args}] for {(NoGuid(target) ? "self" : target.ToString())}: not built (L107).");
            Chat.System(session, $"/placedeffect {command}: not built on this server yet.");
        }

        /// <summary>
        /// Free-fly hide — <see cref="CommandFreeFlyHide"/> 0x1E / 0x4F1 (layout there; an empty body is "off"). What live hid (the character while free-flying, or the
        /// free-fly camera's marker) is not proven (OPEN-LEADS L107), so this only logs; /hideme hides the player.
        /// </summary>
        public static void FreeFlyHide(Player session, bool hide)
        {
            log.Info($"Admin {session.CharacterName} free-fly hide {(hide ? "on" : "off")}: semantics not proven (L107), nothing applied.");
        }

        // ------------------------------------------------------------------------------------------------------------
        // Friends

        /// <summary>
        /// /friend forceadd &lt;target&gt; [source] — <see cref="CommandForceAddFriendRequest"/> 0x1E / 0x4CF (layout in
        /// <see cref="CommandForceFriendRequest"/>). Puts the target on the source's friends list without a request.
        /// Handed to the social service like the player's own friend requests (<see cref="Social.ISocialService.AdminFriend"/>:
        /// in-process <see cref="Friends.HandleAdminForce(Player, ushort, AdminFriends.Request)"/>, or the remote service when SOCIAL_ADDRESS is set), so the
        /// change lands where the friends lists really live; layout and rules: Internal/Social/AdminFriends.cs.
        /// </summary>
        public static void ForceAddFriend(Player session, CommandForceAddFriendRequest request)
            => Social.SocialServices.Service.AdminFriend(session, (ushort)CommandSub.ForceAddFriendRequest, request);

        /// <summary>
        /// /friend remove &lt;target&gt; [source] — <see cref="CommandForceRemoveFriendRequest"/> 0x1E / 0x4D0 (layout in
        /// <see cref="CommandForceFriendRequest"/>). Takes the
        /// target off the source's list, as the source's own RemoveFriendRequest would, through the social service
        /// (<see cref="ForceAddFriend"/>).
        /// </summary>
        public static void ForceRemoveFriend(Player session, CommandForceRemoveFriendRequest request)
            => Social.SocialServices.Service.AdminFriend(session, (ushort)CommandSub.ForceRemoveFriendRequest, request);

        /// <summary>
        /// The outcome of a force-add / force-remove, wherever it was carried out: logged as it really ended, and told to
        /// the admin (when still online) — except a removal from the admin's own list, for which their client already
        /// shows text 560713 "[X] has been removed from your friends list.".
        /// </summary>
        public static void ReportFriendResult(Player admin, ushort sub, Internal.Social.AdminFriendOutcome outcome,
            string target, string source, bool sourceIsAdmin, string adminName = null)
        {
            string line = Internal.Social.AdminFriends.Describe(sub, outcome, target, source, sourceIsAdmin);
            log.Info($"Admin {admin?.CharacterName ?? adminName ?? "?"} /friend {Internal.Social.AdminFriends.Verb(sub)} {target} [{source}]: {outcome} — {line}");
            if (admin == null || (sourceIsAdmin && outcome == Internal.Social.AdminFriendOutcome.Removed))
                return;
            Chat.System(admin, line);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Profiles

        /// <summary>
        /// /profile add|setgroup|delete|select|setrank|setJobExp|showSelected|list — <see cref="CommandProfileBase"/> 0x1E /
        /// 0x3EC (the profile subs and their bodies there). The target is the typed guid or the admin target. Live's job profiles (ranks, job
        /// experience) are not a server feature of this build's game (OPEN-LEADS L107): decoded and logged.
        /// </summary>
        public static void Profile(Player session, ushort profileSub, uint profileId, uint value, ulong target, ReadOnlyMemory<byte> source)
        {
            string[] names = { "", "add", "delete", "setxp", "setrank", "select", "showselected", "list", "setgroup" };
            string name = profileSub < names.Length ? names[profileSub] : $"sub {profileSub}";
            string detail;
            switch (profileSub)
            {
                case 1: case 2: case 5: case 8:
                    detail = $"profile {profileId} target {target}";
                    break;
                case 3: case 4:
                    detail = $"profile {profileId} value {value} target {target}";
                    break;
                case 6: case 7:
                    detail = $"target {target}";
                    break;
                default:
                    detail = BitConverter.ToString(source.ToArray());
                    break;
            }
            log.Info($"Admin {session.CharacterName} /profile {name} {detail}: job profiles are not built (L107).");
            Chat.System(session, $"/profile {name}: not built on this server yet.");
        }
    }
}
