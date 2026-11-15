// DevCommands.Server.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Server group (the wiki's Server commands page, tools/wiki_reference.py). Running the server:
// the shutdown countdown, broadcasts, kicks, the login and travel queue limits, the Teleport to Friend cooldown,
// garbage collection.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Server group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunServer(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "shutdown":
                {
                    // shutdown <seconds> [message] | shutdown cancel: the server shutdown countdown (Game.Operations.Shutdown).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', 2) : Array.Empty<string>();
                    if (a.Length > 0 && a[0] == "cancel")
                        Shutdown.Cancel();
                    else if (a.Length > 0 && int.TryParse(a[0], out int seconds))
                        Shutdown.Schedule(seconds, a.Length > 1 ? a[1] : "");
                    break;
                }
                case "broadcast":
                {
                    // broadcast <text>: a System Broadcast (BaseBroadcastPacket 0x4F, Game.Operations.Broadcasts) to the targets
                    // ("System Broadcast: <text>" on screen and in chat). "broadcast raw <text>" sends kind 0 (the text
                    // alone); "broadcast from <Name> <text>" a player broadcast ("Broadcast from <Name>: <text>").
                    string text = parts.Length > 1 ? parts[1].Trim() : "";
                    short kind = Broadcasts.SystemKind;
                    string sender = "";
                    if (text.StartsWith("raw ", StringComparison.OrdinalIgnoreCase))
                    {
                        kind = Broadcasts.Plain;
                        text = text[4..].Trim();
                    }
                    else if (text.StartsWith("from ", StringComparison.OrdinalIgnoreCase) && text[5..].Trim().Split(' ', 2) is { Length: 2 } from)
                    {
                        sender = from[0];
                        text = from[1].Trim();
                    }
                    if (text.Length > 0)
                        Broadcasts.Send(targets, text, kind, sender);
                    break;
                }
                case "kick":
                {
                    // @Name kick [seconds] [reason] | @Name kick cancel: removes that player (Game.Operations.Kicks): warnings
                    // (PendingKickFromServer 0x65 + a readable line) during the countdown, then KickedFromServer 0x53
                    // and the connection closes. Needs "@Name": a bare "kick" would remove everyone.
                    if (!raw.TrimStart().StartsWith("@"))
                    {
                        log.Warn($"Dev command \"{line}\": kick needs a player (\"@Name kick …\"); not run.");
                        return Outcome.SkipLine;
                    }
                    string[] a = parts.Length > 1 ? parts[1].Trim().Split(' ', 2) : Array.Empty<string>();
                    if (a.Length > 0 && a[0] == "cancel")
                    {
                        foreach (Player session in targets)
                            Kicks.Cancel(session);
                        break;
                    }
                    int seconds = 0;
                    string reason = parts.Length > 1 ? parts[1].Trim() : "";
                    if (a.Length > 0 && int.TryParse(a[0], out seconds))
                        reason = a.Length > 1 ? a[1] : "";
                    foreach (Player session in targets)
                        Kicks.Kick(session, seconds, reason, "dev command");
                    break;
                }
                case "gc":
                    // gc: full compacting garbage collection (memory measurements), then the heap size.
                    System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                    GC.Collect(2, GCCollectionMode.Forced, true, true);
                    log.Info($"gc: heap {GC.GetTotalMemory(false) / (1024 * 1024)} MB, {Terrain.EnvironmentServer.Instance.MemoryReport()}");
                    break;
                case "maxplayers":
                    // maxplayers <n> | full | config: the world's limit at run time, reported to the login server's
                    // queue with the next heartbeat (0 = no limit; "full" queues every login, for single-client tests).
                    LoginQueue.Override = parts.Length > 1 && parts[1].Trim() == "full" ? LoginQueue.Full
                        : parts.Length > 1 && int.TryParse(parts[1].Trim(), out int maxPlayers) ? maxPlayers : null;
                    log.Info($"Login queue limit: {LoginQueue.MaxPlayers} (0 = none).");
                    break;
                case "friendtpcooldown":
                    // friendtpcooldown <seconds>: Teleport to Friend's cooldown at run time (0 = none, as live since
                    // 5 May 2015; 1800 = the 2014 alpha's 30 minutes). Setting FriendTeleportCooldownSeconds.
                    if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out int friendCooldown)
                        && WorldConfig.Current is { } friendConfig)
                        friendConfig.FriendTeleportCooldownSeconds = Math.Max(0, friendCooldown);
                    // The client checks it itself from 187's caster info (L182): everyone gets the new value.
                    foreach (Player session in everyone)
                        Combat.CasterInfo.SendFriendTeleportCasterInfo(session);
                    log.Info($"Teleport to Friend cooldown: {WorldConfig.Current?.FriendTeleportCooldownSeconds ?? 0} s.");
                    break;
                case "landscapecap":
                    // landscapecap <n> | full | config | text <id>: the travel queue's per-landscape limit at run
                    // time (0 = none; "full" queues every Travel-window arrival, for single-client tests), or the
                    // text of its "place free" Game Action Queue item (TravelQueue, L60). Prints the queue.
                    if (parts.Length > 1 && parts[1].Trim().StartsWith("text", StringComparison.OrdinalIgnoreCase))
                    {
                        if (uint.TryParse(parts[1].Trim().Substring(4).Trim(), out uint readyText))
                            TravelQueue.ReadyText = readyText;
                    }
                    else if (parts.Length > 1)
                        TravelQueue.Override = parts[1].Trim() == "full" ? TravelQueue.Full
                            : int.TryParse(parts[1].Trim(), out int landscapeCap) ? landscapeCap : null;
                    log.Info(TravelQueue.Describe() + $" Ready text {TravelQueue.ReadyText}.");
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
