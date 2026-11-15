// PlayerUpdate 0x26 sub 0x7A (S→C): SetPropTint, a placed prop's new tint (rewrite Phase 4 lane L10, the PlayerUpdate
// family's lane; the model lane L3's Game/Fixtures/Props.Edit.cs sends, written by hand there before wave D).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetPropTint, PlayerUpdate 0x26 sub 0x7A, S→C (the client's handler calls FUN_142e26580, the same call it makes for
    /// its own preview of the build tray's tint tab). Layout: <c>{u64 prop guid, str tint alias}</c> ("" clears the
    /// tint). Sent to everyone on the landscape when a player tints or untints their props (Game.Fixtures.Props.SetTint
    /// and the tint reset after an edit).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.SetPropTint, Direction.ToClient)]
    public sealed class PlayerUpdateSetPropTint : ZoneMessage
    {
        /// <summary>The placed prop.</summary>
        public ulong Guid { get; set; }
        /// <summary>The tint alias ("" = no tint).</summary>
        public string TintAlias { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            TintAlias = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(TintAlias);
        }
    }
}
