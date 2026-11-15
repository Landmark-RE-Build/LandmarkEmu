// Skill 0xBC sub 5 (S->C): LoadSkillDefinitionManager, the skill definitions of the login burst (rewrite step W3.2; written
// by hand as a captured hex body, sub byte included, in Game/Sessions/WorldEntry before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Skills::SkillPacketLoadSkillDefinitionManager, family 0xBC sub 5 (u8), S→C: the 0.695 client's dispatcher routes
    /// case 5 to the class's own function [P] (the 0.589 trace numbers it 4). The client loads Skills::SkillDefinitionManager from it
    /// at login. The 692 bytes after the sub are a live capture: 4 test skills of skill set 1 / category 1 / line 1,
    /// one skill line, one category, set 1 and the profile → set rows of the EQN / NPC profiles 19, 20 and 28-33
    /// (trace/0695/agent-l138-c2.md §1); no 0.695 UI shows skills. Kept whole in <see cref="Tail"/> until the reader's
    /// fields are named (OPEN-LEADS). Sent once in the login burst by Game/Sessions/WorldEntry (<see cref="Live"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Skill, SkillSub.LoadSkillDefinitionManager, Direction.ToClient)]
    public sealed class SkillLoadSkillDefinitionManager : ZoneMessage
    {
        /// <summary>The body after the sub as captured from live.</summary>
        private static readonly byte[] LiveBody = Convert.FromHexString(
            "02000000000000000400000001000000010000004482080044820800000000000100000000000000010000000000000001000000"
            + "00000000050000000500000000000000000000000000000003000000000000000000000000000000000000000000000000000000"
            + "00020000000200000044820800448208000000000001000000000000000100000000000000010000000100000005000000000000"
            + "00000000000000000000000000040000000000000000000000000000000000000000000000000000000003000000030000000000"
            + "000000000000000000000100000000000000010000000000000001000000020000000F0000000A00000000000000000000000000"
            + "00000500000000000000000000000000000000000000000000000000000000040000000400000000000000000000000000000001"
            + "00000000000000010000000000000001000000030000001E0000000F000000000000000000000000000000060000000000000000"
            + "00000000000000000000000000000000000000000100000001000000010000000000000000000000000000000100000000000000"
            + "01000000000000000000000000000000000000000000000000000000000000000100000001000000010000000000000000000000"
            + "00000000010000000000000000000000000000000000000000000000010000000100000001000000448208004482080000000000"
            + "00000000000000000000000000000000000000000000000008000000130000001300000001000000000000001400000014000000"
            + "01000000000000001C0000001C00000001000000000000001D0000001D00000001000000000000001E0000001E00000001000000"
            + "000000001F0000001F00000001000000000000002000000020000000010000000000000021000000210000000100000000000000"
            + "00000000000000000000000000000000");

        /// <summary>[?] the body after the sub (fields not decoded).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The skill definitions live sent.</summary>
        public static SkillLoadSkillDefinitionManager Live() => new() { Tail = (byte[])LiveBody.Clone() };

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
