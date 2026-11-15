// Player.SelfPacket.cs: part of the partial class Player (main file: Player.cs).
//
// SendSelfToClient: building the player's own big login / re-zone packet. Moved whole from WorldSession.SelfPacket.cs
// in rewrite step P3f (docs/refactor-plan.md "The Player entity"); sent as the new-form model since step W3.2.

using LandmarkEmulator.Protocol.IO;

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// Builds SendSelfToClient and queues it; with <paramref name="send"/> false only sets what it fixes for the
        /// session (player guid, model, profile) — a re-attached client still has its SendSelf.
        /// </summary>
        public void BuildSendToSelfPacket(bool send = true)
        {
            uint GetModelForGenderFromProfile(ProfileDefinitionEntry profile, Gender gender)
            {
                switch (gender)
                {
                    case Gender.Male:
                        return profile.MaleModelId;
                    case Gender.Female:
                        return profile.FemaleModelId;
                    default:
                        return 252u;
                }
            }

            var Character = this.Character;
            if (Character == null)
            {
                // TODO: Force Disconnect, not just drop the session.
                OnDisconnect();
                return;
            }

            var ProfileData = GameTableManager.Instance.ProfileDefinitions.GetEntry(Character.ProfileTypeId);

            var message = new SendSelfToClient();
            message.Bio = Character.Bio ?? "";
            // The client's admin-player flag (0.695 player +0x7b0d8; trace/architecture/admin-monitor.md "Admin player"):
            // unlocks its admin slash commands (/goto, /hideme, /runspeed, /gametime, /prop...), the Demo input action and
            // the admin options of the voxel paste and world map, and stops it sending HexPermissions (0x1E / 0x34).
            message.IsAdminMaybe = Game.Operations.Admin.IsAdmin(this);
            // Membership type (player +0xfc: 0 none, 1 trial, 2 member; Lua Ui.IsMember / IsTrialMember), the account's
            // (Game/Progression/Membership, TASKS 3.12). The nag-screen flag stays off: nothing on this server nags.
            message.MembershipStatus = Game.Progression.Membership.SendSelfType(this);
            // Unique per player so other clients can tell characters apart.
            message.Guid = Character.Id;
            message.CharacterId = Character.Id;
            message.TransientId = TransientId;
            // Clock and /played statistics: the client shows creation date, login count and played time (its
            // CharacterInfo lines) and keeps the server clock to convert server timestamps.
            message.ServerTime = (ulong)GameClock.UtcNowOffset.ToUnixTimeSeconds();
            // createTime is the database's current_timestamp(), i.e. the server's local time.
            message.CreationDate = (ulong)GameClock.FromLocalTime(DateTime.SpecifyKind(Character.CreateTime, DateTimeKind.Local)).ToUnixTimeSeconds();
            message.LoginCount = Character.LoginCount + 1;   // this login: counted when the player enters the world (MarkOnline)
            message.PlayedMinutes = Character.PlayedMinutes;
            message.Coin = Inventory.CountOf(Game.Inventory.Inventory.CurrencyItem);
            message.Titles = Game.Progression.Titles.SelfData(Character.Id);
            message.InventoryFilters = Game.Items.InventoryFilters.SelfData(InventoryFilters);
            // First-time help pages: the client's manager on (unless the player turned it off) and the ones already seen.
            message.SendFirstTimeEvents = Game.Progression.FirstTimeEvents.Enabled(Character.Id);
            message.FirstTimeEventsSeen = Game.Progression.FirstTimeEvents.Seen(Character.Id);
            // Grief points / damage points / level (player +0x76920; Game/Combat/Grief): the client's lock checks read the level.
            message.Grief = Game.Combat.Grief.SelfData(this);
            // The seed of the client's per-cast hash (L189): this session's own, like live's non-zero value.
            message.CastKeySeed = CastKeySeed;
            if (Character.PositionX != 0f || Character.PositionY != 0f || Character.PositionZ != 0f)
            {
                // Never log in inside a tree that grew where the character was saved.
                Vector3 saved = new(Character.PositionX, Character.PositionY, Character.PositionZ);
                Vector3 clear = Game.Production.Gathering.ClearOfTrees(saved, Character.ZoneId);
                if (clear != saved)
                {
                    log.Info($"{Character.Name} logs in inside a tree; moved {Vector3.Distance(saved, clear):0.0} m.");
                    (Character.PositionX, Character.PositionY, Character.PositionZ) = (clear.X, clear.Y, clear.Z);
                }
                message.Position = new Vector4(Character.PositionX, Character.PositionY, Character.PositionZ, 1f);
            }
            if (Character.RotationX != 0f || Character.RotationY != 0f || Character.RotationZ != 0f || Character.RotationW != 0f)
                message.Rotation = new Vector4(Character.RotationX, Character.RotationY, Character.RotationZ, Character.RotationW);
            message.AccountName = Account.Username;
            message.GenderMaybe = (Gender)Character.Gender;

            message.SpeechSetId = Character.Race;
            message.ModelId = GetModelForGenderFromProfile(ProfileData, (Gender)Character.Gender);
            modelId = message.ModelId;
            //message.FacialAnimReceiver = true;
            // Client +0x287: claim permission checks always pass (FUN_142d15900).
            message.BypassClaimPermissions = WorldConfig.Current.FreeBuild;
            FreeBuildAtLogin = message.BypassClaimPermissions;

            message.Model = new Shared.Network.Message.Model.Shared.CharacterModelInfo
            {
                SkinId = Character.SkinTint,
                Race   = Character.Race,
                Gender = Character.Gender
            };
            foreach (var customisation in Character.Customisation)
                message.Model.Customisations.Add((customisation.Slot, customisation.Option, customisation.Tint));
            modelInfo = message.Model;
            message.Identity.FirstName = Character.Name;
            
            // The profile record as live sent it for profile 46 (SendSelfToClient.Profile; live 2.8 / 1.4 / 2.75 / 1 / 0.4 /
            // 15 and 3 / 3 / 3): until 2026-10-18 the floats went out in the table's column order (line of sight in the
            // crouch-camera slot +0x74, which the client reads, capsule radius in the line-of-sight slot, crouch height in
            // the capsule slot) and CHAR_SIZE / ARMOR / FEET one slot late (+0x9c / +0xa0 / +0x88), so the footstep and
            // foley sounds used char size 1 and feet = the armor value. NoJump / NoStrafe are the record's bits 0x08 / 0x04,
            // which act as those columns do (FUN_143325480, FUN_143010260); the columns are 0 for every player profile.
            message.Profiles.Add(new SendSelfToClient.Profile
            {
                ProfileId = ProfileData.Id,
                NameId = new Shared.Game.LandmarkText(ProfileData.NameId),
                ProfileType = ProfileData.ProfileType,
                FactionId = (byte)ProfileData.FactionId,
                NoJump = ProfileData.NoJump,
                NoStrafe = ProfileData.NoStrafe,
                StandCameraHeight = ProfileData.StandCameraHeight,
                CrouchCameraHeight = ProfileData.CrouchCameraHeight,
                LineOfSightHeight = ProfileData.LineOfSightHeight,
                UiModelCameraId = ProfileData.UiModelCameraId,
                CapsuleRadius = ProfileData.CapsuleRadius,
                Mass = ProfileData.Mass,
                CharSize = ProfileData.CharSize,
                Feet = ProfileData.Feet,
                Armor = ProfileData.Armor,
            });
            message.CurrentProfile = ProfileData.Id;
            profileId = ProfileData.Id;
            message.ClassProgressions.Add((ProfileData.Id, ProfileData.Id, 0));
            // LastPlayedProfileByType stays empty, as live sent it (SendSelfToClient.LastPlayedProfileByType).
            message.Loadouts[0].Record.ProfileId = ProfileData.Id;


            foreach (CharacterItemModel item in Inventory.Items)
                message.Inventory.Items.Add(Game.Inventory.Inventory.ToPacket(item));
            // The capture declares the currency container with room for nothing; Lumens go there.
            if (message.Inventory.Containers.Count > Game.Inventory.Inventory.CurrencyContainer)
                message.Inventory.Containers[(int)Game.Inventory.Inventory.CurrencyContainer] = (1, false);
            // Bag and vault sizes, raised by storage expansions.
            message.Inventory.Containers[(int)Game.Inventory.Inventory.BagContainer] = (Inventory.BagSize, false);
            message.Inventory.Containers[(int)Game.Items.ItemUses.VaultContainer] = (Game.Items.ItemUses.VaultSizeOf(Character.Id), false);

            message.Hotbars.AddRange(BuildHotbars());
            message.KnownPropIds.AddRange(Game.Items.Unlocks.Values(Character.Id, Game.Items.Unlocks.PropTaught));
            // Crimson Parlor knowledge (0.695 reader FUN_142c19bd0 → ClientKnownCharCustomizationManager at player
            // +0x7ae28): unlocked CharacterCreateOptions ids into set A (+0x7ae30), ArtTint ids into set B (+0x7ae48).
            // Without them the 0.695 Parlor hides every non-default option / tint (trace/0695/leads-L39.md, Game/Items/Unlockers.cs).
            message.CustomizationKnowledge.AddRange(Game.Items.Unlockers.KnownOptions(Character.Id));
            message.CustomizationKnowledge4.AddRange(Game.Items.Unlockers.KnownTints(Character.Id));
            // Known recipes: every default-learned one plus those learned from recipe items. Records go out for those
            // and for recipes of recipe items in the bag, so learning one this session shows it straight away.
            foreach (var recipe in GameTables.Recipes.Entries)
                if (recipe.DefaultLearned || LearnedRecipes.Contains(recipe.Id))
                    message.Recipes.KnownRecipeIds.Add(recipe.Id);
            // Lumen Station unlocks the character already owns: the client leaves them out of the station's list.
            HiddenRecipes = Game.Production.RecipeBook.HiddenUnlocks(this);
            // Bandwidth (audit-bandwidth-2026-10-18 R1): the full record (~124 B) of an owned unlock is never listed or
            // started by the client, so it is left out; its id stays in the known list (KnownRecipeIds) and the hidden list
            // (4 B each), which still guard the client's own start paths. Known ids without a record are normal (the
            // log shows 1,364 known vs 1,302 records) [P]. Up to ~72 KB per login for a player owning all 581 unlocks.
            // Owned unlocks never become unowned in play (taught props stay, expansions only grow), so no 0x20 unhide
            // should need the record mid-session; RecipeBook.RefreshHidden logs it if one ever does.
            message.Recipes.RecipeList.AddRange(Game.Production.CraftingStations.BuildRecipeRecords(
                Game.Production.RecipeBook.RecordsFor(this, message.Recipes.KnownRecipeIds).Where(r => !HiddenRecipes.Contains(r)).ToList()));
            RecipeRecordsWithheld = new HashSet<uint>(HiddenRecipes);
            message.Recipes.HiddenRecipeIds.AddRange(HiddenRecipes.OrderBy(r => r));
            log.Info($"SendSelf recipes: {message.Recipes.KnownRecipeIds.Count} known, {message.Recipes.HiddenRecipeIds.Count} hidden, {message.Recipes.RecipeList.Count} records, {message.Recipes.WrittenLength()} bytes.");

            if (send)
                Send(message);

            PlayerGuid = message.Guid;
        }
    }
}
