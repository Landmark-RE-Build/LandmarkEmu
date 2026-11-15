// Namespaces every file of this project sees (the same rule as the other projects: docs/refactor-plan.md).
// The whole project uses ONE namespace, LandmarkEmulator.Definitions (folders such as Sources/, Json/ and
// ClientTables/ sort the files, they are not namespaces), so a consumer needs one using and parallel work never edits
// a GlobalUsings.cs. The LandmarkEmulator namespaces: the wire records of the definitions sent to the client
// (Protocol/Zone/Records/Definitions/), the zone opcodes and sub constants of their packets, and the packet reader /
// writer and LZ4 block they are read and written with.
global using System;
global using System.Collections;
global using System.Collections.Generic;
global using System.Globalization;
global using System.IO;
global using System.Linq;
global using System.Reflection;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;

global using LandmarkEmulator.Database.World;
global using LandmarkEmulator.Database.World.Model;
global using LandmarkEmulator.Protocol.Zone;
global using LandmarkEmulator.Protocol.Zone.Records;
global using LandmarkEmulator.Shared.Network;
