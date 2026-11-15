// Namespaces every file of this project sees (refactor 2026-10-29: docs/refactor-plan.md).
global using System;
global using System.Buffers.Binary;
global using System.Collections;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Diagnostics;
global using System.Globalization;
global using System.IO;
global using System.Linq;
global using System.Net;
global using System.Net.Sockets;
global using System.Numerics;
global using System.Reflection;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.RegularExpressions;
global using System.Threading;
global using System.Threading.Tasks;

global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.Configuration;

global using Xunit;

global using LandmarkEmulator.Database.Character;
global using LandmarkEmulator.Database.Character.Model;
global using LandmarkEmulator.Database.Configuration;
global using LandmarkEmulator.Database.Social;
global using LandmarkEmulator.Database.Social.Model;
global using LandmarkEmulator.Database.World;
global using LandmarkEmulator.Database.World.Model;
global using LandmarkEmulator.Definitions;
global using LandmarkEmulator.EnvServer.Terrain;
global using LandmarkEmulator.Gateway.Network.Message;
global using LandmarkEmulator.Internal;
global using LandmarkEmulator.Internal.Social;
global using LandmarkEmulator.PatchPacks;
global using LandmarkEmulator.Protocol;
global using LandmarkEmulator.Protocol.IO;
global using LandmarkEmulator.Protocol.Movement;
global using LandmarkEmulator.Protocol.Zone;
global using LandmarkEmulator.Protocol.Zone.Messages;
global using LandmarkEmulator.Protocol.Zone.Records;
global using LandmarkEmulator.Shared.Configuration;
global using LandmarkEmulator.Shared.GameTable;
global using LandmarkEmulator.Shared.GameTable.Model;
global using LandmarkEmulator.Shared.Network;
global using LandmarkEmulator.Shared.Network.Message;
global using LandmarkEmulator.SocialServer;
global using LandmarkEmulator.Tests.Support;
global using LandmarkEmulator.WorldServer;
global using LandmarkEmulator.WorldServer.Game;
global using LandmarkEmulator.WorldServer.Game.Characters;
global using LandmarkEmulator.WorldServer.Game.ClientUi;
global using LandmarkEmulator.WorldServer.Game.Combat;
global using LandmarkEmulator.WorldServer.Game.Construction;
global using LandmarkEmulator.WorldServer.Game.Content;
global using LandmarkEmulator.WorldServer.Game.Economy;
global using LandmarkEmulator.WorldServer.Game.Entities;
global using LandmarkEmulator.WorldServer.Game.Fixtures;
global using LandmarkEmulator.WorldServer.Game.Games;
global using LandmarkEmulator.WorldServer.Game.Inventory;
global using LandmarkEmulator.WorldServer.Game.Items;
global using LandmarkEmulator.WorldServer.Game.Npc;
global using LandmarkEmulator.WorldServer.Game.Operations;
global using LandmarkEmulator.WorldServer.Game.Production;
global using LandmarkEmulator.WorldServer.Game.Progression;
global using LandmarkEmulator.WorldServer.Game.Sessions;
global using LandmarkEmulator.WorldServer.Game.Sites;
global using LandmarkEmulator.WorldServer.Game.Social;
global using LandmarkEmulator.WorldServer.Game.Terrain;
global using LandmarkEmulator.WorldServer.Game.World;
global using LandmarkEmulator.WorldServer.Game.WorldChannel;
global using LandmarkEmulator.WorldServer.Network;
global using LandmarkEmulator.WorldServer.Network.Handlers;
global using LandmarkEmulator.WorldServer.Network.Message;

// The game's time source (Shared/GameClock.cs), which the deterministic tests replace (Support/ManualClock.cs).
global using GameClock = LandmarkEmulator.Shared.GameClock;
// The game's random numbers (Shared/GameRandom.cs), which the deterministic tests seed (Support/SeededRandom.cs).
global using GameRandom = LandmarkEmulator.Shared.GameRandom;
// The tests' own client-packet builder (Support/ZoneWire.cs); the protocol project's ZoneWire (whole packets of models) is
// named LandmarkEmulator.Protocol.Zone.ZoneWire where a test needs it.
global using ZoneWire = LandmarkEmulator.Tests.Support.ZoneWire;
