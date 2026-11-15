// Command 0x1E sub 0x3EC (C→S): the admin /profile commands (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketProfile*, Command 0x1E sub 0x3EC (the id table's ProfileBase), C→S: /profile add | setgroup | delete
    /// | select | setrank | setJobExp | showSelected | list (command FUN_1433b0810) [P]. All start with u16 profileSub (+0x20):
    /// 1 Add, 2 Delete, 3 SetXp, 4 SetRank, 5 Select, 6 ShowSelected, 7 ListAll, 8 SetProfileGroup. Bodies [P from the
    /// writers]: Add / Delete / Select / SetProfileGroup (FUN_14338ac80 / aec0 / b2f0 / bfd0) <c>{u32 profile (+0x28), u64
    /// target (+0x30)}</c>; SetRank / SetXp (FUN_14338b530 / b6d0 → FUN_14337fe20 / fef0) <c>{u32 profile (+0x28), u32 rank /
    /// experience (+0x2C), u64 target (+0x30)}</c>; ListAll / ShowSelected (FUN_14338b100 / b870) <c>{u64 target (+0x28)}</c>;
    /// any other profileSub has no fields here. Read leniently, never throwing: a body that ends before its profileSub's last
    /// field is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ProfileBase, Direction.ToServer)]
    public sealed class CommandProfileBase : ZoneMessage
    {
        /// <summary>1 Add ... 8 SetProfileGroup (see the summary); it decides which fields follow.</summary>
        public ushort ProfileSub { get; set; }

        /// <summary>The profile (subs 1-5 and 8).</summary>
        public uint ProfileId { get; set; }

        /// <summary>The rank or experience (subs 3 and 4).</summary>
        public uint Value { get; set; }

        /// <summary>The target: the typed guid or the admin target (subs 1-8).</summary>
        public ulong Target { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        private static bool HasProfile(ushort sub) => sub is >= 1 and <= 5 or 8;
        private static bool HasValue(ushort sub) => sub is 3 or 4;
        private static bool HasTarget(ushort sub) => sub is >= 1 and <= 8;

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            uint profileId = 0, value = 0;
            ulong target = 0;
            bool read = reader.TryReadU16(out ushort profileSub)
                && (!HasProfile(profileSub) || reader.TryReadU32(out profileId))
                && (!HasValue(profileSub) || reader.TryReadU32(out value))
                && (!HasTarget(profileSub) || reader.TryReadU64(out target));
            if (!read)
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            ProfileSub = profileSub;
            ProfileId = profileId;
            Value = value;
            Target = target;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU16(ProfileSub);
                if (HasProfile(ProfileSub))
                    writer.WriteU32(ProfileId);
                if (HasValue(ProfileSub))
                    writer.WriteU32(Value);
                if (HasTarget(ProfileSub))
                    writer.WriteU64(Target);
            }
            writer.WriteBytes(Tail);
        }
    }
}
