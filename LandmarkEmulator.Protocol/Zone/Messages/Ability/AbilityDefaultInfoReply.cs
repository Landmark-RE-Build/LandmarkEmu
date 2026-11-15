// Ability 0x27 sub 0x14 (S→C): the answer to DefaultInfoRequest (rewrite Phase 4 lane L9; a hex body in
// Network/Handlers/Combat/AbilityHandler.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AbilityDefaultInfoReply (Abilities 0x27 sub 0x14), S→C, the answer to DefaultInfoRequest 0x13. Layout as the server
    /// sends it: <c>{u32 count}</c>, always 0: an empty list whose element layout is not decoded (the client's reader is
    /// not traced) [?]. Kept as the count alone; a non-zero count is not something the server writes.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.DefaultInfoReply, Direction.ToClient)]
    public sealed class AbilityDefaultInfoReply : ZoneMessage
    {
        /// <summary>The list's count (0: the server sends no default abilities).</summary>
        public uint EntryCount { get; set; }

        public override void Read(GamePacketReader reader) => EntryCount = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(EntryCount);
    }
}
