// Namespaces every file of this project sees (refactor 2026-10-29: docs/refactor-plan.md).
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Text;
global using System.Threading;

global using NLog;
global using Newtonsoft.Json;

global using LandmarkEmulator.AuthServer.Network.Message;
global using LandmarkEmulator.AuthServer.Network.Message.Model;
global using LandmarkEmulator.Gateway.Network.Message;
global using LandmarkEmulator.Protocol.Zone;
global using LandmarkEmulator.Shared.Network;
global using LandmarkEmulator.Shared.Network.Cryptography;
global using LandmarkEmulator.Shared.Network.Message;
global using LandmarkEmulator.Shared.Network.Message.Model;
global using LandmarkEmulator.Shared.Network.Packets;
global using LandmarkEmulator.WorldServer.Network.Message;
