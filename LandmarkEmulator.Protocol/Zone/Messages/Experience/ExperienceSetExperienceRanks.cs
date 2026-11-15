// Experience 0xBE sub 2 (S→C): the experience ranks (rewrite Phase 4 lane L12; written by hand as a captured hex body in
// Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Experience::ExperiencePacketSetExperienceRanks, family 0xBE sub 2 (u8), S→C (read inline in the family dispatcher,
    /// 0.695 manager FUN_142ed77a0) [P class; layout not decoded]. The 80 bytes after the sub are a live capture
    /// (docs/unknowns.md: Experience.txt is empty and no UI reads experience), kept whole in <see cref="Tail"/> until the
    /// fields are named (OPEN-LEADS). Sent once by Game/Sessions/ZoneIn at the first ClientIsReady (<see cref="Live"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Experience, ExperienceSub.SetExperienceRanks, Direction.ToClient)]
    public sealed class ExperienceSetExperienceRanks : ZoneMessage
    {
        /// <summary>The body after the sub as captured from live.</summary>
        private static readonly byte[] LiveBody = Convert.FromHexString(
            "01000000000000000100000000000000000000000000000000000000000000000F0D0100000000002407000000000000"
            + "730D0100000000005C06000000000000AB0C010000000000C006000000000000");

        /// <summary>[?] the body after the sub (fields not decoded).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The ranks live sent.</summary>
        public static ExperienceSetExperienceRanks Live() => new() { Tail = (byte[])LiveBody.Clone() };

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
