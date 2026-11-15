// Command 0x1E sub 0x13 (S→C): the friend request popup (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Friends.cs and the social service wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketConfirmFriendRequest, Command 0x1E sub 0x13, S→C (0.695 reader FUN_1433823c0, name blocks
    /// FUN_142c25b90; handler case 0x13 → FUN_1433da6a0, the GAQ "Friend Invite" popup GaqItemFriendInvite) [P]. Layout:
    /// <c>{u64 asker, NameBlock asker, NameBlock, bool}</c>. The handler uses the guid and the first name block; the second
    /// block and the bool are sent empty / false (<see cref="Unknown0"/>, <see cref="Unknown1"/>: meaning open). The
    /// client drops the packet unless every byte is read. Its answer is ConfirmFriendResponse (Command sub 0x14).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ConfirmFriendRequest, Direction.ToClient)]
    public sealed class CommandConfirmFriendRequest : ZoneMessage
    {
        public ulong Asker { get; set; }
        public NameBlock AskerName { get; set; } = new();
        public NameBlock Unknown0 { get; set; } = new();
        public bool Unknown1 { get; set; }

        /// <summary>The popup both processes send: the asker's guid and name (null = empty).</summary>
        public static CommandConfirmFriendRequest Of(ulong asker, string askerName) => new()
        {
            Asker = asker,
            AskerName = new NameBlock { First = askerName ?? "" },
        };

        public override void Read(GamePacketReader reader)
        {
            Asker = reader.ReadU64();
            AskerName = reader.ReadRecord<NameBlock>();
            Unknown0 = reader.ReadRecord<NameBlock>();
            Unknown1 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Asker);
            writer.WriteRecord(AskerName);
            writer.WriteRecord(Unknown0);
            writer.WriteBool(Unknown1);
        }
    }
}
