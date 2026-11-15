// ModelRoundTripTests.L11.cs: lane L11's lists for ModelRoundTripTests (Phase 4 core step 2; only lane L11 adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L11's lenient models (their Read sets Truncated on a short body).</summary>
        private static readonly string[] L11Lenient =
        {
            "SendZoneDetails", "TeleportCancelQueue", "TeleportIntraZoneRequest", "TeleportManagedRequest", "TeleportNextUndergroundReply",
            "TeleportPlayEffectRequest", "TeleportRequest", "TeleportToQueuedLocation", "WarpNetworkClientRequest",
        };

        /// <summary>L11's models whose default instance cannot be written (a string defaults to null).</summary>
        private static readonly string[] L11NeedFields = { "SendZoneDetails" };
    }
}
