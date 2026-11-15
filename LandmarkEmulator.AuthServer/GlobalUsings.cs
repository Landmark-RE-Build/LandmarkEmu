// Namespaces every file of this project sees (refactor 2026-10-29: docs/refactor-plan.md).
global using System;
global using System.Collections.Generic;
global using System.Collections.Immutable;
global using System.Linq;
global using System.Reflection;
global using System.Threading.Tasks;

global using NLog;

global using LandmarkEmulator.AuthServer.Network;
global using LandmarkEmulator.AuthServer.Network.Message;
global using LandmarkEmulator.AuthServer.Network.Message.Model;
global using LandmarkEmulator.AuthServer.Network.Message.Model.Shared;
global using LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData;
global using LandmarkEmulator.AuthServer.Network.Message.Static;
global using LandmarkEmulator.Database.Auth.Model;
global using LandmarkEmulator.Database.Character.Model;
global using LandmarkEmulator.Database.Configuration;
global using LandmarkEmulator.Shared;
global using LandmarkEmulator.Shared.Configuration;
global using LandmarkEmulator.Shared.Database;
global using LandmarkEmulator.Shared.Game.Entity.Static;
global using LandmarkEmulator.Shared.GameTable;
global using LandmarkEmulator.Shared.Network;
global using LandmarkEmulator.Shared.Network.Message;
