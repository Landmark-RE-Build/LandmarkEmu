// ArtDataZoneModelTests.cs: the zone's ArtData 0x116 packet against the login tunnel's ArtData (rewrite step W3.2; the
// pin was LoginModelTests' until the two became one model).
using LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData;
using Newtonsoft.Json;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The tint definitions the zone sends at the first ClientIsReady (Game/Characters/ArtTints.Packet, the
    /// <see cref="ArtDataTintDefinitionManagerData"/> model) are the login tunnel's ArtData bytes (LoginModelTests pins
    /// those by length and SHA-256), behind the no-sub family header 16 01.
    /// </summary>
    public class ArtDataZoneModelTests
    {
        [Fact]
        public void ZonePacket_IsTheLoginTunnelsBody_BehindTheFamilyHeader()
        {
            var artData = JsonConvert.DeserializeObject<ArtData>(Repo.Read("LandmarkEmulator.AuthServer", "Resources", "ArtTints.json"));
            byte[] login = Wire.Write(artData.Write);
            Assert.Equal(735_806, login.Length);

            ZonePacket packet = WorldServer.Game.Characters.ArtTints.Packet;
            Assert.Equal(Wire.Hex("16 01"), packet.Header);
            Assert.Equal(ZoneMessageOpcode.ArtDataTintDefinitionManagerData, packet.Opcode);
            Assert.Equal(login, packet.Data);

            // The login model is the zone model: the same type's Write, so the two can never drift apart.
            Assert.True(typeof(ArtDataTintDefinitionManagerData).IsAssignableFrom(typeof(ArtData)));
        }
    }
}
