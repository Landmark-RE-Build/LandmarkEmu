using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace LandmarkEmulator.Shared.Logging
{
    /// <summary>
    /// Opt-in Debug / Trace categories. Info / Warn / Error always print; Debug and diagnostic Trace only when a
    /// category is enabled (default: none). Start from env <c>DEBUG_CATEGORIES</c> / world setting
    /// <c>DebugCategories</c> (comma-separated names, <c>all</c>, or empty), then flip at runtime with
    /// <c>debugcat</c>. New Debug lines must pick a <see cref="DebugCat"/> — do not call <c>log.Debug</c> ungated.
    /// </summary>
    [Flags]
    public enum DebugCat : ulong
    {
        None      = 0,
        Network   = 1UL << 0,
        ClientLog = 1UL << 1,
        Claims    = 1UL << 2,
        Props     = 1UL << 3,
        Trees     = 1UL << 4,
        Terrain   = 1UL << 5,
        Building  = 1UL << 6,
        Inventory = 1UL << 7,
        Social    = 1UL << 8,
        Combat    = 1UL << 9,
        Story     = 1UL << 10,
        Auth      = 1UL << 11,
        Misc      = 1UL << 12,
    }

    public static class DebugCategories
    {
        private static readonly DebugCat AllMask =
            DebugCat.Network | DebugCat.ClientLog | DebugCat.Claims | DebugCat.Props | DebugCat.Trees |
            DebugCat.Terrain | DebugCat.Building | DebugCat.Inventory | DebugCat.Social | DebugCat.Combat |
            DebugCat.Story | DebugCat.Auth | DebugCat.Misc;

        private static readonly DebugCat[] AllCategories =
        {
            DebugCat.Network, DebugCat.ClientLog, DebugCat.Claims, DebugCat.Props, DebugCat.Trees,
            DebugCat.Terrain, DebugCat.Building, DebugCat.Inventory, DebugCat.Social, DebugCat.Combat,
            DebugCat.Story, DebugCat.Auth, DebugCat.Misc,
        };

        // Bitmask of enabled categories; 0 = all off (default).
        private static long _enabled;

        public static bool IsEnabled(DebugCat cat)
            => cat != DebugCat.None && ((ulong)Volatile.Read(ref _enabled) & (ulong)cat) == (ulong)cat;

        public static void Enable(params DebugCat[] cats)
        {
            ulong add = 0;
            foreach (DebugCat cat in cats)
                add |= (ulong)cat;
            if (add == 0)
                return;
            long initial, updated;
            do
            {
                initial = Volatile.Read(ref _enabled);
                updated = (long)((ulong)initial | add);
            } while (Interlocked.CompareExchange(ref _enabled, updated, initial) != initial);
        }

        public static void Disable(params DebugCat[] cats)
        {
            ulong remove = 0;
            foreach (DebugCat cat in cats)
                remove |= (ulong)cat;
            if (remove == 0)
                return;
            long initial, updated;
            do
            {
                initial = Volatile.Read(ref _enabled);
                updated = (long)((ulong)initial & ~remove);
            } while (Interlocked.CompareExchange(ref _enabled, updated, initial) != initial);
        }

        public static void SetOnly(params DebugCat[] cats)
        {
            ulong next = 0;
            foreach (DebugCat cat in cats)
                next |= (ulong)cat;
            Volatile.Write(ref _enabled, (long)next);
        }

        public static void Clear()
            => Volatile.Write(ref _enabled, 0);

        public static void EnableAll()
            => Volatile.Write(ref _enabled, (long)AllMask);

        public static IReadOnlyList<DebugCat> Enabled
        {
            get
            {
                ulong flags = (ulong)Volatile.Read(ref _enabled);
                var list = new List<DebugCat>(AllCategories.Length);
                foreach (DebugCat cat in AllCategories)
                {
                    if ((flags & (ulong)cat) != 0)
                        list.Add(cat);
                }
                return list;
            }
        }

        public static IReadOnlyList<DebugCat> All
            => AllCategories;

        /// <summary>Case-insensitive name or alias (<c>packets</c> → Network, <c>gathering</c> → Trees).</summary>
        public static bool TryParse(string name, out DebugCat cat)
        {
            cat = DebugCat.None;
            if (string.IsNullOrWhiteSpace(name))
                return false;
            switch (name.Trim().ToLowerInvariant())
            {
                case "network":
                case "packets":
                    cat = DebugCat.Network;
                    return true;
                case "clientlog":
                    cat = DebugCat.ClientLog;
                    return true;
                case "claims":
                    cat = DebugCat.Claims;
                    return true;
                case "props":
                    cat = DebugCat.Props;
                    return true;
                case "trees":
                case "gathering":
                    cat = DebugCat.Trees;
                    return true;
                case "terrain":
                    cat = DebugCat.Terrain;
                    return true;
                case "building":
                    cat = DebugCat.Building;
                    return true;
                case "inventory":
                    cat = DebugCat.Inventory;
                    return true;
                case "social":
                    cat = DebugCat.Social;
                    return true;
                case "combat":
                    cat = DebugCat.Combat;
                    return true;
                case "story":
                    cat = DebugCat.Story;
                    return true;
                case "auth":
                    cat = DebugCat.Auth;
                    return true;
                case "misc":
                    cat = DebugCat.Misc;
                    return true;
                default:
                    return false;
            }
        }

        public static string NameOf(DebugCat cat)
            => cat switch
            {
                DebugCat.Network => "network",
                DebugCat.ClientLog => "clientlog",
                DebugCat.Claims => "claims",
                DebugCat.Props => "props",
                DebugCat.Trees => "trees",
                DebugCat.Terrain => "terrain",
                DebugCat.Building => "building",
                DebugCat.Inventory => "inventory",
                DebugCat.Social => "social",
                DebugCat.Combat => "combat",
                DebugCat.Story => "story",
                DebugCat.Auth => "auth",
                DebugCat.Misc => "misc",
                _ => cat.ToString().ToLowerInvariant(),
            };

        public static string FormatEnabled()
        {
            IReadOnlyList<DebugCat> enabled = Enabled;
            if (enabled.Count == 0)
                return "(none)";
            var names = new string[enabled.Count];
            for (int i = 0; i < enabled.Count; i++)
                names[i] = NameOf(enabled[i]);
            return string.Join(", ", names);
        }

        /// <summary>
        /// Parses a startup / settings list: empty = none, <c>all</c> = every category, otherwise comma- or
        /// space-separated names (and aliases). On failure <paramref name="error"/> explains why; state is unchanged.
        /// </summary>
        public static bool TryParseList(string text, out DebugCat[] cats, out bool all, out string error)
        {
            cats = Array.Empty<DebugCat>();
            all = false;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
                return true;
            string trimmed = text.Trim();
            if (trimmed.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                all = true;
                return true;
            }
            var seen = new List<DebugCat>();
            foreach (string part in trimmed.Split(new[] { ',', ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!TryParse(part, out DebugCat cat))
                {
                    error = $"unknown category '{part.Trim()}' (known: {string.Join(", ", All.Select(NameOf))}, or all)";
                    return false;
                }
                if (!seen.Contains(cat))
                    seen.Add(cat);
            }
            cats = seen.ToArray();
            return true;
        }

        /// <summary>Null when <paramref name="text"/> is a valid list (for the settings page Check).</summary>
        public static string CheckList(string text)
            => TryParseList(text, out _, out _, out string error) ? null : error;

        /// <summary>Applies a list: empty clears, <c>all</c> enables every category, otherwise SetOnly. Invalid text leaves state unchanged and returns false.</summary>
        public static bool TryConfigure(string text, out string error)
        {
            if (!TryParseList(text, out DebugCat[] cats, out bool all, out error))
                return false;
            if (all)
                EnableAll();
            else if (cats.Length == 0)
                Clear();
            else
                SetOnly(cats);
            return true;
        }

        /// <summary>
        /// Reads <c>DebugCategories</c> then <c>DEBUG_CATEGORIES</c> from the process environment (Auth / Gateway /
        /// plain env without a world setting). Invalid values are logged and ignored.
        /// </summary>
        public static void ApplyFromEnvironment(ILogger log = null)
        {
            string value = Environment.GetEnvironmentVariable("DebugCategories")
                ?? Environment.GetEnvironmentVariable("DEBUG_CATEGORIES");
            if (value == null)
                return;
            if (!TryConfigure(value, out string error))
            {
                (log ?? LogManager.GetLogger(typeof(DebugCategories).FullName))
                    .Warn($"DEBUG_CATEGORIES / DebugCategories ignored: {error}");
                return;
            }
            (log ?? LogManager.GetLogger(typeof(DebugCategories).FullName))
                .Info($"Debug categories from environment: {FormatEnabled()}.");
        }

        /// <summary>Logs at Debug only when <paramref name="cat"/> is enabled; does not invoke <paramref name="message"/> otherwise.</summary>
        public static void Debug(ILogger log, DebugCat cat, Func<string> message)
        {
            if (!IsEnabled(cat))
                return;
            log.Debug(message());
        }

        /// <summary>Logs at Trace only when <paramref name="cat"/> is enabled; does not invoke <paramref name="message"/> otherwise.</summary>
        public static void Trace(ILogger log, DebugCat cat, Func<string> message)
        {
            if (!IsEnabled(cat))
                return;
            log.Trace(message());
        }
    }
}
