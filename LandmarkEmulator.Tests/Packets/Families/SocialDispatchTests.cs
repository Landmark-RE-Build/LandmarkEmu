// SocialDispatchTests.cs: which subs of the Social I families (Groups 0x2B, Friend 0x4D) the dispatcher reads with a
// model and which reach the family's fallback, pinned when the families' legacy SubRequest8 models were retired
// (rewrite Phase 4, lane L1a; docs/packets/recipe.md "Retire").
namespace LandmarkEmulator.Tests.Packets
{
    public sealed class SocialDispatchTests
    {
        /// <summary>
        /// Every sub the client sends to the server, a header and a body of zeros: the subs with a client model are
        /// read by that model (the handler class binds each one), every other sub goes to the family's fallback (the old
        /// switch's default: logged and counted as unanswered).
        /// </summary>
        private static void AssertBoundSubs(ZoneBase family, params uint[] bound)
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            ZoneFamily table = ZoneFamilies.All[family];
            for (uint sub = 0; sub <= 0xFF; sub++)
            {
                byte[] packet = table.Header(sub).Concat(new byte[64]).ToArray();
                ZoneDispatchOutcome outcome = dispatcher.Decode(null, packet, Direction.ToServer).Outcome;
                // A bound sub's model reads the zeros or (a strict model) refuses them: either way the model's, never
                // the fallback's.
                bool expected = bound.Contains(sub)
                    ? outcome is ZoneDispatchOutcome.Message or ZoneDispatchOutcome.Unreadable
                    : outcome == ZoneDispatchOutcome.Fallback;
                Assert.True(expected, $"{family} sub 0x{sub:X}: {outcome} ({(bound.Contains(sub) ? "a model" : "the fallback")} expected)");
            }
        }

        [Fact]
        public void Groups_TheClientsSubsAreModels_EveryOtherSubGoesToTheFallback()
            => AssertBoundSubs(ZoneBase.Groups, GroupsSub.Invite, GroupsSub.Join, GroupsSub.AutoGroup, GroupsSub.Leave,
                GroupsSub.Kick, GroupsSub.Disband, GroupsSub.SetGroupFlags, GroupsSub.SetGroupOwner,
                GroupsSub.SetGroupDescription, GroupsSub.FindLookingForMoreGroup, GroupsSub.GetGroupInfo,
                GroupsSub.JoinLookingForMore, GroupsSub.AcceptTeleport);

        [Fact]
        public void Friend_TheClientsSubIsAModel_EveryOtherSubGoesToTheFallback()
            => AssertBoundSubs(ZoneBase.Friend, FriendSub.UpdateExtraInfos);
    }
}
