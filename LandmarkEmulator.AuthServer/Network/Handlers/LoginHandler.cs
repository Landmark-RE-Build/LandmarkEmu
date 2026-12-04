using LandmarkEmulator.AuthServer.Game;
using LandmarkEmulator.AuthServer.Network.Message;
using LandmarkEmulator.AuthServer.Network.Message.Model;
using LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData;
using LandmarkEmulator.AuthServer.Network.Message.Static;
using LandmarkEmulator.AuthServer.Zone;
using LandmarkEmulator.AuthServer.Zone.Static;
using LandmarkEmulator.Database.Auth.Model;
using LandmarkEmulator.Database.Character;
using LandmarkEmulator.Database.Character.Model;
using LandmarkEmulator.Shared.Database;
using LandmarkEmulator.Shared.Game;
using LandmarkEmulator.Shared.Game.Entity.Static;
using LandmarkEmulator.Shared.Game.Events;
using LandmarkEmulator.Shared.GameTable;
using LandmarkEmulator.Shared.Network.Cryptography;
using LandmarkEmulator.Shared.Network.Message;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LandmarkEmulator.AuthServer.Network.Handlers
{
    public static class LoginHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        [AuthMessageHandler(AuthMessageOpcode.LoginRequest, ProtocolVersion.LoginUdp_9)]
        public static void HandleLoginRequest9(AuthSession session, LoginRequest request)
        {
            // prevent packets from being processed until asynchronous account select task is complete
            session.TogglePacketProcessing(false);

            session.EnqueueEvent(new TaskGenericEvent<AccountModel>(DatabaseManager.Instance.AuthDatabase.GetAccountBySessionKeyAsync(request.SessionId),
                account =>
            {
                bool loggedIn = false;
                if (account != null)
                    loggedIn = true;

                session.EnqueueMessage(new LoginReply_9
                {
                    LoggedIn = loggedIn,
                    Status = Convert.ToByte(loggedIn)
                });

                if (account == null)
                {
                    // Unknown session key: answered "not logged in", then closed (no half-open session).
                    session.OnDisconnect();
                    return;
                }
                session.Initialise(account);
                session.TogglePacketProcessing(true);
            }));
        }

        [AuthMessageHandler(AuthMessageOpcode.LoginRequest, ProtocolVersion.LoginUdp_10)]
        public static void HandleLoginRequest(AuthSession session, LoginRequest request)
        {
            // prevent packets from being processed until asynchronous account select task is complete
            session.TogglePacketProcessing(false);

            session.EnqueueEvent(new TaskGenericEvent<AccountModel>(DatabaseManager.Instance.AuthDatabase.GetAccountBySessionKeyAsync(request.SessionId),
                account =>
                {
                    bool loggedIn = false;
                    if (account != null)
                        loggedIn = true;

                    session.EnqueueMessage(new TunnelPacketServerToClient
                    {
                        ServerId = 0,
                        Type = TunnelDataType.ArtData,
                        Data = AuthAssetManager.Instance.ArtData
                    });

                    session.EnqueueMessage(new LoginReply
                    {
                        LoggedIn = loggedIn,
                        Status = Convert.ToByte(loggedIn),
                        // The account's membership (TASKS 3.12) [I: what the 0.695 client does with LoginReply's IsMember
                        // (+0x1c, FUN_143a57cb0 only logs it) is not traced yet; trace/0695/agent-membership.md lead M1].
                        IsMember = account?.MemberTypeAt(DateTime.UtcNow) > 0
                    });

                    if (account == null)
                    {
                        session.OnDisconnect();
                        return;
                    }
                    session.Initialise(account);
                    session.TogglePacketProcessing(true);
                }));
        }

        [AuthMessageHandler(AuthMessageOpcode.ServerListRequest)]
        public static void HandleServerListRequest(AuthSession session, ServerListRequest request)
        {
            var serverListReply = new ServerListReply();

            foreach (var zoneServer in ZoneServerManager.Instance.ZoneServers)
                serverListReply.Servers.Add(zoneServer.Build());

            session.EnqueueMessage(serverListReply);
        }

        /// <summary>The equipped items' container (WorldServer Game.Inventory.Inventory.EquippedContainer).</summary>
        /// <summary>The account's characters and, for those not deleted, their friends lists (CharacterSelectFriends).</summary>
        private static async System.Threading.Tasks.Task<(List<CharacterModel>, IReadOnlyDictionary<ulong, List<CharacterSelectInfoReply.Character.CharacterPayload.Friend>>)>
            LoadCharacterList(ulong accountId)
        {
            List<CharacterModel> characters = await DatabaseManager.Instance.CharacterDatabase.GetCharacters(accountId);
            var friends = await CharacterSelectFriends.ForCharacters(characters.Where(c => c.DeleteTime == null).Select(c => c.Id).ToList());
            return (characters, friends);
        }

        /// <summary>
        /// Worn Char_ clothing plus the create-set weapon the character still owns (bag or equipped), so the select
        /// portrait keeps the create-screen held look after Esc put-away / logout.
        /// </summary>
        private static List<CharacterSelectInfoReply.Character.CharacterPayload.CharacterAttachment> WornAttachments(CharacterModel model)
            => ItemAppearances.BodyFromEquipped(model.Items)
                .Concat(ItemAppearances.CreateWeaponsOwned(model.Items))
                .Select(look => new CharacterSelectInfoReply.Character.CharacterPayload.CharacterAttachment
                {
                    ModelName = look.Model,
                    TintAlias = look.TintAlias,
                    EquipSlot = look.EquipSlot,
                }).ToList();

        [AuthMessageHandler(AuthMessageOpcode.CharacterSelectInfoRequest, ProtocolVersion.LoginUdp_10)]
        public static void HandleCharacterSelectInfoRequest(AuthSession session, CharacterSelectInfoRequest request)
        {
            uint GetModelForGenderFromProfile(uint profileId, Gender gender)
            {
                var profile = GameTableManager.Instance.ProfileDefinitions.GetEntry(profileId);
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

            session.EnqueueEvent(new TaskGenericEvent<(List<CharacterModel>, IReadOnlyDictionary<ulong, List<CharacterSelectInfoReply.Character.CharacterPayload.Friend>>)>(
                LoadCharacterList(session.Account.Id),
                list =>
                {
                    (List<CharacterModel> characters, var friends) = list;
                    session.Characters.Clear();
                    session.Characters.AddRange(characters);

                    CharacterSelectInfoReply characterSelect = new CharacterSelectInfoReply
                    {
                        Status = 1
                    };

                    foreach (CharacterModel model in characters.Where(c => c.DeleteTime == null))
                    {
                        // Build base payload
                        var characterPayload = new CharacterSelectInfoReply.Character.CharacterPayload
                        {
                            Name = model.Name,
                            Race = model.Race,
                            Gender = model.Gender,
                            ProfileId = model.ProfileTypeId,
                            ModelId = GetModelForGenderFromProfile(model.ProfileTypeId, (Gender)model.Gender),
                            // The world the client selects for this character (data source column ServerId, used by
                            // CharacterSelection.lua): its last world while that world is in the list, else 0 (the client
                            // picks the best world).
                            ServerId = ZoneServerManager.Instance.ZoneServers.Any(z => z.Id == model.LastServerId) ? model.LastServerId : 0ul
                        };
                        characterPayload.Model.SkinId = model.SkinTint;
                        characterPayload.Model.Race = model.Race;
                        characterPayload.Model.Gender = model.Gender;

                        // Add customisations
                        foreach (var customisation in model.Customisation)
                        {
                            characterPayload.Model.Customisations.Add(new(customisation.Slot, customisation.Option, customisation.Tint));
                        }

                        // What the character wears: last equipped Char_ clothing (dump items + Cosmetics outfits).
                        characterPayload.CharacterAttachments.AddRange(WornAttachments(model));

                        // Its friends list (CharacterSelectFriends.cs): the client counts each world's online friends.
                        if (friends.TryGetValue(model.Id, out var characterFriends))
                            characterPayload.Friends.AddRange(characterFriends);

                        // Add character to payload
                        characterSelect.Characters.Add(new CharacterSelectInfoReply.Character
                        {
                            Status = 1,
                            CharacterId = model.Id,
                            LastLogin = DateTime.Now.Subtract(model.LastOnline ?? DateTime.Now).TotalDays * -1d,
                            LastServerId = model.LastServerId,
                            CharacterData = characterPayload
                        });
                    }

                    session.EnqueueMessage(characterSelect);
                }));
        }

        [AuthMessageHandler(AuthMessageOpcode.CharacterSelectInfoRequest, ProtocolVersion.LoginUdp_9)]
        public static void HandleCharacterSelectInfoRequest9(AuthSession session, CharacterSelectInfoRequest request)
        {
            uint GetModelId(Gender gender)
            {
                if (gender == Gender.Male)
                    return 23u;

                // Female
                return 21u;
            }

            session.EnqueueEvent(new TaskGenericEvent<(List<CharacterModel>, IReadOnlyDictionary<ulong, List<CharacterSelectInfoReply.Character.CharacterPayload.Friend>>)>(
                LoadCharacterList(session.Account.Id),
                list =>
            {
                (List<CharacterModel> characters, var friends) = list;
                session.Characters.Clear();
                session.Characters.AddRange(characters);

                CharacterSelectInfoReply9 characterSelect = new CharacterSelectInfoReply9
                {
                    Status = 1
                };

                foreach (CharacterModel model in characters.Where(c => c.DeleteTime == null))
                {
                    // Build base payload
                    var characterPayload = new CharacterSelectInfoReply9.Character.CharacterPayload
                    {
                        Name     = model.Name,
                        Gender   = (Gender)model.Gender,
                        Unused20 = 1,
                        ModelId  = GetModelId((Gender)model.Gender),
                        SkinTint = model.SkinTint
                    };

                    // Add customisations
                    foreach (var customisation in model.Customisation)
                        characterPayload.Customizations.Add(new(customisation.Slot, customisation.Option, customisation.Tint));

                    // Same worn clothing as protocol 10 (last equipped inventory), not a random chest.
                    foreach (var look in ItemAppearances.BodyFromEquipped(model.Items))
                        characterPayload.CharacterAttachments.Add(new CharacterSelectInfoReply9.Character.CharacterPayload.CharacterAttachment
                        {
                            ModelName = look.Model,
                            TintAlias = look.TintAlias,
                            EquipSlot = look.EquipSlot,
                        });

                    if (friends.TryGetValue(model.Id, out var characterFriends))
                        characterPayload.Friends.AddRange(characterFriends);

                    // Add character to payload
                    characterSelect.Characters.Add(new CharacterSelectInfoReply9.Character
                    {
                        Status        = 1,
                        CharacterId   = model.Id,
                        LastLogin     = DateTime.Now.Subtract(model.LastOnline ?? DateTime.Now).TotalDays * -1d,
                        LastServerId  = model.LastServerId,
                        CharacterData = characterPayload
                    });
                }

                session.EnqueueMessage(characterSelect);
            }));
        }

        [AuthMessageHandler(AuthMessageOpcode.TunnelPacketClientToServer)]
        public static void HandleTunnelPacketClientToServer(AuthSession session, TunnelPacketClientToServer packet)
        {
            switch (packet.Data)
            {
                case NameValidationRequest nameValidationRequest:
                    // We can just respond with the NameValidationResult because nothing is created at this point.
                    session.EnqueueMessage(new TunnelPacketServerToClient
                    {
                        Type = TunnelDataType.NameValidationReply,
                        Data = new NameValidationReply
                        {
                            Result = AuthUtilities.ValidateName(nameValidationRequest.FirstName),
                            FirstName = nameValidationRequest.FirstName
                        }
                    });
                    break;
                case QueueCancel:
                    // The queue dialog's Cancel (TASKS E.8): leave the login queue.
                    Zone.LoginQueue.Cancel(session);
                    break;
                case LoginInit loginInit:
                    // Answered with the account's sites per world (type 9). The welcome line sent here before (type 7,
                    // Model/TunnelData/LoginMessage) was dropped unread by the client (FUN_1430b2d50 → an empty
                    // function, 0.695 and 0.589), so it is no longer sent.
                    session.EnqueueMessage(new TunnelPacketServerToClient
                    {
                        ServerId = 0,
                        Type = TunnelDataType.ClaimData,
                        Data = new ClaimData()
                    });
                    break;
                default:
                    log.Warn($"Unknown Tunnel Data");
                    break;
            }
        }

        /// <summary>
        /// Returns the zone server a new character should belong to. The 0.589 client sends 0 here, and
        /// a character whose last server isn't in the server list can't be played from character select.
        /// </summary>
        private static ulong GetServerIdForNewCharacter(ulong requestedServerId)
        {
            var servers = ZoneServerManager.Instance.ZoneServers;
            if (servers.Any(s => s.Id == requestedServerId))
                return requestedServerId;

            ZoneServer server = servers.FirstOrDefault(s => (s.Flags & ServerFlags.IsRecommended) != 0) ?? servers.FirstOrDefault();
            return server?.Id ?? requestedServerId;
        }

        [AuthMessageHandler(AuthMessageOpcode.CharacterCreateRequest, ProtocolVersion.LoginUdp_10)]
        public static void HandleCharacterCreateRequest(AuthSession session, CharacterCreateRequest request)
        {
            // TODO: Implement LoginUdp_10 Create
            CharacterCreateResult GetResult()
            {
                if (AuthUtilities.ValidateName(request.Name) != NameValidationResult.Success)
                    return CharacterCreateResult.UnableToCreate;
                // 0.695 character select only shows one slot; a second live row makes Play/Delete hit the wrong id.
                if (session.Characters.Any(c => c.DeleteTime == null))
                    return CharacterCreateResult.UnableToCreate;

                return CharacterCreateResult.Success;
            }

            CharacterCreateResult result = GetResult();
            if (result != CharacterCreateResult.Success)
            {
                session.EnqueueMessage(new CharacterCreateReply
                {
                    Result = result
                });
                return;
            }

            // Create CharacterModel for the DB
            CharacterModel character = new CharacterModel
            {
                Id = AuthAssetManager.Instance.NextCharacterId,
                AccountId = session.Account.Id,
                Name = request.Name,
                Gender = (byte)request.Gender,
                Race = (byte)request.Race,
                ProfileTypeId = request.ProfileTypeId,
                SkinTint = request.SkinTint,
                StartingOutfit = CreateGearSet.Normalize(request.StartingOutfit),
                LastServerId = GetServerIdForNewCharacter(request.ServerId)
            };

            // Add customisations
            foreach (var customisation in request.CustomisationOptions)
                character.Customisation.Add(new CharacterCustomisationModel
                {
                    Slot = customisation.Item1,
                    Option = customisation.Item2,
                    Tint = customisation.Item3
                });

            // Save new Character to DB (asynchronously) and inform the client that it's created and ready to use
            session.EnqueueEvent(new TaskEvent(DatabaseManager.Instance.CharacterDatabase.Save(c =>
            {
                c.Character.Add(character);
            }),
                    () =>
                    {
                        session.Characters.Add(character);
                        session.EnqueueMessage(new CharacterCreateReply
                        {
                            Result = CharacterCreateResult.Success,
                            CharacterId = character.Id
                        });
                    }));
        }

        [AuthMessageHandler(AuthMessageOpcode.CharacterCreateRequest, ProtocolVersion.LoginUdp_9)]
        public static void HandleCharacterCreateRequest9(AuthSession session, CharacterCreateRequest9 request)
        {
            CharacterCreateResult GetResult()
            {
                if (AuthUtilities.ValidateName(request.Name) != NameValidationResult.Success)
                    return CharacterCreateResult.UnableToCreate;
                if (session.Characters.Any(c => c.DeleteTime == null))
                    return CharacterCreateResult.UnableToCreate;

                return CharacterCreateResult.Success;
            }

            CharacterCreateResult result = GetResult();
            if (result != CharacterCreateResult.Success)
            {
                session.EnqueueMessage(new CharacterCreateReply
                {
                    Result = result
                });
                return;
            }

            // Create CharacterModel for the DB
            CharacterModel character = new CharacterModel
            {
                Id            = AuthAssetManager.Instance.NextCharacterId,
                AccountId     = session.Account.Id,
                Name          = request.Name,
                Gender        = (byte)request.Gender,
                Race          = (byte)Race.Human,
                ProfileTypeId = request.ProfileTypeId,
                SkinTint      = request.SkinTint,
                StartingOutfit = CreateGearSet.Western
            };

            // Add customisations
            foreach (var customisation in request.CustomisationOptions)
                character.Customisation.Add(new CharacterCustomisationModel
                {
                    Slot = customisation.Item1,
                    Option = customisation.Item2,
                    Tint = customisation.Item3
                });

            // Save new Character to DB (asynchronously) and inform the client that it's created and ready to use
            session.EnqueueEvent(new TaskEvent(DatabaseManager.Instance.CharacterDatabase.Save(c =>
                {
                    c.Character.Add(character);
                }),
                    () =>
                {
                    session.Characters.Add(character);
                    session.EnqueueMessage(new CharacterCreateReply
                    {
                        Result = CharacterCreateResult.Success,
                        CharacterId = character.Id
                    });
                }));
        }

        [AuthMessageHandler(AuthMessageOpcode.CharacterDeleteRequest)]
        public static void HandleCharacterDeleteRequest(AuthSession session, CharacterDeleteRequest request)
        {
            CharacterModel characterToDelete = session.Characters.FirstOrDefault(c => c.Id == request.CharacterId);
            if (characterToDelete == null)
            {
                session.EnqueueMessage(new CharacterDeleteReply
                {
                    CharacterId = request.CharacterId,
                    Status = 0
                });
                return;
            }

            log.Info($"Account {session.Account?.Id}: delete characterId={characterToDelete.Id} ({characterToDelete.Name}).");
            session.TogglePacketProcessing(false);

            string originalName = characterToDelete.Name;
            DateTime deletedAt = DateTime.UtcNow;

            void Save(CharacterContext context)
            {
                var model = new CharacterModel
                {
                    Id = characterToDelete.Id
                };

                EntityEntry<CharacterModel> entity = context.Attach(model);

                model.DeleteTime = deletedAt;
                entity.Property(e => e.DeleteTime).IsModified = true;

                model.OriginalName = originalName;
                entity.Property(e => e.OriginalName).IsModified = true;

                model.Name = null;
                entity.Property(e => e.Name).IsModified = true;
            }

            session.EnqueueEvent(new TaskEvent(DatabaseManager.Instance.CharacterDatabase.Save(Save),
                () =>
            {
                // Keep session.Characters aligned with the DB so a later create does not see a ghost live row.
                characterToDelete.DeleteTime = deletedAt;
                characterToDelete.OriginalName = originalName;
                characterToDelete.Name = null;

                session.TogglePacketProcessing(true);

                // Send CharacterSelectInfoReply, first, with no characters, otherwise it bugs up.
                session.EnqueueMessage(new CharacterSelectInfoReply
                {
                    Status = 1
                });
                session.EnqueueMessage(new CharacterDeleteReply
                {
                    CharacterId = request.CharacterId,
                    Status = 1
                });
            }));
        }

        [AuthMessageHandler(AuthMessageOpcode.CharacterLoginRequest)]
        public static void HandleCharacterLoginRequest(AuthSession session, CharacterLoginRequest request)
        {
            if (request.GatewayId != 0)
                log.Info($"Character login asks for gateway {request.GatewayId} (locale id {request.LocaleId}); this server has one gateway per world.");
            ZoneServer server = ZoneServerManager.Instance.ZoneServers.SingleOrDefault(x => x.Id == request.ServerId);
            CharacterModel character = session.Characters.SingleOrDefault(x => x.Id == request.CharacterId);
            log.Info($"Account {session.Account?.Id}: Play characterId={request.CharacterId} "
                + $"({character?.Name ?? "not in session list"}), serverId={request.ServerId}.");
            if (server == null || character == null)
            {
                Refuse(session, request, server == null ? CharacterLoginResult.ServerNotFound : CharacterLoginResult.NotAllowed);
                return;
            }

            // The world must be running right now: its row is read fresh at Play (not the list's 3-second view), and
            // a world clears its heartbeat the moment a shutdown starts (WorldServer Game.Shutdown / ServerHeartbeat).
            // Otherwise result 3, which character select shows as "Game Server not found." and stays put - the player
            // never connects to a world that is closing (a client that connects and is dropped quits).
            session.EnqueueEvent(new TaskGenericEvent<ZoneServerModel>(DatabaseManager.Instance.AuthDatabase.GetZoneServerAsync(server.Id),
                row =>
            {
                if (!ZoneServerManager.IsRunning(row))
                {
                    log.Info($"Account {session.Account.Id}: Play refused, world {server.Id} is down or shutting down.");
                    Refuse(session, request, CharacterLoginResult.ServerNotFound);
                    return;
                }

                // A full world: the login waits in the queue (result 8, then tunnel 3 / 4; Zone.LoginQueue, TASKS E.8).
                ZoneServerManager.Refresh(server, row);
                if (LoginQueue.Queue(session, server, character.Id))
                    return;

                string serverTicket = RandomProvider.GetBytes(16u).ToHexString();
                // A client signed in with a relogin key ("R...", issued by a world when it went to character select) is
                // the same running client coming back: its world ticket says so ("R" is not a hex digit), so the world
                // can skip resending the item definitions it still holds. Launcher and direct logins get plain tickets.
                if (session.Account.SessionKey?.StartsWith("R", StringComparison.Ordinal) == true)
                    serverTicket = "R" + serverTicket[1..];
                session.EnqueueEvent(new TaskEvent(DatabaseManager.Instance.AuthDatabase.UpdateServerTicket(session.Account, serverTicket, (uint)server.Id),
                    () =>
                {
                    CharacterLoginReply.ServerInfo serverInfo = new CharacterLoginReply.ServerInfo
                    {
                        ServerAddress = $"{server.Host}:{server.Port}",
                        AccountName   = session.Account.Username,
                        EncryptionKey = Convert.FromBase64String(session.EncryptionKey),
                        CharacterId   = character.Id,
                        CharacterName = character.Name,
                        // The client logs in to the world server with this as the character id (LoginRequest.CharacterId).
                        Guid          = character.Id,
                        ServerTicket  = serverTicket
                    };
                    session.EnqueueMessage(new CharacterLoginReply
                    {
                        CharacterId = request.CharacterId,
                        ServerId    = request.ServerId,
                        Result      = CharacterLoginResult.Success,
                        Server      = serverInfo
                    });
                }));
            }));
        }

        private static void Refuse(AuthSession session, CharacterLoginRequest request, CharacterLoginResult result) =>
            session.EnqueueMessage(new CharacterLoginReply
            {
                CharacterId = request.CharacterId,
                ServerId    = request.ServerId,
                Result      = result
            });
    }
}
