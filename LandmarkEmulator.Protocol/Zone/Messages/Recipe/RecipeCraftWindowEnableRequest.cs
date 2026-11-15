// Recipe 0x42 sub 0x6 (C→S): the station window closed (rewrite Phase 4 lane L5; written by hand in CraftingHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeCraftWindowEnableRequestPacket, Recipe 0x42 sub 6, C→S (built in 0.695 FUN_142f381b0 and one more client function)
    /// [P: 57× in play]. Layout: <c>{u64 station prop, bool enable}</c>, sent with false when the window closes; the server
    /// reads nothing of it (<see cref="Tail"/>) and forgets the open station (Game/Production/Crafting.StationClosed).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.CraftWindowEnableRequest, Direction.ToServer)]
    public sealed class RecipeCraftWindowEnableRequest : ZoneMessage
    {
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
