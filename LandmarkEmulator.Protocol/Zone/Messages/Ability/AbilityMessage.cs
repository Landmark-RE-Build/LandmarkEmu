// The ability packet header the server-to-client Ability 0x27 models share (rewrite Phase 4 lane L9; written by hand at
// every send site before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The header of the client's ability packets after the opcode (0.695 FUN_142d65900, the "backtimed" ability packet
    /// base) [P]: <c>{u16 sub again, u8 flag, u32 time}</c>. The server has always written it as the model's own sub, 0 and
    /// 0 (CastSuccess / CastFail / CastContinue, AbilityEnd, EffectStart / EffectEnd / EffectInitialized, PlayAnim). The
    /// derived model's body follows it.
    /// </summary>
    public abstract class AbilityMessage : ZoneMessage
    {
        protected AbilityMessage(uint sub) => HeaderSub = (ushort)sub;

        /// <summary>The sub-opcode again (the model's own sub).</summary>
        public ushort HeaderSub { get; set; }

        /// <summary>The header's flag byte (always 0 from the server).</summary>
        public byte HeaderFlag { get; set; }

        /// <summary>The header's time (always 0 from the server: the client takes the packet as sent now).</summary>
        public uint HeaderTime { get; set; }

        protected void ReadHeader(GamePacketReader reader)
        {
            HeaderSub = reader.ReadU16();
            HeaderFlag = reader.ReadU8();
            HeaderTime = reader.ReadU32();
        }

        protected void WriteHeader(GamePacketWriter writer)
        {
            writer.WriteU16(HeaderSub);
            writer.WriteU8(HeaderFlag);
            writer.WriteU32(HeaderTime);
        }
    }
}
