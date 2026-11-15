// Claims.Upkeep.cs: part of the partial class Claims (main file: Claims.cs).
//
// Site Management's upkeep side: the management and upkeep data the window shows, paying upkeep, site slots and the
// slot expansion item, and expiring sites (the upkeep run out, or the dev lapse).

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>
        /// ClaimManagmentData (sub 8, reader FUN_142d00990): u64 UpkeepSecondsLeftAtRate, then the player's sites as
        /// ClientClaimManagmentItem {bool IsGroup, u64 id, string Name, bool HasOverridingSettings, u64 ParentGroup,
        /// string CategoryName, u32 world, u32 zone} (FUN_142d02180).
        /// </summary>
        private static void SendManagementData(Player session)
        {
            List<ClaimModel> mine = OwnedBy(session.PlayerGuid);
            session.Send(new ClaimsClaimManagmentData
            {
                UpkeepSecondsLeft = (ulong)TimeSpan.FromDays(SiteUpkeep.DaysOf(session.PlayerGuid)).TotalSeconds,
                Sites = mine.Select(claim => new ClaimsManagementItem
                {
                    Id = claim.Id,
                    Name = claim.Name ?? "",
                    // The site's world and landscape: the window adds "(landscape name)" when they differ from the
                    // player's own ("(Zone 0)" with zeros).
                    World = Landscapes.WorldOf(claim.ZoneId),
                    Zone = claim.ZoneId,
                }).ToList(),
            });
        }

        /// <summary>
        /// UpkeepManagmentData (sub 10, reader FUN_142d014e0, shown by FUN_142d1b1a0): u64 expiry (Unix seconds),
        /// u32 RootClaimsOwned, AttachedClaimsOwned, PlayerMaxRootClaims, PlayerMaxAttachedClaims,
        /// MaxRootClaimsAllowed, MaxAttachedClaimsAllowed, u32 warning (1 → GameEvents:OnUpkeepWarning), MaxDaysUpkeep,
        /// then three u32 kept by the client (+0x48, +0x40, +0x44).
        /// The player is in the world, so their timer is full: <see cref="SiteUpkeep.DaysOf"/> from now. The Site Management
        /// window shows MaxDaysUpkeep as the days left, "Your Max Possible Build Sites" (PlayerMaxRootClaims) and "Build
        /// Site Unlocks Available" (MaxRootClaimsAllowed minus that), with a Buy button for "Site Expansion" products.
        /// </summary>
        /// <summary>
        /// Point-of-Need upkeep (Lua Claims.PayUpkeepPoN(days, flag) from ClaimPoN.lua → InGamePurchase 0x47
        /// PointOfNeedRequest type 1 {u32 1, u8 flag, u32 days, u64, u64}). Upkeep is free here and never runs out while
        /// the owner plays, so it is simply confirmed and the timer re-sent.
        /// </summary>
        public static void PayUpkeep(Player session, uint days)
        {
            Chat.System(session, $"Upkeep paid for {days} day(s): free on this server.");
            SendUpkeepData(session);
            log.Info($"{session.CharacterName} paid upkeep for {days} day(s) (free).");
        }

        /// <summary>
        /// A player's build site slots: one, plus one per Build Site Expansion used, up to <see cref="MaxRootClaimsAllowed"/>
        /// ("increase by one the number of Build Sites it is possible for you to place, up to a maximum of eight", 571247).
        /// </summary>
        public static uint SlotsOf(ulong characterId)
            => (uint)Math.Min(MaxRootClaimsAllowed, MaxClaimsPerOwner + Unlocks.ValuesOfAnyone(characterId, Unlocks.SiteExpansions).Count);

        /// <summary>
        /// Using a Build Site Expansion: one more slot, then the Site Management rows are sent again. At eight slots the
        /// use is refused with the client's 571174 "You already have the maximum number of Build Site Expansions!"
        /// (<see cref="ItemUses.Refuse"/>: InventoryPacketShowActivationFailure 0x2D / 0x1E, handler FUN_142f202e0 case
        /// 0x1E, an "Activation Failure" box) and the item is kept.
        /// </summary>
        public static bool UseExpansion(Player session)
        {
            uint slots = SlotsOf(session.PlayerGuid);
            if (slots >= MaxRootClaimsAllowed)
            {
                ItemUses.Refuse(session, ItemUses.MaxSiteExpansionsText);
                return false;
            }
            if (!session.TakeItem(Inventory.ServerItemIds.BuildSiteExpansion, 1))
                return false;
            Unlocks.Add(session, Unlocks.SiteExpansions, slots + 1);
            SendSiteRows(session);
            Chat.System(session, $"You can now place {slots + 1} Build Sites.");
            log.Info($"{session.CharacterName} used a Build Site Expansion: {slots + 1} slots.");
            return true;
        }

        public static void SendUpkeepData(Player player)
        {
            Player session = player;
            int owned;
            lock (sync)
                owned = claims.Count(c => c.OwnerGuid == session.PlayerGuid);
            uint days = SiteUpkeep.DaysOf(session.PlayerGuid);
            session.Send(new ClaimsUpkeepManagmentData
            {
                Expiry = (ulong)GameClock.UtcNowOffset.AddDays(days).ToUnixTimeSeconds(),
                RootClaimsOwned = (uint)owned,
                PlayerMaxRootClaims = SlotsOf(session.PlayerGuid),   // this player's slots
                MaxRootClaimsAllowed = MaxRootClaimsAllowed,         // the most anyone can have
                MaxDaysUpkeep = days,
            });
        }

        /// <summary>Dev "lapsesite": the player's site lapses now, as if its upkeep ran out (then Build Site Contents).</summary>
        public static void DevLapse(Player session)
        {
            List<ClaimModel> mine = OwnedBy(session.PlayerGuid);
            if (mine.Count == 0)
                return;
            Remove(mine, $"lapsed (dev) for {session.CharacterName}");
            foreach (ClaimModel claim in mine)
                SiteContents.Pack(claim);
            SiteContents.Deliver(session);
        }

        /// <summary>
        /// Expires sites the way <see cref="Update"/> expires lapsed ones: removed (database, every player's view, the
        /// owners' Site Management rows), then each packed (<see cref="SiteContents.Pack"/>: design saved, terrain reverted,
        /// props and resources to the owner's mail) with <paramref name="letter"/> as the letter carrying the Build Site
        /// Contents item (null = the upkeep one). The caller checks that the Environment Server is reachable first.
        /// </summary>
        public static void Expire(List<ClaimModel> sites, string reason, Action<ulong, string> letter = null)
        {
            if (sites.Count == 0)
                return;
            Remove(sites, reason);
            foreach (ClaimModel claim in sites)
                SiteContents.Pack(claim, letter);
        }
    }
}
