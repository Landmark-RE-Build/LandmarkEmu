// Command 0x1E sub 0x14 (C→S): the answer to the Friend Invite popup (rewrite Phase 5, lane L13; the world's
// Game/Social/Friends.cs and the social service's FriendService each had a copy of this reader).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketConfirmFriendResponse, Command 0x1E sub 0x14, C→S, from the one asked (packet ctor 0.695
    /// FUN_1433d7500: u64 asker (+0x20), u32 accept (+0x28; 1 Accept / 0 Refuse), the asker's name block (+0x30), copied
    /// from the popup's 0xB0-byte name object and read by FUN_142c25b90; Accept / Refuse are FUN_1433da1c0 /
    /// FUN_1433da270) [P]. Layout: <c>{u64 asker, accept, NameBlock asker}</c>. The flag's wire width is not in the traced
    /// ctor (a 4-byte field), so the layout that ends exactly at the body's end decides (<see cref="TryGetAnswer"/>):
    /// u32, else u8. Read leniently, as both old readers did: a body shorter than the asker sets <see cref="Truncated"/>
    /// and keeps its bytes in <see cref="Rest"/>; everything after the asker is <see cref="Rest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ConfirmFriendResponse, Direction.ToServer)]
    public sealed class CommandConfirmFriendResponse : ZoneMessage
    {
        public ulong Asker { get; set; }
        /// <summary>The accept flag (u32 or u8) and the asker's name block, as sent.</summary>
        public byte[] Rest { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU64(out ulong asker);
            Asker = asker;
            Rest = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU64(Asker);
            writer.WriteBytes(Rest);
        }

        /// <summary>
        /// The answer, or false when the body is shorter than the asker and one flag byte. The flag is a u32 when a u32
        /// flag, the name block's 12 bytes and its two strings end exactly at the body's end; else a u8 when that layout
        /// does; else the first byte after the asker.
        /// </summary>
        public bool TryGetAnswer(out bool accepted)
        {
            accepted = false;
            if (Truncated || Rest.Length < 1)
                return false;
            foreach (int width in new[] { 4, 1 })
            {
                long o = width + 12;
                for (int s = 0; s < 2 && o + 4 <= Rest.Length; s++)
                    o += 4 + BitConverter.ToUInt32(Rest, (int)o);
                if (o == Rest.Length)
                {
                    accepted = width == 4 ? BitConverter.ToUInt32(Rest, 0) != 0 : Rest[0] != 0;
                    return true;
                }
            }
            accepted = Rest[0] != 0;
            return true;
        }
    }
}
