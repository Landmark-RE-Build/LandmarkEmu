// Command 0x1E sub 0x12 (C→S): take a player off the friends list (rewrite Phase 5, lane L13; the world's
// Game/Social/Friends.cs and the social service's FriendService read it through Internal/Social/FriendRemoveRequest).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketRemoveFriendRequest, Command 0x1E sub 0x12, C→S [P]. Layout: <c>{NameBlock name, u64 guid, tail}</c>:
    /// the name from the friends window / "/friend remove" (Ui.RemoveFriend), the guid from the player right-click menu
    /// (Ui.RemoveFriendByGuid). The name block is read strictly (a body without one is dropped, as both readers dropped
    /// it); the guid only when 8 bytes are left, else it is 0 and <see cref="GuidTruncated"/> is set. <see cref="Tail"/>:
    /// bytes the server never read. How the name parts are joined is Internal/Social/FriendRemoveRequest.Of. 0.695: the
    /// packet (ctor FUN_1435d5a50) is {identity +0x20, u64 guid +0xD0}; its sender FUN_1435d4aa0 writes the identity
    /// (FUN_142ddc260) and then the u64 (FUN_142c02460). Ui.RemoveFriend (FUN_1435c7bd0) puts the typed name in the first
    /// string (normalised by FUN_143b87120) and never sets the guid, so it is not to be trusted; Ui.RemoveFriendByGuid
    /// (FUN_1435c8110; RadialMenuButtons row 16) sends an empty identity and the guid. So the name decides when there is
    /// one, the guid when the name is empty.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.RemoveFriendRequest, Direction.ToServer)]
    public sealed class CommandRemoveFriendRequest : ZoneMessage
    {
        public NameBlock Name { get; set; } = new();
        public ulong Guid { get; set; }
        /// <summary>Fewer than 8 bytes followed the name: no guid was read (0), the bytes are in <see cref="Tail"/>.</summary>
        public bool GuidTruncated { get; private set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadRecord<NameBlock>();
            GuidTruncated = !reader.TryReadU64(out ulong guid);
            Guid = guid;
            Truncated = GuidTruncated;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Name);
            if (!GuidTruncated)
                writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}
