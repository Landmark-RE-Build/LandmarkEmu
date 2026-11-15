namespace LandmarkEmulator.WorldServer.Game.Items
{
    /// <summary>
    /// The Universal Vault Network (wiki "Vault"): vault props placed on build sites ("Can be placed in build sites to gain
    /// access to the universal vault network", text 560111) all open the same private store — the user's own vault
    /// (inventory container 1, size <see cref="ItemUses.VaultSizeOf"/>, 60 to 120 with Vault Pockets). Only the owner can
    /// take from it, whatever the site; the Void Vault (founder vault) works only on the player's own sites.
    /// <para>
    /// Using a vault prop sends Command 0x1E sub 0x50 InteractionVault {u64 vault entity} (CommandInteractionVault; FUN_1433120f0 →
    /// FUN_142e84350: remembers the entity, closes the window when the player walks away (Vault close distance 10 m),
    /// fires GameEvents:OnOpenVaultWindow). Items move bag ↔ vault with TransferItem (container 1) while the window is
    /// open within reach of that vault.
    /// </para>
    /// </summary>
    public static partial class Vaults
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Vault props: 407 Void Vault, 752 Rustic Stone Vault, 780 the stone safe (Theme_Human_Vaults_Safes_SafeStone01),
        /// the kind <c>vault-props</c> (<see cref="Defs.VaultProps"/>, data/definitions/item-uses/vault-props.json; until
        /// step S6 of the rework it was a table here), read once per definition snapshot.
        /// </summary>
        private static HashSet<uint> vaultProps => DefinitionStore.Derived("L5.Vaults.vaultProps",
            () => Defs.VaultProps.InOrder.Select(v => v.PropId).ToHashSet());
        private const uint VoidVault = 407;
        /// <summary>The client closes the window beyond 10 m; a little slack for movement updates.</summary>
        private const float Reach = 13f;

        private static readonly Dictionary<Player, ulong> open = new();
        private static readonly object sync = new();

        public static bool IsVaultProp(uint propId) => vaultProps.Contains(propId);

        public static bool IsVault(ulong guid) => Props.Find(guid) is { } p && vaultProps.Contains(p.PropId);

        /// <summary>A player used a vault prop: their own vault opens.</summary>
        public static void Open(Player session, ulong guid)
        {
            if (Props.Find(guid) is not { } prop)
                return;
            if (prop.PropId == VoidVault && prop.OwnerGuid != session.PlayerGuid)
            {
                Chat.System(session, "A Void Vault can only be used on your own build site.");
                return;
            }
            lock (sync)
                open[session] = guid;
            session.Send(new CommandInteractionVault { Vault = guid });
            log.Info($"{session.CharacterName} opened their vault at 0x{guid:X}.");
        }

        /// <summary>May the player move items into or out of their vault now (a vault opened and within reach)?</summary>
        public static bool CanAccess(Player session)
        {
            ulong guid;
            lock (sync)
                if (!open.TryGetValue(session, out guid))
                    return false;
            if (Props.Find(guid) is not { } prop)
                return false;
            var at = new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            return Vector3.Distance(at, session.Position) <= Reach;
        }

        public static void Forget(Player session)
        {
            lock (sync)
                open.Remove(session);
        }
    }
}
