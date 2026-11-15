// Namespaces every file of this project sees (refactor 2026-10-29: docs/refactor-plan.md).
global using System;
global using System.Collections.Generic;
global using System.Globalization;
global using System.IO;
global using System.Linq;
global using System.Numerics;
global using System.Runtime.CompilerServices;
global using System.Threading.Tasks;

global using Microsoft.Extensions.Configuration;

global using NLog;

global using LandmarkEmulator.Shared.Configuration;

// The game's one time source (Shared/GameClock.cs): every clock reading that can change what a client is sent.
global using GameClock = LandmarkEmulator.Shared.GameClock;
