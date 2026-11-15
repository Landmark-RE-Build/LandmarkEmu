// Namespaces every file of this project sees (refactor 2026-10-29: docs/refactor-plan.md).
global using System;
global using System.Buffers.Binary;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Diagnostics;
global using System.IO;
global using System.Linq;
global using System.Net;
global using System.Reflection;
global using System.Security.Cryptography;
global using System.Text;
global using System.Threading;
global using System.Threading.Tasks;

global using Microsoft.Extensions.Configuration;

global using NLog;

global using LandmarkEmulator.Shared.Configuration;
global using LandmarkEmulator.Shared.Network;
global using LandmarkEmulator.Shared.Network.Cryptography;
global using LandmarkEmulator.Shared.Network.Message;
global using LandmarkEmulator.Shared.Network.Message.Model;
