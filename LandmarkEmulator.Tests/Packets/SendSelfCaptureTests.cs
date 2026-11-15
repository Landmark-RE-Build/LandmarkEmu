namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The live login packet (Resources/PacketDumps/SendSelf.bin: u16 opcode 0x0F, u32 size, body; captured 2017-02-20,
    /// the 0.695 era) against the 0.695 model: SendSelfToClient.Read (the u32 length, then the 0.695 reader FUN_142c19bd0's
    /// layout) must consume the body to the last byte and Write must give it back byte for byte, so renaming fields can
    /// never move one. The values checked are live ones the model's defaults follow (docs/sendself.md).
    /// </summary>
    public class SendSelfCaptureTests
    {
        /// <summary>The body after the u16 opcode: the u32 length of the player data, then the player data.</summary>
        private static byte[] Body()
        {
            byte[] data = File.ReadAllBytes(PacketDumps.PathOf("SendSelf.bin"));
            uint size = BitConverter.ToUInt32(data, 2);
            Assert.Equal((uint)data.Length - 6u, size);
            return data.AsSpan(2).ToArray();
        }

        [Fact]
        public void LiveCapture_ReadsWithThe695Layout_AndWritesBackByteForByte()
        {
            byte[] body = Body();
            var reader = new GamePacketReader(body);
            var message = new SendSelfToClient();
            message.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining, "the 0.695 reader must use the whole body");

            byte[] again = Wire.Write(message);
            Assert.Equal(body, again, "SendSelfToClient.Write must give the live body back unchanged");
        }

        [Fact]
        public void LiveCapture_ManagerBlocks_MatchTheModelDefaults()
        {
            var message = new SendSelfToClient();
            message.Read(new GamePacketReader(Body()));
            var defaults = new SendSelfToClient();

            // Inventory filters: live NextFilterId 1, the client's own default (was 0 in the model until 2026-10-18).
            Assert.Equal(1u, message.InventoryFilters.NextFilterId);
            Assert.Equal(message.InventoryFilters.NextFilterId, defaults.InventoryFilters.NextFilterId);
            // The trailing byte of the acquire timer and item timer managers: 0x80 live.
            Assert.Equal(defaults.AcquireTimers.Flags160, message.AcquireTimers.Flags160);
            Assert.Equal(defaults.ItemTimers.ListenerFlags, message.ItemTimers.ListenerFlags);
            Assert.Equal(defaults.SkillPoints.Slot771b8, message.SkillPoints.Slot771b8);
            // One experience record, level 1 (the client's value for a missing record too).
            Assert.Single(message.ExperienceRecords);
            Assert.Equal(1u, message.ExperienceRecords[0].Level);
        }

        [Fact]
        public void LiveCapture_NamedTailAndProfileFields_MatchTheModelDefaults()
        {
            var message = new SendSelfToClient();
            message.Read(new GamePacketReader(Body()));
            var defaults = new SendSelfToClient();

            // The last played profile per type (+0x1d0): live sent it empty, and so does the server now.
            Assert.Empty(message.LastPlayedProfileByType);
            Assert.Empty(defaults.LastPlayedProfileByType);
            Assert.Empty(message.AbilityCooldowns);
            // The cast key seed (+0x753f0): live sent 0x5BB9EB0B; the server sends 0 (it never checks the cast key).
            Assert.Equal(0x5BB9EB0Bu, message.CastKeySeed);
            Assert.Equal(0u, defaults.CastKeySeed);
            Assert.Equal(defaults.CurrentAdventureId, message.CurrentAdventureId);

            // The vehicle slots: no vehicles, and seat 0xFFFFFFFF ("in no vehicle", the client's own default) live.
            Assert.Equal(0ul, message.OwnedVehicleGuid);
            Assert.Equal(0u, message.Unused244a8);
            Assert.Equal(0ul, message.OccupiedVehicleGuid);
            Assert.Equal(0ul, message.Unused24618);
            Assert.Equal(0u, message.Unused24620);
            Assert.Equal(0xFFFFFFFFu, message.OccupiedVehicleSeat);
            Assert.Equal(message.OccupiedVehicleSeat, defaults.OccupiedVehicleSeat);
            Assert.False(message.IsAdminMaybe);
            Assert.Equal("", message.Bio);
        }

        /// <summary>
        /// The u32 in front of the player data is its length (what the legacy prependSize wrote, and the old ReadCapture
        /// read): Read keeps the capture's value, Write writes the real length, and the two agree on the capture.
        /// </summary>
        [Fact]
        public void LiveCapture_SizePrefix_IsThePlayerDataLength()
        {
            byte[] body = Body();
            var captured = new SendSelfToClient();
            captured.Read(new GamePacketReader(body));
            Assert.Equal((uint)body.Length - 4u, captured.SizePrefix);

            captured.SizePrefix = 0;   // ignored by Write, which measures the player data
            Assert.Equal(body, Wire.Write(captured), "Write must put the player data's length in front");
        }

        /// <summary>
        /// The new-form packet (rewrite step W3.2) is the legacy one: the family header 0F 00, then the model's body, and
        /// its opcode is still SendSelfToClient (the send path's opcode checks and its WIRE-TIMING log line look for it).
        /// </summary>
        [Fact]
        public void ThePacket_IsTheFamilyHeaderAndTheBody_WithTheLegacyOpcode()
        {
            var message = new SendSelfToClient();
            message.Read(new GamePacketReader(Body()));
            ZonePacket packet = ZonePacket.Of(message);
            Assert.Equal(Wire.Hex("0F 00"), packet.Header);
            Assert.Equal(ZoneMessageOpcode.SendSelfToClient, packet.Opcode);
            Assert.Equal(Body(), packet.Data);
        }

        /// <summary>
        /// The client's 0xF packets (it never sends one) meet no reader since the legacy model went in rewrite step W3.2:
        /// the dispatcher has no client model of the family and the legacy table no factory, so the legacy path drops them
        /// with its warning (Golden/Sweep/0x000F-SendSelfToClient.txt).
        /// </summary>
        [Fact]
        public void AClientPacket_MeetsNoReader()
        {
            FakeWorld.EnsureMessageTable();
            Assert.False(ZoneMessageRegistry.Default.HasModels(ZoneBase.SendSelfToClient, Direction.ToServer));
            Assert.False(ZoneMessageRegistry.Default.LegacyFactories.ContainsKey(ZoneMessageOpcode.SendSelfToClient));
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(ZoneMessageOpcode.SendSelfToClient, ClientProtocol.LandmarkClientProtocol_709));
        }
    }
}
