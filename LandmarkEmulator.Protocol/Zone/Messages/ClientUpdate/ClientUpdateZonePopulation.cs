// ClientUpdate 0x29 sub 0x1F (S→C): four u32 the client reads at zone-in (rewrite Phase 4 lane L12; a legacy-form model on
// the ClientUpdateZonePopulation opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientUpdate ZonePopulation (S→C, 0x29 sub 0x1F): exactly four u32 (reader FUN_142c49410, 0.589 the same; leftover
    /// bytes make the client drop the packet) [P]. Layout <c>{u32 × 4}</c>. The old model wrote a count + byte list +
    /// three u32, which only matched while the list was empty (trace/0695/audit-wire-d.md). Meanings unknown (OPEN-LEADS);
    /// all 0 from the server. Sent by Game/Sessions/ZoneIn at the first ClientIsReady.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.ZonePopulation, Direction.ToClient)]
    public sealed class ClientUpdateZonePopulation : ZoneMessage
    {
        /// <summary>[?] the four u32; a shorter array writes 0 for the missing ones, a longer one only its first four.</summary>
        public uint[] Values { get; set; } = new uint[4];

        public override void Read(GamePacketReader reader)
        {
            Values = new uint[4];
            for (int i = 0; i < 4; i++)
                Values[i] = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            for (int i = 0; i < 4; i++)
                writer.WriteU32(i < Values.Length ? Values[i] : 0u);
        }
    }
}
