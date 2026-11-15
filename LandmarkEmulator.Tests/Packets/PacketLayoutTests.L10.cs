// PacketLayoutTests.L10.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L10 lane (Npc and characters) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        [Fact]
        public void DynamicInteractionFlagging_BoolThenGuidList()
        {
            var flagging = new DynamicInteractionFlagging();
            flagging.Guids.AddRange(new ulong[] { 1, 2 });
            Assert.Equal(new Layout().Bool(true).U32(2).U64(1).U64(2).ToArray(), Wire.Write(flagging));
        }

        /// <summary>
        /// PlayerUpdate 0x14 SetDisposition: reader FUN_142c4f960 → FUN_142c2b5a0: u64 guid, u32 disposition, nothing else
        /// (18 bytes on the wire with the 6-byte header).
        /// </summary>
        [Fact]
        public void SetDisposition_GuidThenValue()
        {
            byte[] body = Wire.Write(new PlayerUpdateSetDisposition { Guid = 5, Disposition = NpcDisposition.Neutral });
            Assert.Equal(new Layout().U64(5).U32(1).ToArray(), body);
            Assert.Equal(18, body.Length + ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PlayerUpdateSetDispositionWire).Length);
        }

        /// <summary>
        /// PlayerUpdate 0x4C SafeEject as the 0.695 client sends it: header FUN_142c13350 (u16 0x26, u32 0x4C), then one byte
        /// (packet +0x18 = 1, FUN_142ebdda0 / FUN_142e85070); the runtime body of 2026-10-18 was <c>01</c>.
        /// </summary>
        [Fact]
        public void SafeEject_HeaderThenOneByte()
        {
            byte[] packet = Wire.Hex("26 00 4C 00 00 00 01");
            (ZoneMessageOpcode? opcode, int length)
                = ZoneOpcodeCodec.GetOpcode(packet);
            Assert.Equal(ZoneMessageOpcode.PlayerUpdateSafeEjectWire, opcode);
            Assert.Equal(6, length);
            var (msg, left) = Wire.Read<PlayerUpdateSafeEjectRequest>(packet[length..]);
            Assert.Equal((byte)1, msg.Flag);
            Assert.Equal(0u, left);
        }

        /// <summary>
        /// CorrectNpcHeights 0x114 on a short body: a list stops where no whole element is left (Truncated, the count
        /// kept), and Write gives back exactly what Read took.
        /// </summary>
        [Theory]
        [InlineData("10270000" + "02000000" + "0100000000005050" + "00000000", 1, 0, true)]
        [InlineData("10270000" + "01000000" + "0100000000005050" + "01000000" + "0000C842", 1, 1, false)]
        [InlineData("10270000" + "00000000" + "02000000" + "0000C842", 0, 1, true)]
        public void CorrectNpcHeights_ListsStopWhereTheBodyEnds(string hex, int guids, int heights, bool truncated)
        {
            byte[] body = Convert.FromHexString(hex);
            var (msg, left) = Wire.Read<CorrectNpcHeights>(body);
            Assert.Equal((guids, heights, truncated, 0u), (msg.Guids.Count, msg.Heights.Count, msg.Truncated, left));
            Assert.Equal(body, Wire.Write(msg));
        }

        /// <summary>Mount 0xA1 sub 3 DismountRequest: u8 flag; an empty body reads as 0 (Truncated), the rest is the Tail.</summary>
        [Theory]
        [InlineData("01", (byte)1, false, "")]
        [InlineData("01EEEE", (byte)1, false, "EEEE")]
        [InlineData("", (byte)0, true, "")]
        public void MountDismountRequest_FlagThenTail(string hex, byte flag, bool truncated, string tail)
        {
            var (msg, left) = Wire.Read<MountDismountRequest>(Convert.FromHexString(hex));
            Assert.Equal((flag, truncated, tail, 0u), (msg.Flag, msg.Truncated, Convert.ToHexString(msg.Tail), left));
        }

        /// <summary>
        /// Inspect 0x91 sub 3 RequestInspectPlayer: u64 character; a body too short for it reads as 0 (Truncated, the body
        /// is the Tail), bytes after it are the Tail.
        /// </summary>
        [Theory]
        [InlineData("0202807D00000000", 0x7D80_0202ul, false, "")]
        [InlineData("0202807D00000000EEEE", 0x7D80_0202ul, false, "EEEE")]
        [InlineData("0202807D", 0ul, true, "0202807D")]
        public void InspectRequestInspectPlayer_CharacterThenTail(string hex, ulong character, bool truncated, string tail)
        {
            var (msg, left) = Wire.Read<InspectRequestInspectPlayer>(Convert.FromHexString(hex));
            Assert.Equal((character, truncated, tail, 0u), (msg.Character, msg.Truncated, Convert.ToHexString(msg.Tail), left));
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x18 RequestStripEffect: u32 effect; a shorter body is Truncated (kept whole as the Tail,
        /// nothing is cancelled), bytes after it are the Tail. Write gives back what Read took.
        /// </summary>
        [Theory]
        [InlineData("187D0000", 0x7D18u, false, "")]
        [InlineData("187D0000EEEE", 0x7D18u, false, "EEEE")]
        [InlineData("187D", 0u, true, "187D")]
        public void PlayerUpdateRequestStripEffect_EffectThenTail(string hex, uint effect, bool truncated, string tail)
        {
            byte[] body = Convert.FromHexString(hex);
            var (msg, left) = Wire.Read<PlayerUpdateRequestStripEffect>(body);
            Assert.Equal((effect, truncated, tail, 0u), (msg.Effect, msg.Truncated, Convert.ToHexString(msg.Tail), left));
            Assert.Equal(body, Wire.Write(msg));
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x1A PreferredLanguages: u64, u32 flags; a body shorter than twelve bytes is Truncated (kept
        /// whole as the Tail: the player keeps the flags they had), bytes after the flags are the Tail.
        /// </summary>
        [Theory]
        [InlineData("010A807D0000000005000000", 5u, false, "")]
        [InlineData("010A807D0000000003000000EEEE", 3u, false, "EEEE")]
        [InlineData("010A807D0000000005", 0u, true, "010A807D0000000005")]
        public void PlayerUpdatePreferredLanguages_FlagsAfterTheU64(string hex, uint languages, bool truncated, string tail)
        {
            byte[] body = Convert.FromHexString(hex);
            var (msg, left) = Wire.Read<PlayerUpdatePreferredLanguages>(body);
            Assert.Equal((languages, truncated, tail, 0u), (msg.Languages, msg.Truncated, Convert.ToHexString(msg.Tail), left));
            Assert.Equal(body, Wire.Write(msg));
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x4C SafeEject: u8 flag; an empty body reads as 0 (Truncated); bytes after the flag are left
        /// unread (no Tail), so the dispatcher's trailing-bytes warning stays as it was.
        /// </summary>
        [Theory]
        [InlineData("01", (byte)1, false, 0u)]
        [InlineData("01EE", (byte)1, false, 1u)]
        [InlineData("", (byte)0, true, 0u)]
        public void PlayerUpdateSafeEjectRequest_OneFlagByte(string hex, byte flag, bool truncated, uint unread)
        {
            var (msg, left) = Wire.Read<PlayerUpdateSafeEjectRequest>(Convert.FromHexString(hex));
            Assert.Equal((flag, truncated, unread), (msg.Flag, msg.Truncated, left));
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x69 InteractionInfoRequest: u32 n, n x u64; the list stops where no whole guid is left
        /// (Truncated, the count kept for Write), and what is left after it stays unread.
        /// </summary>
        [Theory]
        [InlineData("02000000020A807D00000000FF0A807D00000000", 2, false, 0u)]
        [InlineData("03000000020A807D0000000001", 1, true, 1u)]
        [InlineData("00000000EEEE", 0, false, 2u)]
        public void InteractionInfoRequest_ListStopsWhereTheBodyEnds(string hex, int guids, bool truncated, uint unread)
        {
            byte[] body = Convert.FromHexString(hex);
            var (msg, left) = Wire.Read<InteractionInfoRequest>(body);
            Assert.Equal((guids, truncated, unread), (msg.Guids.Count, msg.Truncated, left));
            Assert.Equal(body[..(body.Length - (int)left)], Wire.Write(msg));
        }

        /// <summary>PlayerUpdate 0x26 sub 0x77 EmoteStringById: the text id is the body's last u32; none for a shorter body.</summary>
        [Theory]
        [InlineData("010A807D00000000B6BA0800", 572086u)]
        [InlineData("B6BA0800", 572086u)]
        [InlineData("777D", null)]
        public void PlayerUpdateEmoteStringById_TextIsTheLastU32(string hex, uint? text)
        {
            var (msg, left) = Wire.Read<PlayerUpdateEmoteStringById>(Convert.FromHexString(hex));
            Assert.Equal((text, 0u), (msg.TextId, left));
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x6C Loading: u8 loading (1 up, 0 gone); an empty body counts as gone (Truncated), bytes
        /// after the flag are the Tail, and Write gives back what Read took (the old reader's whole-body rule: empty or 0 is gone).
        /// </summary>
        [Theory]
        [InlineData("", true, true)]
        [InlineData("00", false, true)]
        [InlineData("01", false, false)]
        [InlineData("01EE", false, false)]
        [InlineData("00EE", false, true)]
        public void PlayerUpdateLoading_FlagThenTail(string hex, bool truncated, bool gone)
        {
            byte[] body = Convert.FromHexString(hex);
            var (msg, left) = Wire.Read<PlayerUpdateLoading>(body);
            Assert.Equal((truncated, gone, 0u), (msg.Truncated, msg.LoadingScreenGone, left));
            Assert.Equal(body.Length == 0 || body[0] == 0, msg.LoadingScreenGone);   // the old whole-body rule
            Assert.Equal(body, Wire.Write(msg));
            Assert.Equal(Wire.Hex("26 00 6C 00 00 00").Concat(body).ToArray(), ZoneWire.Of<PlayerUpdateLoading>(body));
        }

        /// <summary>Whether <paramref name="body"/> reads as <typeparamref name="T"/> (a strict model throws on a short body).</summary>
        private static bool Reads<T>(byte[] body) where T : IReadable, new()
        {
            try
            {
                Wire.Read<T>(body);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>PlayerUpdate 0x26 sub 0x5E FullCharacterDataRequest: u64 guid; a shorter body does not read.</summary>
        [Fact]
        public void PlayerUpdateFullCharacterDataRequest_Guid()
        {
            var (msg, left) = Wire.Read<PlayerUpdateFullCharacterDataRequest>(Wire.Hex("01 0A 80 7D 00 00 00 00"));
            Assert.Equal((0x7D800A01ul, 0u), (msg.Guid, left));
            Assert.Equal(new Layout().U64(0x7D800A01).ToArray(), Wire.Write(msg));
            Assert.False(Reads<PlayerUpdateFullCharacterDataRequest>(Wire.Hex("01 0A 80 7D")));
        }

        /// <summary>
        /// PreferencePacket 0x03 both ways: {u32 kind, u32 length, characters}, no sub. The client's model keeps every byte
        /// after the length (the length field is checked by the game, not here); a body shorter than kind and length reads
        /// Truncated with its bytes kept in Xml (the game logs it, as the byte reader did) and writes back as it came. The
        /// server's writes the length of its document.
        /// </summary>
        [Fact]
        public void PreferencePacket_KindLengthThenTheDocument()
        {
            byte[] xml = Encoding.ASCII.GetBytes("<Root/>");
            byte[] body = new Layout().U32(1).U32(9).ToArray().Concat(xml).ToArray();
            var (client, left) = Wire.Read<PreferencePacketClientXml>(body);
            Assert.Equal((1u, 9u, 0u), (client.Kind, client.Length, left));
            Assert.Equal(xml, client.Xml);
            Assert.Equal(body, Wire.Write(client));
            Assert.Equal(Wire.Hex("03 00").Concat(body).ToArray(), ZoneWire.Of<PreferencePacketClientXml>(body));
            byte[] shortBody = Wire.Hex("01 00 00 00 07 00 00");
            var (truncated, rest) = Wire.Read<PreferencePacketClientXml>(shortBody);
            Assert.Equal((true, 0u, 0u, 0u), (truncated.Truncated, truncated.Kind, truncated.Length, rest));
            Assert.Equal(shortBody, truncated.Xml);
            Assert.Equal(shortBody, Wire.Write(truncated));
            byte[] sent = Wire.Write(new BasePreference { Xml = xml });
            Assert.Equal(new Layout().U32(1).U32(7).ToArray().Concat(xml).ToArray(), sent);
        }

        /// <summary>
        /// PlayerUpdate 0x26 sub 0x73 SetEnabled from the client: the legacy raw-body request (PlayerUpdateSetEnabledRequest)
        /// is retired (wave D3, applied in Phase 5 core step 5), so the legacy table has no reader for the sub's opcode any more. These three checks take
        /// the place of its two opcode-table cases and its hostile-input round trip (docs/packets/recipe.md "Retire").
        /// </summary>
        [Fact]
        public void SetEnabledFromTheClient_HasNoLegacyReader()
        {
            FakeWorld.EnsureMessageTable();
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(ZoneMessageOpcode.PlayerUpdateSetEnabledWire,
                ClientProtocol.LandmarkClientProtocol_709));
        }

        /// <summary>Every 0x26 sub 0x73 body the client sends, empty and short included, is read by the new-form
        /// <see cref="PlayerUpdateSetEnabledFromClient"/> (lane L3's model and handler), never by the legacy path.</summary>
        [Theory]
        [InlineData("")]
        [InlineData("05 00 00 00 00 00 00 00 01")]
        public void SetEnabledFromTheClient_IsTheDispatchers(string hex)
        {
            FakeWorld.EnsureMessageTable();
            byte[] packet = Wire.Hex("26 00 73 00 00 00").Concat(Wire.Hex(hex)).ToArray();
            ZoneDispatch<WorldSession> dispatch = ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer);
            Assert.Equal(ZoneDispatchOutcome.Message, dispatch.Outcome);
            Assert.IsType<PlayerUpdateSetEnabledFromClient>(dispatch.Message);
        }

        /// <summary>
        /// PlayerUpdate 0x49 CurrencyChange (rewrite step W3.6): the bytes Player.SendCurrencies wrote by hand, u64 guid then
        /// u32 n × {u8 currency, u32 amount}, under the 6-byte header of the PlayerUpdateCurrencyChangeWire opcode it queued.
        /// </summary>
        [Fact]
        public void CurrencyChange_IsTheBodySendCurrenciesWrote()
        {
            var change = new PlayerUpdateCurrencyChange { Guid = 0x7200_0000_0000_0042 };
            change.Currencies.Add(new PlayerUpdateCurrencyChangeEntry { Currency = 1, Amount = 0x12345678 });
            Assert.Equal(new Layout().U64(0x7200_0000_0000_0042).U32(1).U8(1).U32(0x12345678).ToArray(), Wire.Write(change));
            Assert.Equal(ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PlayerUpdateCurrencyChangeWire), ZonePacket.Of(change).Header);
        }
    }
}
