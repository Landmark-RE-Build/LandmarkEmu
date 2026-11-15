// PlayerUpdate 0x26 sub 0x44 (S→C): the revive channel is over, the dead player may accept (rewrite Phase 4 lane L9;
// written by hand in Game/Combat/Health.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ReadyToRevive, PlayerUpdate 0x26 sub 0x44, S→C [P]. Layout: <c>{u64 dead, u64 reviver, u64, bool, u32}</c>. The dead
    /// player's client records the reviver and answers ReadyToReviveResponse 0x3D (accept) by itself (0.589 shows no
    /// prompt). The last three fields are not decoded; the server sends 0, false, 0 (Game/Combat/Health).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.ReadyToRevive, Direction.ToClient)]
    public sealed class PlayerUpdateReadyToRevive : ZoneMessage
    {
        public ulong Dead { get; set; }
        public ulong Reviver { get; set; }

        /// <summary>Not decoded; the server sends 0.</summary>
        public ulong Unknown10 { get; set; }

        /// <summary>Not decoded; the server sends false.</summary>
        public bool Unknown18 { get; set; }

        /// <summary>Not decoded; the server sends 0.</summary>
        public uint Unknown19 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Dead = reader.ReadU64();
            Reviver = reader.ReadU64();
            Unknown10 = reader.ReadU64();
            Unknown18 = reader.ReadBool();
            Unknown19 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Dead);
            writer.WriteU64(Reviver);
            writer.WriteU64(Unknown10);
            writer.WriteBool(Unknown18);
            writer.WriteU32(Unknown19);
        }
    }
}
