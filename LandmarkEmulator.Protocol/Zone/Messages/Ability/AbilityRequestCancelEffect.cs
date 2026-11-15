// Ability 0x27 sub 0x1E (C→S): the buff bar's cancel (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>Abilities 0x27 sub 0x1E RequestCancelEffect (buff bar cancel): header, then i32 effect id (last 4 bytes).</summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.RequestCancelEffect, Direction.ToServer)]
    public sealed class AbilityRequestCancelEffect : ZoneMessage
    {
        /// <summary>The whole body (the header, then the effect id as its last 4 bytes).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>The effect id: the body's last 4 bytes (0 for a body shorter than that).</summary>
        public uint EffectId => Body.Length >= 4 ? System.BitConverter.ToUInt32(Body, Body.Length - 4) : 0;

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
