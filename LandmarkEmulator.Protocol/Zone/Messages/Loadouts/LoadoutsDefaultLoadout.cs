// Loadouts 0xBD sub 1 (S→C): the default loadout the client gets at zone-in (rewrite Phase 4 lane L12; written by hand as
// a captured hex body in Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The loadout data at zone-in, family 0xBD sub 1 (u8), S→C (the client's Loadouts family and its
    /// dispatcher; the client's table names no server-to-client class at sub 1) [P family; layout
    /// not decoded]. A live capture: one loadout named "Default Loadout" with no character-specific values
    /// (docs/unknowns.md, "LoadoutsBase (220 B) correct as captured"). The 219 bytes after the sub are kept whole in
    /// <see cref="Tail"/> until the fields are named (OPEN-LEADS). Sent once by Game/Sessions/ZoneIn at the first
    /// ClientIsReady (<see cref="Live"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Loadouts, LoadoutsSub.Loadout, Direction.ToClient)]
    public sealed class LoadoutsDefaultLoadout : ZoneMessage
    {
        /// <summary>The body after the sub as captured from live.</summary>
        private static readonly byte[] LiveBody = Convert.FromHexString(
            "030000000000000000000000010000002E0000000F00000044656661756C74204C6F61646F7574000000000400000000"
            + "000000000000000000000000000000050000000000000000000000000000000000000000000000100000000000000000"
            + "000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000"
            + "000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000"
            + "000000000000000000000000000000000000000000000000000000");

        /// <summary>[?] the body after the sub (fields not decoded).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The default loadout live sent.</summary>
        public static LoadoutsDefaultLoadout Live() => new() { Tail = (byte[])LiveBody.Clone() };

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
