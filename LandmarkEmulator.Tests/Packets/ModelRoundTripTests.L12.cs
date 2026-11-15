// ModelRoundTripTests.L12.cs: lane L12's lists for ModelRoundTripTests (Phase 4 core step 2; only lane L12 adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L12's lenient models (a short body reads with Truncated set).</summary>
        private static readonly string[] L12Lenient = { "ActivityClientRequest", "HudManagerRadialMenuRequest", "PlayerFilterUpdate", "SetSpeechPack", "UiEventTriggered" };

        /// <summary>L12's models whose default instance cannot be written (a string defaults to null).</summary>
        private static readonly string[] L12NeedFields = { "ClientBeginZoning" };
    }
}
