// TargetClientNotOnline 0x1A (S→C, no sub): "[player] is not online" (rewrite Phase 4, lane L1b; the world's
// Game/Social/TargetNotOnline.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketTargetClientNotOnline, family 0x1A without a sub, S→C (wire 1A 00; zone dispatcher case 6, 0.695 reader
    /// FUN_142c4af20, consumed exactly; and the 0.589 client's) [P]. Layout: <c>{u64 target, str name}</c>: the u64 (+0x10,
    /// the target's guid [I]: the handler does not read it), the name a StringFixed&lt;32&gt; (+0x18; the sender cuts it
    /// to 31 bytes). The client's handler shows CodeStringMappings PlayerNotOnline (text 560709) with the name as its
    /// printf argument; the quirks (the text has no %s, [*player*] expands to the local player) are described at the
    /// world's sender, Game/Social/TargetNotOnline, which sends it only with the setting <c>TargetNotOnlinePacket</c> on.
    /// </summary>
    [ZoneMessage(ZoneBase.TargetClientNotOnline, Direction.ToClient)]
    public sealed class TargetClientNotOnline : ZoneMessage
    {
        /// <summary>The player who is not online.</summary>
        public ulong Target { get; set; }

        /// <summary>Their name (31 bytes at most: the client keeps it in a StringFixed&lt;32&gt;).</summary>
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Target = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Target);
            writer.WriteStr(Name);
        }
    }
}
