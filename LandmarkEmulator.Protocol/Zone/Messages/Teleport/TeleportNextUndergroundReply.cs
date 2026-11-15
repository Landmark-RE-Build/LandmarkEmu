// TeleportBase 0xFC sub 0x0D (C->S): the Lost Crystal's trip accepted (rewrite Phase 4 lane L11; read in Game/World/Travel.cs by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TeleportNextUndergroundReply, TeleportBase 0xFC sub 0x0D, C→S: the Lost Crystal's "Eureka!" dialog accepted (0.695 FUN_14316e830, coverage-695.md), for the
    /// offer whose token it echoes (<see cref="TeleportNextUndergroundOffer"/>, F9): off to another outpost's cavern
    /// (Game/World/Outposts.NextCave; the pick is the server's, the offer carries no destination). Layout: <c>{u64 token}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than 8 bytes reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server ignores it); bytes after the token are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.NextUndergroundReply, Direction.ToServer)]
    public sealed class TeleportNextUndergroundReply : ZoneMessage
    {
        /// <summary>The fields' size: the server read them only when the body had all of them.</summary>
        private const uint Size = 8;

        /// <summary>The token of the offer it answers.</summary>
        public ulong Token { get; set; }
        /// <summary>Bytes after the token, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
                Truncated = true;
            else
            {
                Token = reader.ReadU64();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Token);
            }
            writer.WriteBytes(Tail);
        }
    }
}
