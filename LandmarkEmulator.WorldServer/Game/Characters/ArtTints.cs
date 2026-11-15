// ArtTints.cs: the tint definitions the zone sends at the first ClientIsReady (ArtData 0x116), built once from the
// login server's Resources/ArtTints.json.

namespace LandmarkEmulator.WorldServer.Game.Characters
{
    /// <summary>
    /// The tint definitions: ArtData 0x116 TintDefinitionManagerData (wire 16 01, reader FUN_142bae270: eight lists).
    /// Its handler (FUN_142c6ec20 → FUN_143c113c0) REPLACES the client's TintDefinitionManager (DAT_145351d90 (0.589;
    /// 0.695 DAT_145431310)) with the
    /// packet's lists, and every tint the client draws is looked up there by alias hash (FUN_143c10110: key +0x268, type
    /// +0x26c or "ANY"): prop tints (PlayerUpdate 0x7A SetPropTint), item and character default tints. Eight empty lists
    /// therefore left the table empty (0 entries, read in the running client 2026-10-13) and no tint ever showed.
    /// The content is the same ArtData the login server tunnels (AuthServer Resources/ArtTints.json, linked into this
    /// build; the model with every field's client evidence is AuthServer Model/TunnelData/ArtData.cs). The client
    /// reads the lists in this order (reader 0.695 FUN_1430af1e0 / zone FUN_142bae270):
    /// <list type="number">
    /// <item>AliasNames {i32 alias hash, string alias name} (1114) → manager +0x878</item>
    /// <item>AliasIds {i32 ArtTints.txt id, i32 alias hash} (1114) → +0x18e8</item>
    /// <item>OverrideGroups {i32 key = group id, i32 art source actor id, i32 group id, list {i32 tint type, i32 tint id}} → +0x39c8</item>
    /// <item>ActorTintTypes {i64 (model hash &lt;&lt; 32) + shader hash, i32 tint type, i32 model hash, i32 shader hash, i32 actor id} → +0x39f8</item>
    /// <item>SemanticNames, EditTypes: {string} ×2 lists → +0x230 / +0x550</item>
    /// <item>Aliases (the alias table, FUN_142c30030): {i32 key = alias hash, string alias, string slot, list {string
    /// semantic group, i32 group hash, i32 semantic name hash, i32 edit type hash, string param, i32 param hash, f32 ×4},
    /// u32 alias hash +0x268, u32 slot hash +0x26c} → +0x8</item>
    /// <item>PlayerTintOptions {i32 tint type, i32 tint id} → +0x3a28</item>
    /// </list>
    /// About 736 KB raw (compressed per fragment on the wire), sent once per login. The model (rewrite step W3.2) is
    /// <see cref="ArtDataTintDefinitionManagerData"/> in the protocol project, with the field evidence.
    /// </summary>
    public static class ArtTints
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private static readonly Lazy<ZonePacket> packet = new(Build);

        /// <summary>
        /// The packet, built once (<see cref="ArtDataTintDefinitionManagerData"/>, the same model the login tunnel sends):
        /// one set of bytes for every login. Eight empty lists if the file is missing.
        /// </summary>
        public static ZonePacket Packet => packet.Value;

        /// <summary>
        /// Reads Resources/ArtTints.json into the model (its keys are the model's property names, as the login server reads
        /// it, AuthServer AuthAssetManager) and serializes it once. Until rewrite step W3.2 this wrote the lists by hand from
        /// the JSON, in the model's order (LoginModelTests pinned the two as the same bytes).
        /// </summary>
        private static ZonePacket Build()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Resources", "ArtTints.json");
            if (!File.Exists(path))
            {
                log.Warn($"{path} is missing: tints will not show in the client.");
                return ZonePacket.Of(new ArtDataTintDefinitionManagerData());
            }
            var tints = Newtonsoft.Json.JsonConvert.DeserializeObject<ArtDataTintDefinitionManagerData>(File.ReadAllText(path));
            ZonePacket built = ZonePacket.Of(tints);
            log.Info($"Tint definitions: {tints.Aliases.Count} aliases, {built.Data.Length} bytes.");
            return built;
        }
    }
}
