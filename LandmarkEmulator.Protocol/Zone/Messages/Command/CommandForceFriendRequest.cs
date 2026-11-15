// Command 0x1E subs 0x4CF / 0x4D0 (C→S): the admin /friend forceadd and remove (rewrite Phase 5, lane L13; the world's
// Game/Social/Friends.cs and RemoteSocialService.cs and the social service's FriendService read them by hand, through
// Internal/Social/AdminFriends' reader, since deleted).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The shared layout of AdminCommandPacketForceAddFriendRequest (<see cref="CommandForceAddFriendRequest"/>, sub 0x4CF,
    /// command FUN_1433a5e60, writer FUN_143389b30) and AdminCommandPacketForceRemoveFriendRequest
    /// (<see cref="CommandForceRemoveFriendRequest"/>, sub 0x4D0, writer FUN_143389ce0; the client prints "Removing friend:
    /// %s" itself), C→S [P]. Layout: <c>{<see cref="NameBlock"/> target (+0x20), [<see cref="NameBlock"/> owner (+0xD0)],
    /// tail}</c>: the friend to add or remove and whose list it is (the client fills in the player's own name when none is
    /// typed; empty = the admin). Each name block is {3 × u32, string, string}: the name is the two strings joined
    /// (Internal/Social/AdminFriends.Of). The rules are in Internal/Social/AdminFriends.cs. Read leniently, never throwing: a
    /// body that ends inside a name block is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set (answered
    /// "could not be read"); the owner's block is read only when bytes follow the target's (<see cref="HasOwner"/>).
    /// </summary>
    public abstract class CommandForceFriendRequest : ZoneMessage
    {
        /// <summary>The friend to put on or take off the list.</summary>
        public NameBlock Target { get; set; } = new();

        /// <summary>The body held the owner's name block.</summary>
        public bool HasOwner { get; set; }

        /// <summary>Whose friends list (empty names = the admin's).</summary>
        public NameBlock Owner { get; set; } = new();

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            NameBlock owner = null;
            if (!reader.TryReadNameBlock(out NameBlock target) || (reader.BytesRemaining > 0 && !reader.TryReadNameBlock(out owner)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Target = target;
            HasOwner = owner != null;
            Owner = owner ?? new NameBlock();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteRecord(Target);
                if (HasOwner)
                    writer.WriteRecord(Owner);
            }
            writer.WriteBytes(Tail);
        }

        /// <summary>
        /// The request a body holds, read as the model of its sub (0x4CF force-add, else force-remove), with the body as its
        /// <see cref="ZoneMessage.Source"/>: the social service reads the zone's forwarded body with it.
        /// </summary>
        public static CommandForceFriendRequest Of(uint sub, byte[] body)
        {
            CommandForceFriendRequest request = sub == CommandSub.ForceAddFriendRequest
                ? new CommandForceAddFriendRequest() : new CommandForceRemoveFriendRequest();
            request.Source = body;
            request.Read(new GamePacketReader(body));
            return request;
        }
    }
}
