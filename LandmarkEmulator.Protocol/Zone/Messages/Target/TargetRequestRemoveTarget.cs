// TargetBase 0xB5 sub 3 (C→S): the client gives up a target slot (rewrite Phase 4 lane L9; read by hand in
// Game/Combat/Targeting.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TargetRequestRemoveTarget (TargetPacketRequestRemoveTarget), 0xB5 sub 3, C→S [P]. Layout: <c>{u32 slot}</c>. The
    /// client repeats it every frame until the answer arrives (CheckTargets 0.695 FUN_1431e57e0) [P]; the server answers
    /// <see cref="TargetRemoveTarget"/> (Game/Combat/Targeting.cs).
    /// <para>Lenient, as the server always read it: a body shorter than the slot sets <see cref="ZoneMessage.Truncated"/>
    /// (its bytes stay in <see cref="Tail"/>) and is only logged; bytes after the slot, never read, are the
    /// <see cref="Tail"/> too.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Target, TargetSub.RequestRemoveTarget, Direction.ToServer)]
    public sealed class TargetRequestRemoveTarget : ZoneMessage
    {
        /// <summary>The slot to clear (3 hostile, 8 ally, 9 harvest; 0 when the body is too short).</summary>
        public uint Slot { get; set; }

        /// <summary>The bytes the server never read (all of a body shorter than the slot).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU32(out uint slot))
                Truncated = true;
            Slot = slot;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU32(Slot);
            writer.WriteBytes(Tail);
        }
    }
}
