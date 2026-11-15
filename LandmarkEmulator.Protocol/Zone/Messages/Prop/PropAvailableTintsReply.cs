// PropBase 0xED sub 0x17 (S→C): the prop tint palette (Phase 4 lane L3; sent as the captured body with the recipient's
// guid written over it in Game/Fixtures/Props.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AvailableTintsReply (PropPacketAvailableTintsPacketReply), PropBase 0xED sub 0x17 (u8), S→C (the 0.695 client's
    /// reader) [P]. The body after the sub is the <see cref="Records.PropTintPalette"/> record (u64 player, the
    /// reply status, the tint groups, the tints; the definition codecs' record). Sent at login and whenever the build
    /// tray's tint tab asks (<see cref="PropAvailableTintsRequest"/>); the client accepts it only when it reads to its last
    /// byte.
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.AvailableTintsReply, Direction.ToClient)]
    public sealed class PropAvailableTintsReply : ZoneMessage
    {
        public Records.PropTintPalette Palette { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Palette = new Records.PropTintPalette();
            Palette.Read(reader);
        }

        public override void Write(GamePacketWriter writer) => Palette.Write(writer);
    }
}
