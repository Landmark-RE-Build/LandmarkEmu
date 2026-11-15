// Ability 0x27 sub 0xE (C→S): a charged cast released (rewrite Phase 4 lane L9; a legacy-form model in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Confirms a cast (Abilities sub 7; reader FUN_142d63510, handler FUN_142d7a370): the client finishes the
    /// pending cast, plays its animation and may cast again.
    /// </summary>
    /// <summary>
    /// Abilities sub 0x0E FinishChargedCast (built in FUN_142d767b0 when a charged ability's button is let go):
    /// {u32 ability, u32, vec4 camera position (w = 1), vec4 aim direction (w = 0)} — the aim at release. The charge
    /// fraction stays on the client; the server times the hold itself.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.FinishChargedCast, Direction.ToServer)]
    public sealed class AbilityFinishChargedCast : ZoneMessage
    {
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Body = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBytes(Body);
        }

        /// <summary>The aim when the button was let go (camera position and unit direction), if the body has it.</summary>
        public (System.Numerics.Vector3 Origin, System.Numerics.Vector3 Direction)? Aim
        {
            get
            {
                if (Body == null || Body.Length < 40 || BitConverter.ToSingle(Body, 20) != 1f)
                    return null;
                var o = new System.Numerics.Vector3(BitConverter.ToSingle(Body, 8), BitConverter.ToSingle(Body, 12), BitConverter.ToSingle(Body, 16));
                var d = new System.Numerics.Vector3(BitConverter.ToSingle(Body, 24), BitConverter.ToSingle(Body, 28), BitConverter.ToSingle(Body, 32));
                return MathF.Abs(d.Length() - 1f) < 0.02f ? (o, d) : null;
            }
        }

        /// <summary>Does the body name this ability (u32 anywhere in it)?</summary>
        public bool Names(uint ability)
        {
            for (int i = 0; i + 4 <= Body.Length; i++)
                if (BitConverter.ToUInt32(Body, i) == ability)
                    return true;
            return false;
        }
    }
}
