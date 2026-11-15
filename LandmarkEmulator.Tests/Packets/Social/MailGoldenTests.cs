// MailGoldenTests.cs: the goldens of Mail 0xF8 (u32 sub), recorded on the code before the family got its new-form models
// (rewrite Phase 4 lane L1b, commit A of the per-family recipe, docs/packets/recipe.md): the world's mailboxes, the zone's
// part of a remote mailbox (RemoteMail) and the social service's mailboxes (SocialServer/MailService).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Mail 0xF8 in its three places.
    /// <list type="bullet">
    /// <item><c>World-&lt;case&gt;.hex</c>: the world's own mailboxes (Game/Social/Mail.cs, the in-process social service),
    /// requests fed through the receive path on the empty character database (<see cref="PlayerGoldenDatabase"/>): the
    /// inbox, read / delete / take of a message that is not there, every compose refusal the zone decides, attach to
    /// compose with each outcome, an unknown sub, and the malformed bodies (short, empty, over-long). What the player was
    /// sent.</item>
    /// <item><c>Direct-&lt;case&gt;.hex</c>: the builders no request reaches on that database, called directly: the mailbox
    /// prop's EnableWindow, the reading window with an item, coins and cash on delivery, a failed read, the compose
    /// answers that carry a name.</item>
    /// <item><c>Remote-&lt;case&gt;.txt</c>: the zone's part of a remote mailbox (Game/Social/RemoteMail.cs), with and
    /// without a connection to the service: what the player was sent, what was handed on to the service, and the
    /// compose's ComposeRequestStage2.</item>
    /// <item><c>Social-Session.hex</c>: the social service's mailboxes (SocialServer/MailService.cs) end to end on a loopback
    /// port, one character with a seeded inbox: the inbox, deletes, takes (cash on delivery unpaid, a hand-over the zone
    /// answers), composes (refused, stored to another player, stored to oneself) and a system mail.</item>
    /// </list>
    /// </summary>
    public sealed class MailGoldenTests
    {
        private const ulong Me = 0x7D80_0F81, Marian = 0x7D80_0F82;
        private const uint Ore = 32, Bound = 33;
        private const ulong OreItem = 0x7D80_F800_0001, BoundItem = 0x7D80_F800_0002;

        public static IEnumerable<object[]> WorldCases => new[]
        {
            "Inbox", "InboxTrailing", "Read", "ReadShort", "Delete", "DeleteTrailing", "Take", "TakeShort",
            "ComposeNoName", "ComposeUnknown", "ComposeFeedback", "ComposeTooMany", "ComposeBadType", "ComposeCodOnly",
            "ComposeCoins", "ComposeNoCount", "ComposeItem", "ComposeNamesOverCap", "ComposeCcOverCap", "ComposeTrailing",
            "ComposeShort", "ComposeEmpty",
            "Attach", "AttachShort", "AttachNoTrade", "AttachWrongType", "AttachEquipped", "AttachOverLong",
            "OtherSub", "ShortSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(WorldCases))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = Player(world);
            (byte[] body, bool wellFormed) = name switch
            {
                "Inbox" => (Sub(7), true),
                "InboxTrailing" => (Sub(7, 1, 2, 3), true),
                "Read" => (Sub(9, U64(0x1234)), true),
                "ReadShort" => (Sub(9, 1, 2, 3), false),
                "Delete" => (Sub(0xB, U64(0x1234)), true),
                "DeleteTrailing" => (Sub(0xB, U64(0x1234).Concat(new byte[] { 9 }).ToArray()), true),
                "Take" => (Sub(0x10, Wire.Write(w => { w.Write(0x1234ul); w.Write(0ul); w.Write((byte)0); })), true),
                "TakeShort" => (Sub(0x10, U64(0x1234)), false),
                "ComposeNoName" => (Sub(1, Compose(0, new[] { "" }, Array.Empty<string>(), "Hi", "Body")), true),
                "ComposeUnknown" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "Body")), true),
                "ComposeFeedback" => (Sub(1, Compose(0x7D80_0F89, Array.Empty<string>(), Array.Empty<string>(), "Nice", "Site")), true),
                "ComposeTooMany" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "", w => w.Write(5u))), true),
                "ComposeBadType" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "", w =>
                {
                    w.Write(1u);
                    w.Write(0ul);
                    w.Write(3u);
                })), true),
                "ComposeCodOnly" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "", w =>
                {
                    w.Write(1u);
                    CashOnDelivery(w, 50);
                })), true),
                "ComposeCoins" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "", w =>
                {
                    w.Write(1u);
                    Item(w, 0, 50);
                })), true),
                "ComposeNoCount" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "Body", w => w.Write((ushort)7))), true),
                "ComposeItem" => (Sub(1, Compose(0, new[] { "Nobody", "Other" }, new[] { "Copy" }, "Ore", "For you", w =>
                {
                    w.Write(2u);
                    Item(w, OreItem, 4);
                    CashOnDelivery(w, 10);
                })), true),
                "ComposeNamesOverCap" => (Sub(1, Compose(0, Enumerable.Repeat("", 70).ToArray(), Array.Empty<string>(), "Hi", "Body")), true),
                "ComposeCcOverCap" => (Sub(1, Compose(0, new[] { "Nobody" }, Enumerable.Repeat("Copy", 7).ToArray(), "Hi", "Body")), true),
                "ComposeTrailing" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "Body", w =>
                {
                    w.Write(1u);
                    Item(w, OreItem, 1);
                    w.Write(0xDEADBEEFu);
                })), true),
                "ComposeShort" => (Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "Body", w =>
                {
                    w.Write(1u);
                    w.Write(0ul);
                    w.Write(1u);
                    w.Write(OreItem);
                })), false),
                "ComposeEmpty" => (Sub(1), false),
                "Attach" => (Sub(0x15, AttachBody(1, 3, 4, Inventory.BagContainer)), true),
                "AttachShort" => (Sub(0x15, 1, 0, 0, 0, 7), true),
                "AttachNoTrade" => (Sub(0x15, AttachBody(1, 4, 1, Inventory.BagContainer)), true),
                "AttachWrongType" => (Sub(0x15, AttachBody(2, 3, 4, Inventory.BagContainer)), true),
                "AttachEquipped" => (Sub(0x15, AttachBody(1, 3, 4, Inventory.EquippedContainer)), true),
                "AttachOverLong" => (Sub(0x15, AttachBody(1, 3, 4, Inventory.BagContainer).Concat(new byte[] { 5, 6, 7 }).ToArray()), true),
                "OtherSub" => (Sub(2, 7), true),
                _ => (new byte[] { 7, 0 }, false),
            };
            byte[] wire = ZoneWire.Of(ZoneMessageOpcode.MailBase, body);
            if (wellFormed)
                FakeWorld.Feed(player, wire);
            else
                FakeWorld.FeedUnchecked(player, wire);
            Golden.MatchPackets($"Packets/Mail/World-{name}", FakeWorld.Drain(player),
                "Mail 0xF8 fed through the receive path (the world's mailboxes): the packets the player was sent (MailGoldenTests).");
        }

        /// <summary>
        /// A request that arrives without the dispatcher (the dev command <c>mailpacket</c>: ISocialService.Mail with a
        /// <see cref="SubMessage"/>, in process) sends the player what the same request fed through the receive path
        /// sends: inbox, read, delete, take, a refused compose, attach to compose and an unknown sub. Wave D3 retired the
        /// MailRequest carrier this path took before; this keeps it covered.
        /// </summary>
        [Fact]
        public void World_RequestWithoutTheDispatcher_SendsWhatTheReceivePathSends()
        {
            var cases = new (string Name, byte[] Body)[]
            {
                ("Inbox", Sub(7)),
                ("Read", Sub(9, U64(0x1234))),
                ("Delete", Sub(0xB, U64(0x1234))),
                ("Take", Sub(0x10, Wire.Write(w => { w.Write(0x1234ul); w.Write(0ul); w.Write((byte)0); }))),
                ("ComposeUnknown", Sub(1, Compose(0, new[] { "Nobody" }, Array.Empty<string>(), "Hi", "Body"))),
                ("Attach", Sub(0x15, AttachBody(1, 3, 4, Inventory.BagContainer))),
                ("OtherSub", Sub(2, 7)),
            };
            int answered = 0;
            foreach ((string name, byte[] body) in cases)
            {
                string fed = Sent(player => FakeWorld.Feed(player, ZoneWire.Of(ZoneMessageOpcode.MailBase, body)));
                uint sub = BitConverter.ToUInt32(body, 0);
                string direct = Sent(player => SocialServices.Service.Mail(player.Player, new SubMessage
                {
                    Family = ZoneBase.Mail, Sub = sub, WireSub = sub, Body = body.AsSpan(4).ToArray(),
                }));
                Assert.True(fed == direct, $"{name}: the request without the dispatcher sent {direct}, the receive path {fed}");
                if (fed.Length > 0)
                    answered++;
            }
            Assert.True(answered >= 3, $"only {answered} of the cases were answered at all");

            static string Sent(Action<WorldSession> request)
            {
                using var world = new FakeWorld(deterministic: true);
                using IDisposable database = PlayerGoldenDatabase.Use();
                WorldSession player = Player(world);
                request(player);
                return string.Join("\n", FakeWorld.Drain(player).Select(Convert.ToHexString));
            }
        }

        public static IEnumerable<object[]> DirectCases => new[]
        {
            "EnableWindow", "ReadItem", "ReadNotFound", "ComposeUserNotFound", "ComposeInboxFull", "ComposeSentTooMany",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(DirectCases))]
        public void World_Direct_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = Player(world);
            switch (name)
            {
                case "EnableWindow":
                    Mail.OpenFor(player.Player);
                    break;
                case "ReadItem":
                    SendRead(player, new MailReadData
                    {
                        MailId = 0x55, Result = 0, Kind = 0, SenderGuid = Marian, SenderName = "Marian", Subject = "Ore", Body = "Two lines\nhere",
                        SentAt = 1_780_000_000, Attachments = new[]
                        {
                            new MailAttachment(0, MailAttachmentType.Item, Ore, 4, 0.25f),
                            new MailAttachment(1, MailAttachmentType.Coins, 0, 50),
                            new MailAttachment(3, MailAttachmentType.CashOnDelivery, 0, 10),
                        }
                    });
                    break;
                case "ReadNotFound":
                    SendRead(player, new MailReadData { MailId = 0x56, Result = 0x14 });
                    break;
                case "ComposeUserNotFound":
                    Mail.Reply(player.Player, Mail.UserNotFound, "Nobody");
                    break;
                case "ComposeInboxFull":
                    Mail.Reply(player.Player, Mail.InboxFull, "Full");
                    break;
                default:
                    Mail.Reply(player.Player, Mail.SentTooMany);
                    break;
            }
            Golden.MatchPackets($"Packets/Mail/Direct-{name}", FakeWorld.Drain(player),
                "Mail 0xF8 builders called directly (the world): the packets the player was sent (MailGoldenTests).");
        }

        public static IEnumerable<object[]> RemoteCases => new[]
        {
            "Offline-Inbox", "Offline-Read", "Offline-Delete", "Offline-Take", "Offline-Compose", "Offline-Attach",
            "Online-Inbox", "Online-Read", "Online-Delete", "Online-Take", "Online-TakeTrailing",
            "Online-Compose", "Online-ComposeRefused", "Online-ComposeFeedback", "Online-Attach", "Online-OtherSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(RemoteCases))]
        public void Remote_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = Player(world);
            bool online = name.StartsWith("Online-", StringComparison.Ordinal);
            var log = new StringBuilder();
            var remote = new RemoteMail(m =>
            {
                log.AppendLine(Describe(m));
                return true;
            }, _ => online ? 0x77ul : null, _ => null);
            byte[] body = name[(name.IndexOf('-') + 1)..] switch
            {
                "Inbox" => Sub(7),
                "Read" => Sub(9, U64(0x1234)),
                "Delete" => Sub(0xB, U64(0x1234)),
                "Take" => Sub(0x10, Wire.Write(w => { w.Write(0x1234ul); w.Write(2ul); w.Write((byte)0); })),
                "TakeTrailing" => Sub(0x10, Wire.Write(w => { w.Write(0x1234ul); w.Write(0ul); w.Write(0xABCDu); })),
                "Compose" => Sub(1, Compose(0, new[] { "Marian" }, Array.Empty<string>(), "Hi", "Body")),
                "ComposeRefused" => Sub(1, Compose(0, new[] { "Marian" }, Array.Empty<string>(), "Hi", "", w => w.Write(5u))),
                "ComposeFeedback" => Sub(1, Compose(0x7D80_0F89, Array.Empty<string>(), Array.Empty<string>(), "Nice", "Site")),
                "Attach" => Sub(0x15, AttachBody(1, 3, 4, Inventory.BagContainer)),
                _ => Sub(0xD, 1),
            };
            RemoteRequest(remote, player, body, (s, sub, forwarded) => log.AppendLine($"forward 0x{sub:X} {Convert.ToHexString(forwarded)}"));
            foreach (byte[] packet in FakeWorld.Drain(player))
                log.AppendLine($"sent {Convert.ToHexString(packet)}");
            Golden.MatchText($"Packets/Mail/Remote-{name}", log.ToString(),
                "The zone's part of a remote mailbox (RemoteMail), one request: the messages to the social service (the compose's token left "
                + "out), what was handed on, and the packets the player was sent (MailGoldenTests).");
        }

        [Fact]
        public void SocialService_Session_MatchesTheGolden()
        {
            var inner = new MemorySocialStore();
            inner.UpsertCharacter(Me, 20, "Mailer");
            inner.UpsertCharacter(Marian, 21, "Marian");
            MailStore.Inner = inner;
            MailStore.Letters.Clear();
            MailStore.NextId = 0x500;
            var store = DispatchProxy.Create<ISocialStore, MailStore>();
            DateTime sent = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
            MailStore.Letters.Add(new SocialMailModel
            {
                Id = 0x101, RecipientGuid = Me, SenderGuid = Marian, SenderName = "Marian", Subject = "Ore", Body = "Four ore", SentAt = sent,
                Attachments =
                {
                    new SocialMailAttachmentModel { MailId = 0x101, Slot = 0, Type = (byte)MailAttachmentType.Item, ItemDefinition = Ore, Count = 4 },
                    new SocialMailAttachmentModel { MailId = 0x101, Slot = 1, Type = (byte)MailAttachmentType.CashOnDelivery, Count = 10 },
                }
            });
            MailStore.Letters.Add(new SocialMailModel
            {
                Id = 0x102, RecipientGuid = Me, SenderGuid = 0, SenderName = "Vendor", Subject = "Earnings", Body = "", SentAt = sent.AddDays(1),
                IsRead = true, Kind = 2,
                Attachments =
                {
                    new SocialMailAttachmentModel { MailId = 0x102, Slot = 0, Type = (byte)MailAttachmentType.Coins, Count = 7, Taken = true },
                    new SocialMailAttachmentModel { MailId = 0x102, Slot = 1, Type = (byte)MailAttachmentType.Item, ItemDefinition = Ore, Count = 2 },
                }
            });
            MailStore.Letters.Add(new SocialMailModel { Id = 0x103, RecipientGuid = Me, SenderName = "Old", Subject = "Gone", SentAt = sent.AddDays(-2) });

            using var social = new SocialEnd(store, Me, "Mailer");
            var packets = new List<byte[]>();
            packets.AddRange(social.Barrier());                                             // the entry burst
            void Step(Action action)
            {
                action();
                packets.AddRange(social.Barrier());
            }
            Step(() => social.Request(7, Array.Empty<byte>()));                             // the inbox
            Step(() => social.Request(7, new byte[] { 1, 2 }));                             // over-long: read as before
            Step(() => social.Request(0xB, U64(0x103)));                                    // deleted
            Step(() => social.Request(0xB, U64(0x103)));                                    // not there any more
            Step(() => social.Request(0x10, Wire.Write(w => { w.Write(0x101ul); w.Write(0ul); w.Write((byte)0); })));   // take all: COD unpaid
            Step(() => social.Request(0x10, Wire.Write(w => { w.Write(0x109ul); w.Write(0ul); w.Write((byte)0); })));   // no such mail
            Step(() => social.Request(0x10, Wire.Write(w => { w.Write(0x102ul); w.Write(9ul); w.Write((byte)0); })));   // no such attachment
            Step(() => social.Request(0x10, Wire.Write(w => { w.Write(0x102ul); w.Write(2ul); w.Write((byte)0); })));   // handed to the zone
            Step(() => social.Service(new MailConsumeZoneResponse { Token = 1, CharacterGuid = Me, MailId = 0x102, Results = new[] { (1u, 0u) } }));
            Step(() => social.Request(9, U64(0x101)));                                      // read: the zone writes the window
            Step(() => social.Request(9, new byte[] { 1 }));                                // unreadable: dropped
            Step(() => social.Compose(1, new[] { "Nobody" }, Array.Empty<MailAttachment>()));
            Step(() => social.Compose(2, new[] { " ", "" }, Array.Empty<MailAttachment>()));
            Step(() => social.Compose(3, new[] { "Mailer" }, new[] { new MailAttachment(0, MailAttachmentType.Item, Ore, 1) }));
            Step(() => social.Compose(4, new[] { "Marian", "Mailer" }, new[] { new MailAttachment(0, MailAttachmentType.Coins, 0, 5) }));
            Step(() => social.Compose(5, new[] { "Marian" }, new[] { new MailAttachment(0, MailAttachmentType.Item, Ore, 1) }));
            Step(() => social.Compose(5, new[] { "Marian" }, Array.Empty<MailAttachment>()));   // the same token again: stored already
            Step(() => social.Compose(6, new[] { "mailer" }, Array.Empty<MailAttachment>()));   // to oneself: told at once
            Step(() => social.Service(new SystemMail { Token = 7, RecipientGuid = Me, Kind = 1, From = "Game", Subject = "Upkeep", Body = "Paid" }));
            Golden.MatchPackets("Packets/Mail/Social-Session", packets,
                "The social service's mail packets for one character with a seeded inbox: each request, then the barrier's answer "
                + "(DeleteMsgResponse for an unknown id 0xBA..; MailGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static WorldSession Player(FakeWorld world)
        {
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Ore, MaxStack = 100 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Bound, MaxStack = 1, NoTrade = true });
            CharacterItemModel ore = FakeWorld.Item(Ore, 10, slot: 3);
            ore.Id = OreItem;
            CharacterItemModel bound = FakeWorld.Item(Bound, 1, slot: 4);
            bound.Id = BoundItem;
            WorldSession player = world.Session(Me, "Mailer", FakeWorld.Item(3253), ore, bound);
            FakeWorld.Drain(player);
            return player;
        }

        /// <summary>The reading window's packet (Mail.SendRead; called through here so the family's move changes only this line).</summary>
        private static void SendRead(WorldSession session, MailReadData data) => Mail.SendRead(session.Player, data);

        /// <summary>
        /// One MailBase request {u32 sub, body} handed to the zone's part of a remote mailbox, as the world's mail handler
        /// does it: the sub's model read (a body it does not read never arrives) and RemoteSocialService's call for it.
        /// </summary>
        private static void RemoteRequest(RemoteMail remote, WorldSession session, byte[] subAndBody, Action<Player, uint, byte[]> forward)
        {
            uint sub = BitConverter.ToUInt32(subAndBody, 0);
            byte[] body = subAndBody[4..];
            Player player = session.Player;
            switch (sub)
            {
                case MailSub.ComposeRequest:
                    if (ZoneMessage.TryRead(body, out MailComposeRequest compose))
                        remote.Compose(player, compose);
                    break;
                case MailSub.AttachItemToComposeRequest:
                    if (ZoneMessage.TryRead(body, out MailAttachItemToComposeRequest attach))
                        remote.Attach(player, attach);
                    break;
                case MailSub.InboxListRequest:
                    if (ZoneMessage.TryRead(body, out MailInboxListRequest inbox))
                        remote.HandOn(player, inbox, forward);
                    break;
                case MailSub.ReadMsgRequest:
                    if (ZoneMessage.TryRead(body, out MailReadMsgRequest read))
                        remote.HandOn(player, read, forward);
                    break;
                case MailSub.DeleteMsgRequest:
                    if (ZoneMessage.TryRead(body, out MailDeleteMsgRequest delete))
                        remote.HandOn(player, delete, forward);
                    break;
                case MailSub.ConsumeAttachmentRequest:
                    if (ZoneMessage.TryRead(body, out MailConsumeAttachmentRequest take))
                        remote.HandOn(player, take, forward);
                    break;
                default:
                    remote.Unanswered(player, new SubMessage { Family = ZoneBase.Mail, Sub = sub, WireSub = sub, Body = body });
                    break;
            }
        }

        private static string Describe(ISocialMessage message) => message switch
        {
            MailComposeStage2 c => $"stage2 connection 0x{c.ConnectionId:X} sender 0x{c.SenderGuid:X} {c.SenderName} to [{string.Join(", ", c.Recipients)}] "
                + $"\"{c.Subject}\" \"{c.Body}\" attachments [{string.Join(", ", c.Attachments)}]",
            _ => $"{message.GetType().Name} 0x{message.Sub:X}",
        };

        private static byte[] U64(ulong value) => BitConverter.GetBytes(value);

        private static byte[] Sub(uint sub, params byte[] rest) => BitConverter.GetBytes(sub).Concat(rest).ToArray();

        /// <summary>PacketMailComposeRequest's body as the compose window writes it; the attachment part is written by
        /// <paramref name="attachments"/> (none: no attachment count at all).</summary>
        private static byte[] Compose(ulong toGuid, string[] to, string[] cc, string subject, string body, Action<GamePacketWriter> attachments = null)
            => Wire.Write(w =>
            {
                w.Write(toGuid);
                w.Write((uint)to.Length);
                foreach (string n in to)
                    Name(w, n);
                w.Write((uint)cc.Length);
                foreach (string n in cc)
                    Name(w, n);
                w.Write(subject);
                w.Write(body);
                attachments?.Invoke(w);
            });

        private static void Name(GamePacketWriter w, string first)
        {
            w.Write(0u);
            w.Write(0u);
            w.Write(0u);
            w.Write(first);
            w.Write("");
        }

        private static void Item(GamePacketWriter w, ulong guid, uint count)
        {
            w.Write(0x11ul);
            w.Write(1u);
            w.Write(guid);
            w.Write(count);
            w.Write(Ore);
            w.Write(0u);
        }

        private static void CashOnDelivery(GamePacketWriter w, uint coins)
        {
            w.Write(0x12ul);
            w.Write(5u);
            w.Write(coins);
        }

        private static byte[] AttachBody(uint type, uint slot, uint count, uint container) => Wire.Write(w =>
        {
            w.Write(type);
            w.Write(0x99ul);
            w.Write(slot);
            w.Write(count);
            w.Write(container);
            w.Write(false);
        });

        /// <summary>
        /// The social store with a mailbox: <see cref="MemorySocialStore"/> for everything else, and the mail methods over
        /// <see cref="Letters"/> (the hub's work loop is the only caller once the test has seeded it).
        /// </summary>
        public class MailStore : DispatchProxy
        {
            public static MemorySocialStore Inner;
            public static readonly List<SocialMailModel> Letters = new();
            public static ulong NextId;

            protected override object Invoke(MethodInfo method, object[] args)
            {
                switch (method.Name)
                {
                    case nameof(ISocialStore.GetInbox):
                        return Letters.Where(m => m.RecipientGuid == (ulong)args[0]).OrderByDescending(m => m.SentAt).Take((int)args[1]).ToList();
                    case nameof(ISocialStore.GetMail):
                        return Letters.FirstOrDefault(m => m.Id == (ulong)args[0] && m.RecipientGuid == (ulong)args[1]);
                    case nameof(ISocialStore.CountInbox):
                        return Letters.Count(m => m.RecipientGuid == (ulong)args[0]);
                    case nameof(ISocialStore.HasMailToken):
                        return (ulong)args[0] != 0 && Letters.Any(m => m.Token == (ulong)args[0]);
                    case nameof(ISocialStore.AddMail):
                        foreach (SocialMailModel m in (IReadOnlyCollection<SocialMailModel>)args[0])
                        {
                            m.Id = ++NextId;
                            Letters.Add(m);
                        }
                        return null;
                    case nameof(ISocialStore.MarkMailRead):
                        Letters.Where(m => m.Id == (ulong)args[0]).ToList().ForEach(m => m.IsRead = true);
                        return null;
                    case nameof(ISocialStore.DeleteMail):
                        return Letters.RemoveAll(m => m.Id == (ulong)args[0] && m.RecipientGuid == (ulong)args[1]) > 0;
                    case nameof(ISocialStore.DeleteExpiredMail):
                        return 0;
                    case nameof(ISocialStore.SetMailAttachmentsTaken):
                        foreach (SocialMailAttachmentModel a in Letters.Where(m => m.Id == (ulong)args[0]).SelectMany(m => m.Attachments))
                            if (((IReadOnlyCollection<uint>)args[1]).Contains(a.Slot))
                                a.Taken = true;
                        return null;
                    case nameof(ISocialStore.HasWaitingMailItem):
                        return Letters.Any(m => m.RecipientGuid == (ulong)args[0]
                            && m.Attachments.Any(a => !a.Taken && a.ItemDefinition == (uint)args[1]));
                    default:
                        try
                        {
                            return method.Invoke(Inner, args);
                        }
                        catch (TargetInvocationException e) when (e.InnerException != null)
                        {
                            throw e.InnerException;
                        }
                }
            }
        }

        /// <summary>
        /// A social hub on a loopback port and one world link with one character on it (as IgnoreGoldenTests' SocialEnd):
        /// what reaches the character's connection, in order.
        /// </summary>
        private sealed class SocialEnd : IDisposable
        {
            private const ulong MyConnection = 0x5EED;
            private readonly SocialHub hub;
            private readonly InternalLink link;
            private readonly BlockingCollection<byte[]> client = new();
            private readonly ulong guid;
            private readonly string name;
            private int barriers;

            public SocialEnd(ISocialStore store, ulong guid, string name)
            {
                this.guid = guid;
                this.name = name;
                hub = new SocialHub(store, IPAddress.Loopback, 0, TimeSpan.Zero);
                hub.Start();
                var tcp = new TcpClient();
                tcp.Connect(IPAddress.Loopback, hub.Port);
                link = new InternalLink(tcp);
                link.Received += (_, m) =>
                {
                    switch (m)
                    {
                        case TunnelToExternal one when one.Destination.ConnectionId == MyConnection:
                            client.Add(one.Packet);
                            break;
                        case TunnelToExternalList many when many.Destinations.Any(d => d.ConnectionId == MyConnection):
                            client.Add(many.Packet);
                            break;
                    }
                };
                link.Start();
                link.Send(new PresenceSnapshot { WorldId = 1, Characters = new[] { new CharacterPresence(MyConnection, guid, 10, name, 1, 5, "0.695") } }.ToPacket());
            }

            /// <summary>Hands a MailBase request on, as a world does (ClientRequestForward, family 0xF8).</summary>
            public void Request(uint sub, byte[] body)
                => link.Send(new ClientRequestForward
                {
                    Family = MailMessages.MailFamily, Sub = sub, ConnectionId = MyConnection, CharacterGuid = guid, Body = body
                }.ToPacket());

            /// <summary>A zone's ComposeRequestStage2 for this character.</summary>
            public void Compose(ulong token, string[] to, MailAttachment[] attachments)
                => Service(new MailComposeStage2
                {
                    Token = token, ConnectionId = MyConnection, SenderGuid = guid, SenderName = name, Recipients = to, Subject = "Subject",
                    Body = "Body", Attachments = attachments
                });

            public void Service(ISocialMessage message) => link.Send(message.ToPacket());

            /// <summary>
            /// Deletes an unknown message and returns every packet the connection got up to and including its answer
            /// (DeleteMsgResponse with that id): everything the requests before it caused.
            /// </summary>
            public List<byte[]> Barrier()
            {
                ulong id = 0xBA00_0000ul + (ulong)++barriers;
                byte[] marker = Wire.Write(w => { w.Write((byte)0xF8); w.Write((byte)0); w.Write(0xCu); w.Write(id); });
                Request(0xB, U64(id));
                var got = new List<byte[]>();
                DateTime until = DateTime.UtcNow.AddSeconds(20);
                while (DateTime.UtcNow < until)
                    if (client.TryTake(out byte[] packet, 50))
                    {
                        got.Add(packet);
                        if (packet.AsSpan().IndexOf(marker) >= 0)
                            return got;
                    }
                throw new XunitException($"no answer to barrier 0x{id:X} within 20 s");
            }

            public void Dispose()
            {
                link.Close();
                hub.Dispose();
            }
        }
    }
}
