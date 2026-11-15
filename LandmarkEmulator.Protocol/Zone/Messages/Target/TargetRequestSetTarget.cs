// TargetBase 0xB5 sub 2 (C→S): the client asks the server to put an entity in a target slot (rewrite Phase 5 wave D2,
// lane L10; read by hand in Game/Combat/Targeting.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TargetRequestSetTarget (TargetPacketRequestSetTarget), 0xB5 sub 2, C→S [P]. Layout: <c>{u64 target, u32 slot}</c>.
    /// The server answers <see cref="TargetSetTarget"/> (Game/Combat/Targeting.cs); the client only adopts a target the
    /// answer confirms.
    /// <para>Lenient, as the server always read it: a body shorter than its 12 bytes sets
    /// <see cref="ZoneMessage.Truncated"/>, reads nothing (all its bytes stay in <see cref="Tail"/>) and is only logged;
    /// bytes after the slot, never read, are the <see cref="Tail"/> too.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Target, TargetSub.RequestSetTarget, Direction.ToServer)]
    public sealed class TargetRequestSetTarget : ZoneMessage
    {
        /// <summary>The entity to target (0 when the body is too short).</summary>
        public ulong Target { get; set; }

        /// <summary>The slot to put it in (3 hostile, 8 ally, 9 harvest; 0 when the body is too short).</summary>
        public uint Slot { get; set; }

        /// <summary>The bytes the server never read (all of a body shorter than 12 bytes).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // The old reader took the target and the slot only when both were there (a body of 12 bytes or more).
            if (reader.BytesRemaining >= 12)
            {
                Target = reader.ReadU64();
                Slot = reader.ReadU32();
            }
            else
                Truncated = true;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Target);
                writer.WriteU32(Slot);
            }
            writer.WriteBytes(Tail);
        }
    }
}
