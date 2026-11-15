// Props.Edit.cs: part of the partial class Props (main file: Props.cs).
//
// Changing a placed prop's look and state: tints from the build tray (and the dev tint), switching lights and effects
// on or off, and the owner's own name for a prop.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        public static uint TintIdOf(string alias) => alias != null && tintIdByAlias.Value.TryGetValue(alias, out uint id) ? id : 0;

        /// <summary>
        /// The build tray's tint tab: PropBase 0x16 <see cref="PropSetTintRequest"/> (the props and the tint alias hash;
        /// 0 or unknown = clear). Tints the player's own props, saves them and shows everyone on the landscape
        /// (PlayerUpdate 0x7A SetPropTint {u64 guid, string alias}, handler → FUN_142e26580, the same call the client
        /// makes for its own preview).
        /// </summary>
        public static void SetTint(Player session, IReadOnlyList<ulong> guids, uint hash)
        {
            string alias = tintByHash.Value.TryGetValue(hash, out string a) ? a : "";
            foreach (ulong guid in guids)
            {
                PlacedProp prop = Find(guid);
                if (prop == null || prop.OwnerGuid != session.PlayerGuid || prop.Spawn.TintAlias == alias)
                    continue;
                // Creatures placed on build sites can't be tinted any more (1 Apr 2016, P4354).
                if (IsSpawner(prop.PropId))
                    continue;
                prop.Spawn.TintAlias = alias;
                if (prop.Placed)
                    Persist(prop);
                if (alias.Length > 0)
                    Achievements.PropTinted(session, prop.PropId, alias);
                ViewersOf(prop).SendToAll(new PlayerUpdateSetPropTint { Guid = guid, TintAlias = alias });
            }
        }

        /// <summary>
        /// PropBase 0x1A SetPropEnable {u64 guid, bool}: switches a light or effect prop on or off for everyone in the
        /// landscape (UpdatePropInteractionState, a few dozen bytes per viewer) and remembers it.
        /// </summary>
        public static void SetEnabled(Player session, ulong guid, bool enabled)
        {
            PlacedProp prop = Editable(session, guid);
            if (prop == null || prop.Disabled == !enabled)
                return;
            prop.Disabled = !enabled;
            Persist(prop);
            if (PropEffects.HasEffect(prop.PropId))
                foreach (Player other in ViewersOf(prop))
                    PropEffects.Send(other, prop.PropId, guid, enabled);
            // The client's own copy of the flag too (PlayerUpdateSetEnabled 0x26/0x73), so a pad / flinger switched off
            // stops firing at once.
            ViewersOf(prop).SendToAll(new PlayerUpdateSetEnabled { Entity = guid, Enabled = enabled });
            log.Info($"{session.CharacterName} switched prop 0x{guid:X} {(enabled ? "on" : "off")}.");
        }

        /// <summary>
        /// PropBase 0x19 SetPropName {string (up to 128), u64 guid} (client writer FUN_1435fca20; 0.589 the same) [P]: the
        /// owner names a prop whose PropDefs row allows it. Read guid-first until 2026-10-17 (audit-wire-b.md #2).
        /// The name travels in the prop's PropData and in PlayerUpdate 0x7C, which floats it over the prop for everyone
        /// (the Prop HUD indicator shows the entity's name; Props.MenuName.cs).
        /// </summary>
        public static void SetName(Player session, ulong guid, string name)
        {
            PlacedProp prop = Editable(session, guid);
            if (prop == null || prop.OwnerGuid != session.PlayerGuid)
                return;
            if (GameTables.PropDefs.GetEntry(prop.PropId) is { AllowUserRename: false })
                return;
            name = (name ?? "").Trim();
            if (name.Length > 128)
                name = name[..128];
            prop.CustomName = name;
            Persist(prop);
            PlayerUpdateUpdatePropName update = PropNameUpdate(prop);
            ViewersOf(prop).SendToAll(update);
            log.Info($"{session.CharacterName} named prop 0x{guid:X} \"{name}\".");
        }

        /// <summary>Dev "proptint &lt;guid&gt; [alias]": sets (or clears) a placed prop's tint for everyone.</summary>
        public static void DevSetTint(ulong guid, string alias)
        {
            PlacedProp prop = Find(guid);
            if (prop == null)
                return;
            prop.Spawn.TintAlias = alias ?? "";
            if (prop.Placed)
                Persist(prop);
            ViewersOf(prop).SendToAll(new PlayerUpdateSetPropTint { Guid = guid, TintAlias = prop.Spawn.TintAlias });
        }
    }
}
