// The Environment Server's TerrainCell bodies and the new-form header (rewrite Phase 4 lane L7).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The bodies the Environment Server builds for TerrainCell packets start with the high half of the u32 sub (the
    /// legacy enum values carry only its low half); a new-form TerrainCell model's header writes the whole sub.
    /// </summary>
    public static class TerrainCellBodies
    {
        /// <summary>The body without its first two bytes, which must be the sub's high half (0).</summary>
        public static byte[] WithoutHighHalf(byte[] legacyBody)
        {
            if (legacyBody is not { Length: >= 2 } || legacyBody[0] != 0 || legacyBody[1] != 0)
                throw new ArgumentException("a legacy TerrainCell body starts with the sub's high half (00 00)", nameof(legacyBody));
            return legacyBody[2..];
        }
    }
}
