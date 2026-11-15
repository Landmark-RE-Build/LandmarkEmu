// GuildBase 0x83 subs 0x4 and 0xC (C>S): GuildInvite and GuildKick, which share one layout and one lenient read (rewrite
// Phase 4, lane L1b; Internal/Social/GuildInvites.cs and GuildKicks.cs read them by hand before, and still find the
// character the request names).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A guild request naming a character two ways [P]: <c>{u64 guild, u64 character, str name}</c>, the guid set and the
    /// name empty from a right-click menu, or the guid 0 and the typed name from the guild window or a slash command
    /// (Internal/Social/GuildInvites.cs and GuildKicks.cs have the client's senders).
    /// <para>Lenient, as the server always read it: the name is optional (nothing after the two u64 reads as no name, see
    /// <see cref="HasName"/>); a body shorter than the two u64, a name length that does not fit, or 1 to 3 bytes where the
    /// name length would be, sets <see cref="ZoneMessage.Truncated"/> with every field empty and the whole body in the
    /// <see cref="Tail"/> (the server logs it as unreadable and does nothing). Bytes after the name are the Tail.</para>
    /// </summary>
    public abstract class GuildTargetRequest : ZoneMessage
    {
        /// <summary>The guild the client named (its own current one from a menu).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The character by guid (0: by <see cref="Name"/>).</summary>
        public ulong TargetGuid { get; set; }
        /// <summary>The name as sent (not trimmed; empty when there was none).</summary>
        public string Name { get; set; } = "";
        /// <summary>False when the body ended after the two u64 (no name field at all).</summary>
        public bool HasName { get; set; } = true;
        /// <summary>Bytes after the name (all of them when the read ran short).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            byte[] all = reader.ReadToEnd();
            var r = new GamePacketReader(all);
            if (all.Length >= 16)
            {
                GuildId = r.ReadU64();
                TargetGuid = r.ReadU64();
                if (r.BytesRemaining == 0)
                {
                    HasName = false;
                    return;
                }
                if (r.BytesRemaining >= 4)
                {
                    uint length = r.ReadU32();
                    if (length <= r.BytesRemaining)
                    {
                        Name = length > 0 ? Encoding.UTF8.GetString(r.ReadBytes(length)) : "";
                        Tail = r.ReadToEnd();
                        return;
                    }
                }
            }
            Truncated = true;
            GuildId = 0;
            TargetGuid = 0;
            Name = "";
            HasName = false;
            Tail = all;
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed no field, only the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(GuildId);
                writer.WriteU64(TargetGuid);
                if (HasName)
                    writer.WriteStr(Name);
            }
            writer.WriteBytes(Tail);
        }
    }

    /// <summary>
    /// GuildInvitePacket, 0x83 sub 0x4, C>S (the 0.589 and 0.695 clients' functions; Lua Guild.Invite FUN_1435b66e0)
    /// [P class]: the invitee (<see cref="GuildTargetRequest"/>). Handled by WorldServer Network/Handlers/Social/GuildHandler;
    /// the social service reads the forwarded body with it.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Invite, Direction.ToServer)]
    public sealed class GuildInvite : GuildTargetRequest { }

    /// <summary>
    /// GuildKickPacket, 0x83 sub 0xC, C>S (the 0.589 and 0.695 clients' functions; Lua Guild.Kick FUN_1435b7ce0, "/guildkick") [P
    /// class]: the member (<see cref="GuildTargetRequest"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Kick, Direction.ToServer)]
    public sealed class GuildKick : GuildTargetRequest { }
}
