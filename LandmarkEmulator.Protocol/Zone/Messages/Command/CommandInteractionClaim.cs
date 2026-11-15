// Command 0x1E sub 0x4D (S→C): start build-site placement, or say why not (rewrite Phase 5, lane L13; Game/Sites/Claims.Placement.cs built it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InteractionClaim, Command 0x1E sub 0x4D, S→C (0.695 client FUN_143311590) [P]; neither of the client's sub tables
    /// lists it (Tests/Data/server-subs/L13.tsv). Layout: <c>{u32 result}</c>. 2 puts the client into build-site placement
    /// (ControllerClaimPlacement); any other value is shown as that claim error instead (FUN_142d29240). Sent when a Build
    /// Site Flag is used (<see cref="CommandInteractionItem"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, 0x4D, Direction.ToClient)]
    public sealed class CommandInteractionClaim : ZoneMessage
    {
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader) => Result = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(Result);
    }
}
