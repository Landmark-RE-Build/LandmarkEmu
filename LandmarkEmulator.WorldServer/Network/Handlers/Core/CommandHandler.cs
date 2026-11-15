// CommandHandler.cs: the Command 0x1E handler (a cross-module family: interactions, friends, chat channels, slash and
// admin commands), one handler method per sub with a model since Phase 5 lane L13 (until then one switch); split out
// of InteractionHandler unchanged (rewrite step H3a), the InteractRequest chain then moved into Game/Fixtures/Interactions.cs (H3b;
// docs/refactor-plan.md "Handlers"). A sub with a packet model of its own has a handler method in a part file
// (Social/CommandHandler.Social.cs: IgnoreRequest, rewrite step W0.7, and the social subs; Core/CommandHandler.Interaction.cs:
// the interaction and item subs; Phase 5, lane L13); the session and command subs (slash commands, AFK, player
// positions, teleports, the client's reports) and the admin subs (through Game/Operations/AdminCommands.Run) have their
// handler methods in this file. The legacy CommandRequest model and its switch are retired (Phase 5, lane L13): this
// is the family class, and every sub without a model goes to its fallback, as it went to the switch's default.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Command 0x1E (u16 sub): the family class. Every sub the server handles has a model and a handler method here or in
    /// the part files; any other sub goes to <see cref="Other"/>; a packet too short for its u16 sub is dropped by the
    /// dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.Command)]
    public static partial class CommandHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// StringCommand (Command 0x1E sub 0x43, <see cref="CommandStringCommand"/>): a "/name args" of the zone's command
        /// list (Game.Characters.Emotes).
        /// </summary>
        [ZoneMessageHandler]
        public static void StringCommand(WorldSession session, CommandStringCommand request)
            => Game.Characters.Emotes.HandleCommand(session.Player, request.Name, request.Arguments);

        /// <summary>
        /// ExecuteCommand (Command 0x1E sub 0x47, <see cref="CommandExecuteCommand"/>): a command added by AddWorldCommand /
        /// AddZoneCommand (0x45 / 0x46), sent on channel 1 or 0 (Game.Operations.DynamicCommands).
        /// </summary>
        [ZoneMessageHandler]
        public static void ExecuteCommand(WorldSession session, CommandExecuteCommand request)
            => Game.Operations.DynamicCommands.HandleExecute(session.Player, request.Hash, request.Line);

        /// <summary>CommandPacketAFKRequest (Command 0x1E sub 0x3B, <see cref="CommandAfk"/>, /afk): see Game.Sessions.Afk.</summary>
        [ZoneMessageHandler]
        public static void Afk(WorldSession session, CommandAfk request)
            => Game.Sessions.Afk.Toggle(session.Player);

        /// <summary>
        /// CommandPacketRequestPlayerPositions (Command 0x1E sub 0x24, <see cref="CommandRequestPlayerPositions"/>; Lua
        /// Ui.RequestPlayerPositions): answered with 0x25, which the client reads and drops; see Game.Sessions.PlayerPositions.
        /// </summary>
        [ZoneMessageHandler]
        public static void RequestPlayerPositions(WorldSession session, CommandRequestPlayerPositions request)
            => Game.Sessions.PlayerPositions.Handle(session.Player, request.PlayerMissing ? session.Player.PlayerGuid : request.Player,
                request.First != 0, request.Second != 0);

        /// <summary>
        /// CommandPacketRendererDump (Command 0x1E sub 0x3F, <see cref="CommandReportRendererDump"/>, header only): a renderer
        /// report; recorded (Game.Operations.Telemetry).
        /// </summary>
        [ZoneMessageHandler]
        public static void ReportRendererDump(WorldSession session, CommandReportRendererDump request)
            => Game.Operations.Telemetry.Record(session.Player, "RendererDump", request.Tail);

        /// <summary>
        /// CommandPacketHexPermissions (Command 0x1E sub 0x34, <see cref="CommandHexPermissions"/>, {4-byte bitset};
        /// FUN_142d10ad0, at zone-in / teleport): sent only by a non-admin client whose config string (global 0x1451f5a20,
        /// from a client-config field) is non-empty, which the retail config leaves empty; PlanetSide 2 hex territory,
        /// nothing in Landmark. Accepted, no reply (agent-l140.md B4).
        /// </summary>
        [ZoneMessageHandler]
        public static void HexPermissions(WorldSession session, CommandHexPermissions request)
            => log.Debug($"{session.Player.CharacterName}: HexPermissions {BitConverter.ToString(request.Tail)} (ignored).");

        // TeleportToLocation / …Ex / TeleportManagedToLocation (FUN_1433c80a0): the Escape menu's "Evac to Safety",
        // /location, /teleporttocamera, the admin map teleport. The client stops moving until a TeleportToLocation answers
        // it, so every one is answered, a body too short for the position too (Game.World.TeleportRequests).

        /// <summary>TeleportToLocation (Command 0x1E sub 0x51, <see cref="CommandTeleportToLocation"/>).</summary>
        [ZoneMessageHandler]
        public static void TeleportToLocation(WorldSession session, CommandTeleportToLocation request)
        {
            const uint sub = CommandSub.TeleportToLocation;
            if (request.Truncated)
                Game.World.TeleportRequests.TooShort(session.Player, sub, request.Tail.Length);
            else
                Game.World.TeleportRequests.Handle(session.Player, sub, new Vector3(request.X, request.Y, request.Z), null, 0);
        }

        /// <summary>TeleportToLocationEx (Command 0x1E sub 0x52, <see cref="CommandTeleportToLocationEx"/>): with a new heading.</summary>
        [ZoneMessageHandler]
        public static void TeleportToLocationEx(WorldSession session, CommandTeleportToLocationEx request)
        {
            const uint sub = CommandSub.TeleportToLocationEx;
            if (request.Truncated)
                Game.World.TeleportRequests.TooShort(session.Player, sub, request.Tail.Length);
            else
                Game.World.TeleportRequests.Handle(session.Player, sub, new Vector3(request.X, request.Y, request.Z),
                    request.HasRotation ? new Quaternion(request.RotationX, request.RotationY, request.RotationZ, request.RotationW) : null, 0);
        }

        /// <summary>TeleportManagedToLocation (Command 0x1E sub 0x3F6, <see cref="CommandTeleportManagedToLocation"/>): on a mover.</summary>
        [ZoneMessageHandler]
        public static void TeleportManagedToLocation(WorldSession session, CommandTeleportManagedToLocation request)
        {
            const uint sub = CommandSub.TeleportManagedToLocation;
            if (request.Truncated)
                Game.World.TeleportRequests.TooShort(session.Player, sub, request.Tail.Length);
            else
                Game.World.TeleportRequests.Handle(session.Player, sub, new Vector3(request.X, request.Y, request.Z), null,
                    request.HasMover ? request.Mover : 0);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Admin slash commands of the retail client (unlocked by SendSelf's admin-player flag): /goto 0x42E, /goto waypoint
        // 0x430, /target 0x4B5, /hideme 0x458, /runspeed 0x4D8, /servertime & /zonetime 0x429, /clienttime 0x42A, /prop
        // 0x4EA / 0x4ED, /vehicle 0x49C, /setmodel 0x4F0, /ammo 0x499, /weaponset 0x4EE, /placedeffect 0x4EF, free-fly hide
        // 0x4F1, /friend forceadd | remove 0x4CF / 0x4D0, /profile 0x3EC, the /item subs and grief admin, the admin monitor
        // requests and the PathFindVisualize tool's path query. Each runs through Game.Operations.AdminCommands.Run, which
        // gates it again server-side (Game.Operations.Admin.IsAdmin; trace/0695/admin-commands-695.md) before the command
        // or the failure path of a short body.

        /// <summary>GotoRequest (Command 0x1E sub 0x42E, <see cref="CommandGotoRequest"/>, /goto).</summary>
        [ZoneMessageHandler]
        public static void GotoRequest(WorldSession session, CommandGotoRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.GotoRequest, request, () => Game.Operations.AdminCommands.Goto(session.Player, request.Guid, request.Name));

        /// <summary>GotoWapointRequest (Command 0x1E sub 0x430, <see cref="CommandGotoWapointRequest"/>, /goto waypoint).</summary>
        [ZoneMessageHandler]
        public static void GotoWapointRequest(WorldSession session, CommandGotoWapointRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.GotoWapointRequest, request,
                () => Game.Operations.AdminCommands.GotoWaypoint(session.Player, request.Guid, request.Name));

        /// <summary>VerifyAdminTarget (Command 0x1E sub 0x4B5, <see cref="CommandVerifyAdminTargetRequest"/>, /target).</summary>
        [ZoneMessageHandler]
        public static void VerifyAdminTargetRequest(WorldSession session, CommandVerifyAdminTargetRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.VerifyAdminTarget, request,
                () => Game.Operations.AdminCommands.VerifyTarget(session.Player, request.Guid, request.Name));

        /// <summary>HideMe (Command 0x1E sub 0x458, <see cref="CommandHideMe"/>, /hideme; an empty body is "off").</summary>
        [ZoneMessageHandler]
        public static void HideMe(WorldSession session, CommandHideMe request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.HideMe, request, () => Game.Operations.AdminCommands.HideMe(session.Player, request.HasHide && request.Hide != 0));

        /// <summary>RunSpeed (Command 0x1E sub 0x4D8, <see cref="CommandRunSpeed"/>, /runspeed).</summary>
        [ZoneMessageHandler]
        public static void RunSpeed(WorldSession session, CommandRunSpeed request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.RunSpeed, request, () => Game.Operations.AdminCommands.Runspeed(session.Player, request.Speed));

        /// <summary>GameTime (Command 0x1E sub 0x429, <see cref="CommandGameTime"/>, /servertime and /zonetime).</summary>
        [ZoneMessageHandler]
        public static void GameTime(WorldSession session, CommandGameTime request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.GameTime, request, () => Game.Operations.AdminCommands.GameTime(session.Player, request.Pause,
                request.Sync, request.Hour, request.Minute, request.Second, request.Warp, request.Source));

        /// <summary>ClientTime (Command 0x1E sub 0x42A, <see cref="CommandClientTimeRequest"/>, /clienttime; echoed).</summary>
        [ZoneMessageHandler]
        public static void ClientTimeRequest(WorldSession session, CommandClientTimeRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.ClientTime, request,
                () => Game.Operations.AdminCommands.ClientTime(session.Player, request.Mode, request.A, request.B, request.C));

        /// <summary>
        /// SpawnProp (Command 0x1E sub 0x4EA, <see cref="CommandSpawnProp"/>, /prop): the props before a cut-off one are placed,
        /// then the command fails, as the old read prop by prop did.
        /// </summary>
        [ZoneMessageHandler]
        public static void SpawnProp(WorldSession session, CommandSpawnProp request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.SpawnProp, request,
                () => Game.Operations.AdminCommands.SpawnProp(session.Player, request.Count, request.Props, request.PropsTruncated));

        /// <summary>DeleteAllProps (Command 0x1E sub 0x4ED, <see cref="CommandDeleteAllProps"/>): refused.</summary>
        [ZoneMessageHandler]
        public static void DeleteAllProps(WorldSession session, CommandDeleteAllProps request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.DeleteAllProps, request, () => Game.Operations.AdminCommands.DeleteAllProps(session.Player));

        /// <summary>SpawnVehicle (Command 0x1E sub 0x49C, <see cref="CommandSpawnVehicle"/>, /vehicle).</summary>
        [ZoneMessageHandler]
        public static void SpawnVehicle(WorldSession session, CommandSpawnVehicle request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.SpawnVehicle, request, () => Game.Operations.AdminCommands.SpawnVehicle(session.Player,
                request.VehicleId, request.Faction, new Vector3(request.X, request.Y, request.Z), request.Yaw, request.Unknown,
                request.HasAutoMount && request.AutoMount != 0));

        /// <summary>SetModel (Command 0x1E sub 0x4F0, <see cref="CommandSetModel"/>, /setmodel).</summary>
        [ZoneMessageHandler]
        public static void SetModel(WorldSession session, CommandSetModel request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.SetModel, request, () => Game.Operations.AdminCommands.SetModel(session.Player, request.Target, request.ModelId));

        /// <summary>AddAmmo (Command 0x1E sub 0x499, <see cref="CommandAddAmmo"/>, /ammo).</summary>
        [ZoneMessageHandler]
        public static void AddAmmo(WorldSession session, CommandAddAmmo request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.AddAmmo, request, () => Game.Operations.AdminCommands.AddAmmo(session.Player, request.Name,
                request.Target, request.Count, request.AmmoSlot, request.EquipmentSlot));

        /// <summary>WeaponSet (Command 0x1E sub 0x4EE, <see cref="CommandWeaponSet"/>, /weaponset).</summary>
        [ZoneMessageHandler]
        public static void WeaponSet(WorldSession session, CommandWeaponSet request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.WeaponSet, request,
                () => Game.Operations.AdminCommands.WeaponSet(session.Player, request.Target, request.Command, request.Arguments));

        /// <summary>PlacedEffect (Command 0x1E sub 0x4EF, <see cref="CommandPlacedEffect"/>, /placedeffect).</summary>
        [ZoneMessageHandler]
        public static void PlacedEffect(WorldSession session, CommandPlacedEffect request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.PlacedEffect, request,
                () => Game.Operations.AdminCommands.PlacedEffect(session.Player, request.Target, request.Command, request.Arguments));

        /// <summary>FreeFlyHide (Command 0x1E sub 0x4F1, <see cref="CommandFreeFlyHide"/>; an empty body is "off").</summary>
        [ZoneMessageHandler]
        public static void FreeFlyHide(WorldSession session, CommandFreeFlyHide request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.FreeFlyHide, request,
                () => Game.Operations.AdminCommands.FreeFlyHide(session.Player, request.HasHide && request.Hide != 0));

        /// <summary>
        /// ForceAddFriendRequest (Command 0x1E sub 0x4CF, <see cref="CommandForceAddFriendRequest"/>, /friend forceadd): a short
        /// body is answered by the friends code ("could not be read").
        /// </summary>
        [ZoneMessageHandler]
        public static void ForceAddFriendRequest(WorldSession session, CommandForceAddFriendRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.ForceAddFriendRequest, request,
                () => Game.Operations.AdminCommands.ForceAddFriend(session.Player, request), shortBodyFails: false);

        /// <summary>ForceRemoveFriendRequest (Command 0x1E sub 0x4D0, <see cref="CommandForceRemoveFriendRequest"/>, /friend remove).</summary>
        [ZoneMessageHandler]
        public static void ForceRemoveFriendRequest(WorldSession session, CommandForceRemoveFriendRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.ForceRemoveFriendRequest, request,
                () => Game.Operations.AdminCommands.ForceRemoveFriend(session.Player, request), shortBodyFails: false);

        /// <summary>ProfileBase (Command 0x1E sub 0x3EC, <see cref="CommandProfileBase"/>, /profile).</summary>
        [ZoneMessageHandler]
        public static void ProfileBase(WorldSession session, CommandProfileBase request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.ProfileBase, request, () => Game.Operations.AdminCommands.Profile(session.Player, request.ProfileSub,
                request.ProfileId, request.Value, request.Target, request.Source));

        /// <summary>AddItem (Command 0x1E sub 0x3EA, <see cref="CommandAddItem"/>, /item add).</summary>
        [ZoneMessageHandler]
        public static void AddItem(WorldSession session, CommandAddItem request)
            => Game.Operations.AdminCommands.Run(session.Player, 0x3EA, request,
                () => Game.Operations.AdminCommands.AddItem(session.Player, request.Item, request.Tint, request.Count, request.Target));

        /// <summary>DeleteItem (Command 0x1E sub 0x3EB, <see cref="CommandDeleteItem"/>, /item delete and undelete).</summary>
        [ZoneMessageHandler]
        public static void DeleteItem(WorldSession session, CommandDeleteItem request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.DeleteItem, request,
                () => Game.Operations.AdminCommands.DeleteItem(session.Player, request.ItemGuid, request.Target, request.Undelete != 0));

        /// <summary>DeleteItemById (Command 0x1E sub 0x433, <see cref="CommandDeleteItemById"/>).</summary>
        [ZoneMessageHandler]
        public static void DeleteItemById(WorldSession session, CommandDeleteItemById request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.DeleteItemById, request,
                () => Game.Operations.AdminCommands.DeleteItemById(session.Player, request.Item, request.Count, request.Target));

        /// <summary>GetItemList (Command 0x1E sub 0x434, <see cref="CommandGetItemList"/>, /item list).</summary>
        [ZoneMessageHandler]
        public static void GetItemList(WorldSession session, CommandGetItemList request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.GetItemList, request, () => Game.Operations.AdminCommands.ItemList(session.Player, request.Target));

        /// <summary>GetItemInfo (Command 0x1E sub 0x48A, <see cref="CommandGetItemInfo"/>, /item check).</summary>
        [ZoneMessageHandler]
        public static void GetItemInfo(WorldSession session, CommandGetItemInfo request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.GetItemInfo, request,
                () => Game.Operations.AdminCommands.ItemInfo(session.Player, request.Target, request.Item));

        /// <summary>RandomItem (Command 0x1E sub 0x4F3, <see cref="CommandRandomItem"/>, /item random).</summary>
        [ZoneMessageHandler]
        public static void RandomItem(WorldSession session, CommandRandomItem request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.Random_0x4F3, request,
                () => Game.Operations.AdminCommands.RandomItem(session.Player, request.Item, request.Catalyst, request.Count));

        /// <summary>VaultItemById (Command 0x1E sub 0x4F2, <see cref="CommandVaultItemById"/>, /item vault and unvault).</summary>
        [ZoneMessageHandler]
        public static void VaultItemById(WorldSession session, CommandVaultItemById request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.VaultItemById, request,
                () => Game.Operations.AdminCommands.VaultById(session.Player, request.Item, request.Target, request.Into != 0));

        /// <summary>CollectionItemById (Command 0x1E sub 0x4F4, <see cref="CommandCollectionItemById"/>, /item collect and uncollect).</summary>
        [ZoneMessageHandler]
        public static void CollectionItemById(WorldSession session, CommandCollectionItemById request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.CollectionItemById, request,
                () => Game.Operations.AdminCommands.CollectionById(session.Player, request.Item, request.Target, request.Into != 0));

        /// <summary>VaultCollectionItemById (Command 0x1E sub 0x4FA, <see cref="CommandVaultCollectionItemById"/>).</summary>
        [ZoneMessageHandler]
        public static void VaultCollectionItemById(WorldSession session, CommandVaultCollectionItemById request)
            => Game.Operations.AdminCommands.Run(session.Player, 0x4FA, request,
                () => Game.Operations.AdminCommands.VaultCollectionById(session.Player, request.Item, request.Target, request.Into != 0));

        /// <summary>OverflowItemById (Command 0x1E sub 0x4FF, <see cref="CommandOverflowItemById"/>, /item overflow and unoverflow).</summary>
        [ZoneMessageHandler]
        public static void OverflowItemById(WorldSession session, CommandOverflowItemById request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.OverflowItemById, request,
                () => Game.Operations.AdminCommands.OverflowById(session.Player, request.Item, request.Target, request.Into != 0));

        /// <summary>BuybackItemById (Command 0x1E sub 0x500, <see cref="CommandBuybackItemById"/>, /item buyback and unbuyback).</summary>
        [ZoneMessageHandler]
        public static void BuybackItemById(WorldSession session, CommandBuybackItemById request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.BuybackItemById, request,
                () => Game.Operations.AdminCommands.BuybackById(session.Player, request.Item, request.Target, request.Into != 0));

        /// <summary>GriefBase (Command 0x1E sub 0x4DA, <see cref="CommandGriefBase"/>, grief admin).</summary>
        [ZoneMessageHandler]
        public static void GriefBase(WorldSession session, CommandGriefBase request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.GriefBase, request, () => Game.Operations.AdminCommands.GriefAdmin(session.Player, request.Type, request.Value));

        /// <summary>DebugPathQueryRequest (Command 0x1E sub 0x4A7, <see cref="CommandDebugPathQueryRequest"/>, the PathFindVisualize tool).</summary>
        [ZoneMessageHandler]
        public static void DebugPathQueryRequest(WorldSession session, CommandDebugPathQueryRequest request)
            => Game.Operations.AdminCommands.PathQuery(session.Player, request);

        /// <summary>PathingDataMonitorUpdateRequest (Command 0x1E sub 0x4A9, <see cref="CommandPathingDataMonitorUpdateRequest"/>): logged.</summary>
        [ZoneMessageHandler]
        public static void PathingDataMonitorUpdateRequest(WorldSession session, CommandPathingDataMonitorUpdateRequest request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.PathingDataMonitorUpdateRequest, request,
                () => Game.Operations.AdminCommands.PathingDataMonitor(session.Player, request.Source));

        /// <summary>ZonePlayerCount (Command 0x1E sub 0x4CC, <see cref="CommandZonePlayerCount"/>): logged.</summary>
        [ZoneMessageHandler]
        public static void ZonePlayerCount(WorldSession session, CommandZonePlayerCount request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.ZonePlayerCount, request, () => Game.Operations.AdminCommands.ZonePlayerCount(session.Player, request.Source));

        /// <summary>StorybricksRequestDiagnostics (Command 0x1E sub 0x4FC, <see cref="CommandStorybricksRequestDiagnostics"/>): logged.</summary>
        [ZoneMessageHandler]
        public static void StorybricksRequestDiagnostics(WorldSession session, CommandStorybricksRequestDiagnostics request)
            => Game.Operations.AdminCommands.Run(session.Player, CommandSub.StorybricksRequestDiagnostics, request,
                () => Game.Operations.AdminCommands.StorybricksDiagnostics(session.Player, request.Target, request.Flag, request.Source));

        /// <summary>
        /// Every Command sub without a model of its own: counted as unanswered, with a debug line and the body, as the
        /// legacy switch's default did.
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            Network.OpcodeStats.Unanswered("Command", message.Sub);
            log.Debug($"Unhandled command 0x{message.Sub:X2}: {BitConverter.ToString(message.Body.ToArray())}");
        }
    }
}
