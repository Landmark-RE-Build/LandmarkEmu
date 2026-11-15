// GroupsBase 0x2B sub 3 (S→C): the auto-party answer (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Groups.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketAutoGroup, 0x2B sub 3, S→C (0.695 reader / handler FUN_142deb5f0) [P]. Layout: <c>{u32 mode,
    /// u32 code, u32, u32 flags}</c>, then guid lists when flags bit 2 / 3 is set; the server sends flags 0, so anything
    /// after the flags is kept as <see cref="Tail"/>. Mode 3 (<see cref="ModeMessage"/>) shows the code's text
    /// (FUN_143c1c810, UI.GroupPacketAutoGroup*): 0 Success, 1 ErrorFail, 2 ErrorBadPlayerId, 3 PlayerAlreadyInGroup,
    /// 4 ErrorWaitListed (also sets the client's wait-listed flag +0x1f9, so the server never sends it),
    /// 5 ErrorNoAvailableGroup. <see cref="Unknown0"/> is sent as 0 (meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.AutoGroup, Direction.ToClient)]
    public sealed class GroupAutoGroup : ZoneMessage
    {
        /// <summary>The mode of subs 3 / 7 / 9: 1 request (client → server), 2 applied (the client stores the value in its
        /// current group record), 3 a result message ("OnGroupSystemMessage" with the code's text).</summary>
        public const uint ModeRequest = 1, ModeApplied = 2, ModeMessage = 3;

        /// <summary>Result codes: 3 already in a party, 5 no party available.</summary>
        public const uint AlreadyInGroup = 3, NoAvailableGroup = 5;

        public uint Mode { get; set; }
        public uint Code { get; set; }
        public uint Unknown0 { get; set; }
        public uint Flags { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Mode = reader.ReadU32();
            Code = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Flags = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Mode);
            writer.WriteU32(Code);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Flags);
            writer.WriteBytes(Tail);
        }
    }
}
