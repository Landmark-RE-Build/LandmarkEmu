namespace LandmarkEmulator.AuthServer.Game
{
    /// <summary>
    /// Character-create gear-set ids (CharCreateGearSet 1–3). Auth stores these on the character; World grants via CharCreateGear.
    /// </summary>
    public static class CreateGearSet
    {
        public const uint Unset = 0, Western = 1, Fantasy = 2, SciFi = 3;

        /// <summary>Keep 1–3; anything else becomes unset (0) so World skips create gear.</summary>
        public static uint Normalize(uint gearSetId) =>
            gearSetId is Western or Fantasy or SciFi ? gearSetId : Unset;
    }
}
