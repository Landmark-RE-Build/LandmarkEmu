// PlayerUpdate 0x26 sub 0x09 (S→C): UpdateTemporaryAppearance, a player shown as another model (rewrite Phase 4 lane
// L10, the per-family recipe in docs/packets/recipe.md; written by hand in Game/Characters/TemporaryAppearance.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdateTemporaryAppearance, PlayerUpdate 0x26 sub 0x09, S→C (0.695 dispatcher FUN_142cdfa60 case 8, reader
    /// FUN_142c4e180 → FUN_142c2ce10) [P]: <c>{u32 model (+0x20), u64 character (+0x18)}</c>, consumed exactly. The client
    /// switches the character to an actor built from the model's file (FUN_142eca100). Sent by the admin /setmodel
    /// command to the landscape, and to the player again after a re-zone (Game.Characters.TemporaryAppearance).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.UpdateTemporaryAppearance, Direction.ToClient)]
    public sealed class PlayerUpdateUpdateTemporaryAppearance : ZoneMessage
    {
        /// <summary>The model id (the client's Models.txt).</summary>
        public uint Model { get; set; }
        public ulong Character { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Model = reader.ReadU32();
            Character = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Model);
            writer.WriteU64(Character);
        }
    }
}
