// GuildBase 0x83 sub 0xE (C>S): GuildUpdateRankRequest (rewrite Phase 4, lane L1b; Game/Social/Guilds.Ranks.cs and
// SocialServer/GuildService.Ranks.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildUpdateRankPacket, 0x83 sub 0xE, C>S (from the guild window: Lua Guild.RankAdd / RankSetName /
    /// RankAddPermission / RankRemovePermission / RankToggleAllPermissions / RankRemove, FUN_143508990 ...) [P class]:
    /// <c>{u64 guild, rank {u32 level, str name, u32, str, u32, u32 n x str permission, u32, u32, u32 n x {...}, str,
    /// u32 rank id (0 = new)}, u32 action (1 set, 2 remove)}</c>, the edited rank as the client now has it. The server's
    /// answer has the same layout (<see cref="GuildUpdateRank"/>).
    /// <para>Read as the server always read it: strict, with two quirks kept. At most 64 permissions are read, whatever
    /// the count says (a larger count makes the bytes after the 64th read as the next fields). The list after the
    /// permissions has an element layout that is not traced: when its count (<see cref="ExtraCount"/>) is not 0 the rest
    /// of the body is the <see cref="Tail"/> and the server ignores the request. Otherwise bytes after the action are the
    /// Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.UpdateRank, Direction.ToServer)]
    public sealed class GuildUpdateRankRequest : ZoneMessage
    {
        /// <summary>The most permissions read.</summary>
        public const int MaxPermissions = 64;

        /// <summary>The guild (must be the player's own).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The rank's level (1 is the highest).</summary>
        public uint Level { get; set; }
        /// <summary>The rank's name as sent (the server trims it).</summary>
        public string Name { get; set; } = "";
        public uint Unknown3 { get; set; }
        public string Unknown4 { get; set; } = "";
        public uint Unknown5 { get; set; }
        /// <summary>The permission names (at most <see cref="MaxPermissions"/>).</summary>
        public List<string> Permissions { get; set; } = new();
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        /// <summary>The count of the untraced list; not 0 = the request is ignored (and nothing after it was read).</summary>
        public uint ExtraCount { get; set; }
        public string Unknown10 { get; set; } = "";
        /// <summary>The rank (0 = a new one).</summary>
        public uint RankId { get; set; }
        /// <summary>1 sets the rank, 2 removes it.</summary>
        public uint Action { get; set; }
        /// <summary>Bytes the server never read (see the class summary).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The permission count as sent, when it was larger than <see cref="MaxPermissions"/> (else 0).</summary>
        private uint declaredPermissions;

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Level = reader.ReadU32();
            Name = reader.ReadStr();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadStr();
            Unknown5 = reader.ReadU32();
            uint count = reader.ReadU32();
            declaredPermissions = count > MaxPermissions ? count : 0;
            Permissions = new List<string>();
            for (uint i = 0; i < count && i < MaxPermissions; i++)
                Permissions.Add(reader.ReadStr());
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadU32();
            ExtraCount = reader.ReadU32();
            if (ExtraCount == 0)
            {
                Unknown10 = reader.ReadStr();
                RankId = reader.ReadU32();
                Action = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU32(Level);
            writer.WriteStr(Name);
            writer.WriteU32(Unknown3);
            writer.WriteStr(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(declaredPermissions != 0 && Permissions.Count == MaxPermissions ? declaredPermissions : (uint)Permissions.Count);
            foreach (string permission in Permissions)
                writer.WriteStr(permission);
            writer.WriteU32(Unknown7);
            writer.WriteU32(Unknown8);
            writer.WriteU32(ExtraCount);
            if (ExtraCount == 0)
            {
                writer.WriteStr(Unknown10);
                writer.WriteU32(RankId);
                writer.WriteU32(Action);
            }
            writer.WriteBytes(Tail);
        }
    }
}
