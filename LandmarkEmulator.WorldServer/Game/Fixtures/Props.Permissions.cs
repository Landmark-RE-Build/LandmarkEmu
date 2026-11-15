// Props.Permissions.cs: part of the partial class Props (main file: Props.cs).
//
// Who may use, decorate, edit, move or take a placed prop away (owner, the site's Play Around / Let's Decorate /
// Ultimate Power access), and PropAccess, which opens the move gizmo on a placed prop.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>
        /// May the player use (click) a prop? Outside sites yes; on a site the "Play Around" access (bit 0x01: "can use
        /// props on your Build Site to have fun", ClaimPermissionAccessLevelMappings) — "No Touching" visitors only look.
        /// </summary>
        public static bool MayUse(Player player, ulong guid)
        {
            PlacedProp prop = Find(guid);
            if (prop == null || prop.OwnerGuid == player.PlayerGuid)
                return true;
            var global = TerrainEdits.ToGlobal(new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z));
            return Claims.Allows(player.PlayerGuid, global.X, global.Y, global.Z, Claims.PermissionUse, prop.Zone);
        }

        /// <summary>May the player rearrange props at a local point (the site's "Let's Decorate" access, 0x08)?</summary>
        private static bool MayDecorateAt(Player player, Vector3 local, uint zone)
        {
            var global = TerrainEdits.ToGlobal(local);
            return Claims.Allows(player.PlayerGuid, global.X, global.Y, global.Z, Claims.PermissionDecorate, zone);
        }

        /// <summary>A prop its owner (or a builder on its site) may change.</summary>
        /// <summary>May this player adjust, move or remove a placed prop (theirs, or on a site they may build on)?</summary>
        public static bool CanEdit(Player session, ulong guid) => Editable(session, guid) != null;

        private static PlacedProp Editable(Player session, ulong guid)
        {
            PlacedProp prop = Find(guid);
            if (prop == null || !prop.Placed)
                return null;
            if (prop.OwnerGuid == session.PlayerGuid)
                return prop;
            // Other players' props: whoever has "Let's Decorate" (0x08) on the site — visitors may move props
            // (wiki Build Site Management); full access includes it.
            Vector4 at = prop.Spawn.Position;
            return MayDecorateAt(session, new Vector3(at.X, at.Y, at.Z), prop.Zone) ? prop : null;
        }

        /// <summary>
        /// PickUp (PropBase sub 5: u64 guid, u8) or Delete (sub 7: u64 guid) of a placed prop. Only its owner may;
        /// picking up returns the item it was placed from, deleting doesn't. Answered with PickUpReply (sub 6) or
        /// DeleteReply (sub 8): u64 player, bool success, u32 error (10 = no claim permission), u64 prop guid.
        /// </summary>
        /// <summary>
        /// PropAccess (sub 1 {u64 prop, u64, u32}; FUN_142f15300 / FUN_142f15550): the player picked a placed prop with the
        /// prop tool to move it. The client marks itself waiting (+0x159) and opens the gizmo only when sub 2 answers
        /// (FUN_142f1b980 case 2 → FUN_142f1ab30, which clears the wait): the prop's data when allowed, else a refusal
        /// with the client's code (10 no permission, 13 the site is in Play Mode). Who may: as for picking up, the
        /// prop's owner or anyone with "Let's Decorate" on its site. Without an answer the tool stayed stuck waiting
        /// (seen in play: three PropAccess requests for one prop, no gizmo).
        /// </summary>
        public static void Access(Player player, ulong guid)
        {
            PlacedProp prop = Find(guid);
            uint error = 0;
            if (prop == null || !prop.Placed)
                error = NoClaimPermission;
            else
            {
                Vector3 at = new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
                ulong? site = Claims.ClaimAt(prop.Zone, at);
                if (site is ulong siteId && Claims.IsPlaying(siteId))
                    error = SiteInPlayMode;
                else if (!MayRearrange(player, prop))
                    error = NoClaimPermission;
            }
            if (error == 0)
                lock (sync)
                    editSessions[player.PlayerGuid] = new EditSession
                    {
                        Guid = guid,
                        Start = new Transform(prop.Spawn.Position, prop.Spawn.Rotation, prop.Spawn.Scale)
                    };
            player.Send(error == 0 ? BuildPropData(player.PlayerGuid, prop, newPlacement: false) : PropAccessReply.Refusal(player.PlayerGuid, error));
            log.Info($"{player.CharacterName} asked to edit prop 0x{guid:X}: {(error == 0 ? "ok" : $"refused ({error})")}.");
        }

        /// <summary>
        /// May the player take this prop out of the world (Send to Inventory, Recycle, Delete)? Its owner, or a player with
        /// Ultimate Power (<see cref="Claims.PermissionBuild"/>) on the site it stands on. The client's own texts for the
        /// ranks [P] (ClaimPermissionStringMappings → text): Let's Decorate 576196 / 576943 "When you need a helping hand,
        /// but don't want to give full control. Luminaries with this access can help you decorate by moving props on your
        /// Build Site"; Ultimate Power 576197 / 576944 "can do anything they want on your Build Site. Anything!". What a
        /// non-owner picks up goes to their own bag, as on live (hotfix 22 May 2015, P3596: picking up someone else's
        /// chest that holds a soulbound item now says the owner must take that item out first). Until 2026-10-18 "Let's
        /// Decorate" was enough, so a visitor trusted only to move props could take
        /// every prop on the site into their own bag (bughunt-build B2).
        /// </summary>
        private static bool MayRemove(Player player, PlacedProp prop)
        {
            if (prop.OwnerGuid == player.PlayerGuid)
                return true;
            Vector3 at = new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            if (Claims.ClaimAt(prop.Zone, at) == null)
                return false;
            var global = TerrainEdits.ToGlobal(at);
            return Claims.MayEdit(player.PlayerGuid, global.X, global.Y, global.Z, prop.Zone);
        }

        /// <summary>Whether the prop menu offers this player Send to Inventory / Recycle / Delete (<see cref="MayRemove"/>).</summary>
        public static bool CanRemove(Player player, ulong guid) => Find(guid) is PlacedProp prop && prop.Placed && MayRemove(player, prop);

        /// <summary>May the player move this placed prop: its owner, or "Let's Decorate" on the site it stands on?</summary>
        private static bool MayRearrange(Player player, PlacedProp prop)
        {
            if (prop.OwnerGuid == player.PlayerGuid)
                return true;
            Vector3 at = new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            return Claims.ClaimAt(prop.Zone, at) != null && MayDecorateAt(player, at, prop.Zone);
        }
    }
}
