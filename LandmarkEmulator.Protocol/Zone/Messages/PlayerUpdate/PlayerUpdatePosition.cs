// PlayerUpdatePosition 0x7F (S→C): another entity's movement (rewrite step W3.3: the new form, read and written with the
// movement frame codec, Protocol/Movement; a legacy write-only model before).
using LandmarkEmulator.Protocol.Movement;

namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdatePacketUpdatePosition, family 0x7F without a sub, S→C (the 0.695 client's reader, with the movement body's
    /// reader) [P]: <c>{2-bit-length uint transient id, movement body, f32 × 4}</c>. Moves another character, a
    /// creature, a pet or a server-moved prop: the body is in the format the client sends on its PositionUpdate channel
    /// (<see cref="MovementFrame"/>; players are relayed in the remote frame, creatures and props sent in the
    /// local one, docs/protocol.md 4.3). The 4 floats (+0xb0 on the client) are a scale the client defaults to 1; the
    /// server always sends 1.
    /// <para>The body has no length in front: its end comes from its layout (<see cref="MovementFrame.Read"/>),
    /// so a body the layout does not end where the floats begin does not read back. The server writes what it was given
    /// (the relay passes a client's frame on unread).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdatePosition, Direction.ToClient)]
    public sealed class PlayerUpdatePosition : ZoneMessage
    {
        /// <summary>The moved entity's transient id.</summary>
        public uint TransientId { get; set; }

        /// <summary>The movement body (a type-1 body with no state, the smallest valid one, until set).</summary>
        public byte[] Movement { get; set; } = PlayerUpdateLightweightToFullPc.EmptyMovement;

        /// <summary>The 4 floats after the body: the client's default 1 each.</summary>
        public Vector4 Scale { get; set; } = Vector4.One;

        public override void Read(GamePacketReader reader)
        {
            TransientId = reader.ReadUInt2BitLength();
            Movement = MovementFrame.Read(reader).Bytes;
            Scale = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteUIntWith2BitLength((int)TransientId);
            writer.WriteBytes(Movement);
            writer.WriteF32(Scale.X);
            writer.WriteF32(Scale.Y);
            writer.WriteF32(Scale.Z);
            writer.WriteF32(Scale.W);
        }
    }
}
