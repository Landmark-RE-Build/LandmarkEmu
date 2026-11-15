// ClaimsGoldenTests.cs: the send-site and request goldens of the Claims family (ClaimsBase 0xF9, u8 sub, both
// directions) that the Sites lane owns, recorded on the code before the family got its models (rewrite Phase 4 lane
// L2, commit A of the per-family recipe, docs/packets/recipe.md). Sub 0x61 UpdatePropLimits is the Fixtures lane's
// (Packets/Fixtures/ClaimsPropLimitsGoldenTests).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Claims family of Game/Sites as whole wire packets, in <c>Golden/Packets/Claims/L2-*.hex</c>: everything the
    /// owner of a site and a visitor beside them are sent (the owner's packets, then the visitor's), on the test
    /// landscape of <see cref="TickScene"/> with three sites: the owner's site where both stand (with tags and a
    /// visitor's Special Access entry), another player's site on the same landscape and the owner's second site on
    /// another landscape (with tags).
    /// <list type="bullet">
    ///   <item><c>L2-World-&lt;case&gt;.hex</c>: the world's sends called directly: the full site list (SendAll), the
    ///     lost-connection notice (twice in a row), the site game info (to the landscape, to one player), the client-only
    ///     sites, a server site added, a site granted, a site moved, upkeep paid, the site inventory, Play / Edit Mode, the
    ///     owner abandoning their sites, and the placement result with no site.</item>
    ///   <item><c>L2-World-Request-&lt;case&gt;.hex</c>: what both are sent for each client request fed through the
    ///     receive path: RequestAllClaimBasicInfo (0x19), PlaceClaimRequest (0x1A) and PlaceClaimConfirm (0x1B),
    ///     RequestClaimManagmentData (0x1C), RequestEditClaimItemData (0x1E), RequestUpkeepManagmentData (0x20),
    ///     ClaimRequestMoveItemToPlayer (0x23), RequestClaimsByOwner (0x27), SetItemName (0x2A), SetItemDescription (0x2B),
    ///     SetTagString (0x2C), SetItemBasicPermissions (0x2D), SetItemIndividualPermission (0x2E), DeleteClaimItem
    ///     (0x2F), RequestPropExclusionArea (0x35), SetClaimTime (0x40), SetMusicOverrideId (0x42), SetAdvetureMode
    ///     (0x43), OnClientRateClaim (0x44), UpdateAdventureFlags (0x45), StartClaimPlacement (0x46), DebugAddItemClaim
    ///     (0x60), PlayerEnteredClaim (0x63), an unknown sub and a packet with no sub; with their refusals, short and
    ///     over-long bodies.</item>
    /// </list>
    /// The character database is the empty stand-in (<see cref="PlayerGoldenDatabase"/>): no name is found (Special
    /// Access by name answers "not found") and nothing is stored.
    /// </summary>
    public sealed class ClaimsGoldenTests
    {
        private const ulong Owner = 0x7DB0_0001, Visitor = 0x7DB0_0002, Neighbour = 0x7DB0_0003;
        private const ulong Home = 0x7DB5_0001, Next = 0x7DB5_0002, Away = 0x7DB5_0003, Missing = 0x7DB5_0099;
        private const uint OtherLandscape = 9951;

        private static byte[] Packet(byte sub, params byte[] body) => ZoneWire.Of(ZoneMessageOpcode.ClaimsBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] U64(ulong value) => BitConverter.GetBytes(value);

        /// <summary>A launch-size site (210 × 180 × 210 m) of <paramref name="owner"/> centred on a local point.</summary>
        private static ClaimModel Site(ulong id, ulong owner, uint zone, Vector3 centre, string name, string tags = "")
        {
            var g = TerrainEdits.ToGlobal(centre);
            return new ClaimModel
            {
                Id = id, OwnerGuid = owner, ZoneId = zone, Name = name, Tags = tags, Description = "Welcome!",
                MinX = g.X - 1050, MaxX = g.X + 1050, MinY = g.Y - 900, MaxY = g.Y + 900, MinZ = g.Z - 1050, MaxZ = g.Z + 1050,
                DefaultPermissions = 0x003,
            };
        }

        private static void Add(ClaimModel claim)
        {
            lock (Private.Field(typeof(Claims), "sync"))
                ((List<ClaimModel>)Private.Field(typeof(Claims), "claims")).Add(claim);
        }

        /// <summary>The three sites, and the visitor's Special Access on the owner's site (named, as Load fills it).</summary>
        private static ClaimModel Scene()
        {
            ClaimModel home = Site(Home, Owner, TickScene.Zone, TickScene.GroundCentre, "Owner's Claim", "castle,tower");
            Add(home);
            Add(Site(Next, Neighbour, TickScene.Zone, TickScene.GroundCentre + new Vector3(600f, 0f, 0f), "Neighbour's Claim"));
            Add(Site(Away, Owner, OtherLandscape, TickScene.GroundCentre, "Owner's Other Claim", "garden"));
            lock (Private.Field(typeof(Claims), "sync"))
            {
                var special = (Dictionary<ulong, Dictionary<ulong, uint>>)Private.Field(typeof(Claims), "special");
                special[Home] = new Dictionary<ulong, uint> { [Visitor] = 0x007 };
                ((Dictionary<ulong, string>)Private.Field(typeof(Claims), "specialNames"))[Visitor] = "Visitor";
            }
            return home;
        }

        public static IEnumerable<object[]> WorldCases => new[]
        {
            "SendAll", "LostConnection", "GameInfo", "Detached", "AddServerSite", "Grant", "Relocate", "PayUpkeep",
            "InventoryDetails", "PlayMode", "Abandon", "CompleteRefused",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(WorldCases))]
        public void World_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            ClaimModel home = Scene();
            WorldSession owner = scene.AddPlayer(Owner, "Owner", TickScene.GroundCentre);
            WorldSession visitor = scene.AddPlayer(Visitor, "Visitor", TickScene.GroundCentre + new Vector3(3f, 0f, 0f));
            FakeWorld.Drain(owner);
            FakeWorld.Drain(visitor);
            switch (name)
            {
                case "SendAll": Claims.SendAll(owner.Player); break;
                case "LostConnection":
                    Claims.SendLostServerConnection(owner.Player);
                    Claims.SendLostServerConnection(owner.Player);          // within 10 s: nothing
                    break;
                case "GameInfo":
                    Claims.SendGameInfo(Home);
                    Claims.SendGameInfoTo(visitor.Player, Home);
                    Claims.SendGameInfoTo(visitor.Player, Missing);         // no such site: nothing
                    break;
                case "Detached":
                    Claims.SendDetachedSites(owner.Player, new[] { Site(0x7DB5_0100, 0, TickScene.Zone, TickScene.GroundCentre + new Vector3(0f, 0f, 900f), "Outpost") },
                        new[] { 0x7DB5_0101ul });
                    break;
                case "AddServerSite":
                    Claims.AddServerSite(Site(0x7DB5_0200, 0, TickScene.Zone, TickScene.GroundCentre + new Vector3(0f, 0f, -900f), "Server Site"));
                    Claims.AddServerSite(home);                       // listed already: nothing
                    break;
                case "Grant":
                {
                    var g = TerrainEdits.ToGlobal(TickScene.GroundCentre + new Vector3(-900f, 0f, 0f));
                    Claims.Grant(Owner, "Owner", TickScene.Zone, g.X, g.Y, g.Z);
                    break;
                }
                case "Relocate":
                {
                    var g = TerrainEdits.ToGlobal(TickScene.GroundCentre + new Vector3(0f, 0f, 1200f));
                    Assert.True(Claims.Relocate(Home, TickScene.Zone, g.X, g.Y, g.Z));
                    Assert.False(Claims.Relocate(Missing, TickScene.Zone, g.X, g.Y, g.Z));
                    break;
                }
                case "PayUpkeep": Claims.PayUpkeep(owner.Player, 3); break;
                case "InventoryDetails": ClaimInventory.SendDetails(owner.Player, home); break;
                case "PlayMode":
                    Claims.ApplyMode(home, true);
                    Claims.ApplyMode(home, false);
                    break;
                case "Abandon": Claims.Abandon(owner.Player); break;
                case "CompleteRefused": Private.Call(typeof(Claims), "SendComplete", owner, 3u, null); break;
                default: throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/Claims/L2-World-{name}", FakeWorld.Drain(owner).Concat(FakeWorld.Drain(visitor)).ToList(),
                $"ClaimsBase 0xF9 from the world, case {name}: the owner's packets, then the visitor's (ClaimsGoldenTests).");
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "BasicInfo", "BasicInfoTrailing",
            "PlaceRequest", "PlaceRequestShort", "PlaceConfirm", "PlaceConfirmEmpty",
            "ManagementData", "UpkeepData",
            "EditData", "EditDataOther", "EditDataUnknown", "EditDataShort", "EditDataNone",
            "MoveItemNotAdmin", "ClaimsByOwner",
            "Name", "NameRefused", "NameVisitor", "NameShort", "Description", "DescriptionShort",
            "Tags", "TagsShort", "BasicPermissions", "BasicPermissionsShort", "IndividualUnknown", "IndividualShort",
            "Delete", "DeleteMissing", "DeleteAway", "DeleteShort",
            "PropExclusion", "Time", "TimeVisitor", "TimeShort", "Music", "MusicShort",
            "AdventureStatus", "AdventureStatusShort", "RateClaim", "AdventureFlags", "AdventureFlagsHere", "AdventureFlagsShort",
            "StartPlacement", "DebugAddNotAdmin", "Entered", "EnteredElsewhere", "EnteredShort", "UnknownSub", "NoSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            Scene();
            WorldSession owner = scene.AddPlayer(Owner, "Owner", TickScene.GroundCentre);
            WorldSession visitor = scene.AddPlayer(Visitor, "Visitor", TickScene.GroundCentre + new Vector3(3f, 0f, 0f));
            FakeWorld.Drain(owner);
            FakeWorld.Drain(visitor);
            void Feed(byte sub, byte[] body) => FakeWorld.Feed(owner, Packet(sub, body));
            void Unchecked(byte sub, byte[] body) => FakeWorld.FeedUnchecked(owner, Packet(sub, body));
            byte[] Text(ulong site, string text, bool trailer = true)
                => trailer ? new Layout().U64(site).Str(text).U8(1).ToArray() : new Layout().U64(site).Str(text).ToArray();
            var spot = TerrainEdits.ToGlobal(TickScene.GroundCentre + new Vector3(0f, 0f, 2000f));
            // Timers a request starts (the typing pause of names and welcome messages) run on the test thread.
            Determinism.Inline(() =>
            {
                switch (name)
                {
                    case "BasicInfo": Feed(0x19, Array.Empty<byte>()); break;
                    case "BasicInfoTrailing": Feed(0x19, new byte[] { 1, 2, 3 }); break;
                    case "PlaceRequest": Feed(0x1A, new Layout().F64(spot.X).F64(spot.Y).F64(spot.Z).ToArray()); break;
                    case "PlaceRequestShort": Unchecked(0x1A, new Layout().F64(spot.X).ToArray()); break;
                    case "PlaceConfirm":
                        Feed(0x1A, new Layout().F64(spot.X).F64(spot.Y).F64(spot.Z).ToArray());
                        Feed(0x1B, new byte[] { 1 });
                        break;
                    case "PlaceConfirmEmpty": Unchecked(0x1B, Array.Empty<byte>()); break;
                    case "ManagementData": Feed(0x1C, Array.Empty<byte>()); break;
                    case "UpkeepData": Feed(0x20, Array.Empty<byte>()); break;
                    case "EditData": Feed(0x1E, U64(Home)); break;
                    case "EditDataOther": Feed(0x1E, U64(Next)); break;
                    case "EditDataUnknown": Feed(0x1E, U64(Missing)); break;
                    case "EditDataShort": Feed(0x1E, new byte[] { 1, 2, 3 }); break;
                    case "EditDataNone": FakeWorld.Feed(visitor, Packet(0x1E, U64(Missing))); break;
                    case "MoveItemNotAdmin": Feed(0x23, new Layout().U64(Home).U64(Visitor).U64(5).ToArray()); break;
                    case "ClaimsByOwner": Feed(0x27, Array.Empty<byte>()); break;
                    case "Name":
                        Feed(0x2A, Text(Home, "Castle Rock"));
                        Feed(0x2A, Text(Home, "Castle Rock Keep"));      // typing on: only the last name is applied
                        scene.World.Advance(2000);   // the typing pause ends: the change is applied
                        break;
                    case "NameRefused":
                        Feed(0x2A, Text(Home, "   "));
                        scene.World.Advance(2000);   // the typing pause ends: the change is applied
                        break;
                    case "NameVisitor":
                        FakeWorld.Feed(visitor, Packet(0x2A, Text(Home, "Mine Now")));
                        scene.World.Advance(2000);   // the typing pause ends: the change is applied
                        break;
                    case "NameShort": Unchecked(0x2A, new Layout().U64(Home).U32(40).ToArray()); break;
                    case "Description":
                        Feed(0x2B, Text(Home, "Welcome to the castle.", trailer: false));
                        scene.World.Advance(2000);   // the typing pause ends: the change is applied
                        break;
                    case "DescriptionShort": Unchecked(0x2B, new byte[] { 1 }); break;
                    case "Tags": Feed(0x2C, Text(Home, "castle,keep", trailer: false)); break;
                    case "TagsShort": Unchecked(0x2C, U64(Home)); break;
                    case "BasicPermissions": Feed(0x2D, new Layout().U64(Home).U32(0x107).U32(0x10F).U32(0xFFFF).U8(1).ToArray()); break;
                    case "BasicPermissionsShort": Unchecked(0x2D, new Layout().U64(Home).U32(7).ToArray()); break;
                    case "IndividualUnknown":
                        Feed(0x2E, new Layout().U64(Home).U8(0).Str(" Nobody ").U8(0).U32(0x007).U8(1).ToArray());
                        break;
                    case "IndividualShort": Unchecked(0x2E, new Layout().U64(Home).U8(0).Str("Nobody").ToArray()); break;
                    case "Delete": Feed(0x2F, new Layout().U64(Home).U8(0).U8(0).ToArray()); break;
                    case "DeleteMissing": Feed(0x2F, U64(Missing)); break;
                    case "DeleteAway": Feed(0x2F, U64(Away)); break;
                    case "DeleteShort": Unchecked(0x2F, new byte[] { 1, 2, 3, 4 }); break;
                    case "PropExclusion": Feed(0x35, Array.Empty<byte>()); break;
                    case "Time": Feed(0x40, new Layout().U64(Home).I32(14).F32(0.5f).I32(-1).F32(2f).U8(1).ToArray()); break;
                    case "TimeVisitor":
                        FakeWorld.Feed(visitor, Packet(0x40, new Layout().U64(Home).I32(3).F32(1f).I32(3).F32(1f).U8(1).ToArray()));
                        break;
                    case "TimeShort": Unchecked(0x40, new Layout().U64(Home).I32(14).ToArray()); break;
                    case "Music": Feed(0x42, new Layout().U64(Home).U32(7).U8(1).ToArray()); break;
                    case "MusicShort": Feed(0x42, new Layout().U64(Home).U8(1).ToArray()); break;
                    case "AdventureStatus": Feed(0x43, new Layout().U64(Home).U32(2).U8(1).ToArray()); break;
                    case "AdventureStatusShort": Unchecked(0x43, new byte[] { 1, 2 }); break;
                    case "RateClaim": Feed(0x44, U64(Next)); break;
                    case "AdventureFlags": Feed(0x45, new Layout().U64(Home).U64(0x45).U8(1).ToArray()); break;
                    case "AdventureFlagsHere": Feed(0x45, new Layout().U64(0).U64(0x3).U8(1).ToArray()); break;
                    case "AdventureFlagsShort": Feed(0x45, new Layout().U64(Home).U32(1).ToArray()); break;
                    case "StartPlacement": Feed(0x46, Array.Empty<byte>()); break;
                    case "DebugAddNotAdmin": Feed(0x60, new Layout().U32(3253).U32(0).U32(5).U64(Owner).U64(Home).U32(0).U32(0).U8(0).ToArray()); break;
                    case "Entered": Feed(0x63, U64(Home)); break;
                    case "EnteredElsewhere": Feed(0x63, U64(Next)); break;
                    case "EnteredShort": Unchecked(0x63, new byte[] { 1, 2, 3 }); break;
                    case "UnknownSub": Unchecked(0x50, new byte[] { 1, 2, 3 }); break;
                    case "NoSub": FakeWorld.FeedUnchecked(owner, ZoneWire.Of(ZoneMessageOpcode.ClaimsBase, Array.Empty<byte>())); break;
                    default: throw new ArgumentException(name);
                }
            });
            Golden.MatchPackets($"Packets/Claims/L2-World-Request-{name}", FakeWorld.Drain(owner).Concat(FakeWorld.Drain(visitor)).ToList(),
                $"What the owner, then the visitor, are sent for ClaimsBase 0xF9 from the client, case {name} (ClaimsGoldenTests).");
        }
    }
}
