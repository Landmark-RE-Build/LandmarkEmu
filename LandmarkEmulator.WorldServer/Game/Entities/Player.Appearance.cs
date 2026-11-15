// Player.Appearance.cs: part of the partial class Player (main file: Player.cs).
//
// How the player looks to clients: visible equipment and its slot packets, the lightweight and full PC packets, body
// and appearance changes, the model info, the temporary appearance model, and the calculated stats. Moved whole from
// WorldSession.Appearance.cs in rewrite step P3a (docs/refactor-plan.md "The Player entity").

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// The Models.txt id this player is shown as instead of their own body, 0 for none (an admin's /setmodel,
        /// <see cref="Game.Characters.TemporaryAppearance"/>). Kept for this session only: a relog brings the normal look back. Sent
        /// to clients that meet the player later in LightweightToFullPc (<see cref="BuildLightweightToFullPc"/>).
        /// </summary>
        public uint TemporaryAppearanceModel { get; set; }

        // Set by BuildSendToSelfPacket (Player.SelfPacket.cs).
        private uint modelId;
        private uint profileId;

        /// <summary>
        /// What this character visibly wields or wears from its equipped items, keyed by equipment slot id. Only
        /// items with a model of their own count (tools, weapons); others are shown through the character model.
        /// </summary>
        public Dictionary<uint, CharacterItemModel> VisibleEquipment()
        {
            var visible = new Dictionary<uint, CharacterItemModel>();
            foreach (CharacterItemModel item in Inventory.Items.Where(i => i.Container == Game.Inventory.Inventory.EquippedContainer))
            {
                var definition = Game.Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId);
                if (definition != null && definition.EquipSlotId != 0 && !string.IsNullOrEmpty(definition.ModelFile))
                    visible[definition.EquipSlotId] = item;
            }
            return visible;
        }

        public EquipmentSetCharacterEquipmentSlot BuildEquipmentSlot(uint equipSlotId, CharacterItemModel item) => new()
        {
            ProfileId = profileId,
            CharacterGuid = PlayerGuid,
            EquipSlotId = equipSlotId,
            ItemGuid = item.Id,
            ModelName = Game.Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId).ModelFile,
            // The item's colours: the same attachment layout as the character select payload, whose third string
            // (semantic tint alias) colours the outfit there. Left empty, armour showed in its untinted base colours.
            TintAlias = Game.Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId).TintAlias ?? "",
            CompositeEffect = Game.Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId).AmbientEffect
        };

        /// <summary>
        /// The off hand's attachment for a main-hand item with a second model (a sword-and-shield item's shield, a bow's
        /// quiver, the left gun / dagger of a pair), or null for any other item (OPEN-LEADS L192 (i), L95).
        /// <para>
        /// Why the server sends it [P, 0.695]: the item definition carries the second model (record tail +0x80 / +0xb0,
        /// <see cref="Game.Inventory.ItemDefinitionManager.ItemDefinition.SecondaryModelFile"/>), and the client's own
        /// item-to-actor builders attach it in the slot named by SecondaryWeaponSlotName ("Off Hand" = 11) whenever the
        /// item is in the PrimaryWeaponSlotName slot (FUN_142ebde20 / FUN_142cb1f60, the check FUN_143b7a520, the slot
        /// FUN_143b7a4a0) - but those run only for the client's previews. In the world, EquipmentSetCharacterEquipmentSlot
        /// (handler FUN_142e42da0) attaches only the one model in the packet (FUN_142ebd620, one record per slot, keyed by
        /// the slot +0x188) and never looks at the item's definition, for the player and for others alike. So a shield or
        /// a second gun shows in the world only when the server sends that model in slot 11 as well; before, every
        /// sword-and-shield and dual weapon showed one hand only [I strong: no other packet carries a second model].
        /// </para>
        /// The item guid stays 0: for the player's own character FUN_142ea49e0 would otherwise move the item record into
        /// slot 11 of the client's equipment model (it looks the guid up and re-slots it); an unknown guid does nothing.
        /// </summary>
        public EquipmentSetCharacterEquipmentSlot BuildSecondarySlot(CharacterItemModel item)
        {
            var definition = Game.Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId);
            if (definition == null || definition.EquipSlotId != Game.Inventory.Inventory.MainHandSlot
                || string.IsNullOrEmpty(definition.SecondaryModelFile))
                return null;
            return new EquipmentSetCharacterEquipmentSlot
            {
                ProfileId = profileId,
                CharacterGuid = PlayerGuid,
                EquipSlotId = Game.Inventory.Inventory.OffHandSlot,
                ItemGuid = 0,
                ModelName = definition.SecondaryModelFile,
                TintAlias = definition.SecondaryTintAlias ?? ""
            };
        }

        /// <summary>
        /// Every slot packet that draws this character's visible equipment (<see cref="VisibleEquipment"/>), with the
        /// main-hand item's off-hand model after it (<see cref="BuildSecondarySlot"/>): for a viewer meeting the player and
        /// for the player's own zone-in.
        /// </summary>
        public List<EquipmentSetCharacterEquipmentSlot> EquipmentSlotPackets()
        {
            var packets = new List<EquipmentSetCharacterEquipmentSlot>();
            foreach ((uint slot, CharacterItemModel item) in VisibleEquipment())
            {
                packets.Add(BuildEquipmentSlot(slot, item));
                if (slot == Game.Inventory.Inventory.MainHandSlot && BuildSecondarySlot(item) is { } secondary)
                    packets.Add(secondary);
            }
            return packets;
        }

        /// <summary>
        /// The off hand follows the main hand: between two <see cref="VisibleEquipment"/> snapshots, the new main-hand item's
        /// second model (<see cref="BuildSecondarySlot"/>), or the off hand emptied when the old item had one and the new
        /// one (or none) has not — the client keeps a slot's model until told (FUN_142ebd620); null = nothing to send.
        /// </summary>
        public IWritable OffHandChange(Dictionary<uint, CharacterItemModel> before, Dictionary<uint, CharacterItemModel> after)
        {
            uint main = Game.Inventory.Inventory.MainHandSlot;
            before.TryGetValue(main, out CharacterItemModel oldMain);
            after.TryGetValue(main, out CharacterItemModel newMain);
            if (oldMain?.Id == newMain?.Id)
                return null;
            if (newMain != null && BuildSecondarySlot(newMain) is { } secondary)
                return secondary;
            if (oldMain != null && BuildSecondarySlot(oldMain) != null)
                return new EquipmentUnsetCharacterEquipmentSlot { ProfileId = profileId, CharacterGuid = PlayerGuid,
                    EquipSlotId = Game.Inventory.Inventory.OffHandSlot };
            return null;
        }

        /// <summary>
        /// Tells this client and everyone else in the world what changed in this character's visible equipment
        /// since <paramref name="before"/> (from <see cref="VisibleEquipment"/>). Only changed slots are sent; a main-hand
        /// change also sets or empties the off hand (<see cref="BuildSecondarySlot"/>).
        /// </summary>
        public void SendEquipmentChanges(Dictionary<uint, CharacterItemModel> before)
        {
            // A weapon change gives the attack buttons the new weapon's names, times and costs.
            Game.Combat.WeaponCombat.CheckWeapon(this);
            Dictionary<uint, CharacterItemModel> after = VisibleEquipment();
            // "Close build mode [Tab] and equip your weapon" (Cry Havoc!): a weapon newly in hand.
            if (Game.Combat.Abilities.HeldWeapon(this) != null)
                Game.Progression.Achievements.Progress(this, Game.Progression.Achievements.EquipWeapon);
            var messages = new List<IWritable>();
            foreach ((uint slot, CharacterItemModel item) in after)
                if (!before.TryGetValue(slot, out CharacterItemModel old) || old.Id != item.Id)
                {
                    messages.Add(BuildEquipmentSlot(slot, item));
                    Game.Progression.FirstTimeEvents.Equipped(this, item.ItemDefinitionId);
                }
            foreach (uint slot in before.Keys.Where(s => !after.ContainsKey(s)))
                messages.Add(new EquipmentUnsetCharacterEquipmentSlot { ProfileId = profileId, CharacterGuid = PlayerGuid, EquipSlotId = slot });
            if (OffHandChange(before, after) is IWritable offHand)
                messages.Add(offHand);

            if (messages.Count == 0)
                return;
            // Tool stats (harvesting area = the mining ring, harvest damage, tier) follow the held tool.
            SendCalculatedStats();
            foreach (Player session in EquipmentAudience(Game.Sessions.PlayerManager.Snapshot()))
                foreach (IWritable message in messages)
                    session.EnqueueMessage(message);
        }

        /// <summary>
        /// Who gets this character's equipment changes: the player and the players on the same landscape — every one of
        /// them has the character as an entity (PlayerManager.Introduce shows each player to the whole landscape, with
        /// its equipment), and the client's slot handler (0.695 FUN_142e42da0) only finds the character among its own
        /// entities (FUN_142cd1cb0). Until 2026-10-18 the change went to every player in the world, on every landscape,
        /// whose clients have no such entity and dropped it; a player who comes onto this landscape later gets the
        /// current equipment with the introduction.
        /// </summary>
        internal IEnumerable<Player> EquipmentAudience(IEnumerable<Player> players)
            => players.Where(p => p != this && p.ZoneId == ZoneId).Append(this);

        /// <summary>
        /// The packet that shows this player to other clients, at their latest known position.
        /// </summary>
        public PlayerUpdateAddLightweightPc BuildAddLightweightPc()
        {
            Vector3 position = lastPosition ?? new Vector3(currentCharacter.PositionX, currentCharacter.PositionY, currentCharacter.PositionZ);
            Quaternion rotation = lastRotation ?? new Quaternion(currentCharacter.RotationX, currentCharacter.RotationY,
                currentCharacter.RotationZ, currentCharacter.RotationW);
            if (rotation == default)
                rotation = Quaternion.Identity;

            var message = new PlayerUpdateAddLightweightPc
            {
                Guid = PlayerGuid,
                TransientId = TransientId,
                ModelId = modelId,
                // The character's current profile (entity +0x1474), as its own client got in SendSelfToClient.
                ProfileId = profileId,
                Position = new Vector4(position + WorldFrame.RemoteOffset, 1f),
                Rotation = new Vector4(rotation.X, rotation.Y, rotation.Z, rotation.W),
                // Other clients keep each player's membership on the entity (TASKS 3.12, Game.Progression.Membership).
                IsMember = Game.Progression.Membership.IsMember(this)
            };
            message.Identity.FirstName = currentCharacter.Name;
            return message;
        }

        /// <summary>The character's race (CharCustomizationSlotCost RACE_ID: 1 humen, 5 large humen).</summary>
        public uint Race => currentCharacter?.Race ?? 1;

        /// <summary>The character's gender (1 male, 2 female).</summary>
        public uint GenderId => currentCharacter?.Gender ?? 1;

        /// <summary>
        /// Changes the character's size (race) and gender (the 0.695 Crimson Parlor): saves race, gender and the profile
        /// that goes with them (character creation takes it from the same preset), and the model other clients are sent
        /// (the profile's male / female base actor). The caller re-introduces the player.
        /// </summary>
        public void SetBody(uint race, uint gender, uint profileId)
        {
            ulong characterId = currentCharacter.Id;
            currentCharacter.Race = (byte)race;
            currentCharacter.Gender = (byte)gender;
            currentCharacter.ProfileTypeId = profileId;
            modelInfo.Race = race;
            modelInfo.Gender = gender;
            if (GameTableManager.Instance.ProfileDefinitions.GetEntry(profileId) is ProfileDefinitionEntry profile)
                modelId = gender == (uint)Shared.Game.Entity.Static.Gender.Female ? profile.FemaleModelId : profile.MaleModelId;
            Db.Characters.SaveFields(new CharacterModel { Id = characterId }, model =>
            {
                model.Race = (byte)race;
                model.Gender = (byte)gender;
                model.ProfileTypeId = profileId;
            }, nameof(CharacterModel.Race), nameof(CharacterModel.Gender), nameof(CharacterModel.ProfileTypeId));
        }

        /// <summary>The character's appearance: customisations (slot → option, tint) and skin tint.</summary>
        public (IReadOnlyDictionary<uint, (uint Option, uint Tint)> Slots, uint SkinTint) Appearance
            => (currentCharacter.Customisation.ToDictionary(c => c.Slot, c => (c.Option, c.Tint)), currentCharacter.SkinTint);

        /// <summary>
        /// Replaces the character's appearance (the barbershop): saves the customisation rows and skin tint, and updates
        /// what other clients get as this player's full data (they are re-introduced by the caller).
        /// </summary>
        public void SetAppearance(IEnumerable<(uint Slot, uint Option, uint Tint)> slots, uint skinTint)
        {
            var list = slots.ToList();
            ulong characterId = currentCharacter.Id;
            currentCharacter.SkinTint = skinTint;
            currentCharacter.Customisation.Clear();
            foreach (var (slot, option, tint) in list)
                currentCharacter.Customisation.Add(new CharacterCustomisationModel { Id = characterId, Slot = slot, Option = option, Tint = tint });
            modelInfo.SkinId = skinTint;
            modelInfo.Customisations.Clear();
            foreach (var (slot, option, tint) in list)
                modelInfo.Customisations.Add((slot, option, tint));
            Db.Characters.Save(c =>
            {
                c.CharacterCustomisation.RemoveRange(c.CharacterCustomisation.Where(x => x.Id == characterId));
                foreach (var (slot, option, tint) in list)
                    c.Add(new CharacterCustomisationModel { Id = characterId, Slot = slot, Option = option, Tint = tint });
                var model = new CharacterModel { Id = characterId };
                c.Character.Attach(model);
                model.SkinTint = skinTint;
                c.MarkModified(model, nameof(model.SkinTint));
            });
        }

        /// <summary>The character's look as the client's customization data (slots, skin, race, gender).</summary>
        public Shared.Network.Message.Model.Shared.CharacterModelInfo ModelInfo => modelInfo;
        private byte[] lastFullMovement;

        /// <summary>
        /// The reply to another client's request for this player's full data.
        /// </summary>
        public PlayerUpdateLightweightToFullPc BuildLightweightToFullPc()
        {
            var message = new PlayerUpdateLightweightToFullPc
            {
                Guid = PlayerGuid,
                TransientId = TransientId,
                ModelId = modelId,
                Model = modelInfo,
                Movement = lastFullMovement ?? PlayerUpdateLightweightToFullPc.EmptyMovement,
                ChatBubble = ChatBubble,
                // The client applies both unconditionally when the character turns full, over the PlayerTitle / AFK
                // packets the introduction sent (PlayerManager.Introduce), so they must be the player's current ones.
                Title = Game.Progression.Titles.ShownTitle(this),
                Afk = Game.Sessions.Afk.IsAway(this),
                // An admin's /setmodel look, which the client applies from this field once the actor exists.
                TemporaryAppearance = TemporaryAppearanceModel,
                GuildTag = Game.Social.GuildTags.TagOf(PlayerGuid)
            };
            // Without temporary buffs: no calculated stat is SEND_TO_OTHERS, so an observer gets no update when a buff ends
            // and a buffed snapshot (Bottled Moonlight's light radius → the character's self-light, FUN_142e5d990 →
            // FUN_142ec5a40) would stay on that observer (OPEN-LEADS L196 OL-3, Abilities.CalculatedStatsForOthers).
            message.Stats.AddRange(Game.Combat.Abilities.CalculatedStatsForOthers(this));
            // The movement acceleration times live copied to other players (once, with the character; L162).
            message.CharacterStats.AddRange(Game.Combat.CharacterStats.Records(Game.Combat.CharacterStats.ForOthers()));
            return message;
        }

        /// <summary>
        /// Sends the player's calculated stats. The client drops them unless its player entity already exists, so this
        /// must wait until the client reports it is ready.
        /// </summary>
        public void SendCalculatedStats()
        {
            var stats = new ClientUpdateUpdateCalculatedStats { Guid = PlayerGuid };
            stats.Stats.AddRange(Game.Combat.Abilities.CalculatedStats(this));
            EnqueueMessage(stats);
        }
    }
}
