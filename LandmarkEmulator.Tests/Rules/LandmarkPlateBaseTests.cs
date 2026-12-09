using LandmarkEmulator.WorldServer.Game;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Where a Landmark of Landmark stands (LandmarksOfLandmark.PartBase). With KeepGeneratedGround, air no longer digs
    /// the pad, so the walkable underside sits on the lowest ground and merges into higher ground (Watch Towers: floor
    /// at layer 63 after a hollow gap above the leveling plate).
    /// </summary>
    public class LandmarkPlateBaseTests
    {
        private const long Ground = 7570;

        [Fact]
        public void Without_a_plate_the_lowest_layer_stands_on_the_ground()
            => Assert.Equal(Ground - 142, LandmarksOfLandmark.PartBase(Ground, 142, 0, 142, 5));

        [Fact]
        public void The_plate_top_sits_on_the_lowest_ground()
        {
            long y = LandmarksOfLandmark.PartBase(Ground, 33, 10, 43, 5);
            Assert.Equal(Ground, y + 33 + 10);
        }

        [Fact]
        public void Flat_ground_buries_the_whole_plate()
        {
            long y = LandmarksOfLandmark.PartBase(Ground, 33, 10, 43, 0);
            Assert.Equal(Ground, y + 33 + 10);
        }

        [Fact]
        public void Rise_does_not_lift_the_plate_when_ground_is_preserved()
        {
            long withRise = LandmarksOfLandmark.PartBase(Ground, 33, 10, 43, 25);
            long flat = LandmarksOfLandmark.PartBase(Ground, 33, 10, 43, 0);
            Assert.Equal(flat, withRise);
            Assert.Equal(Ground, withRise + 33 + 10);
        }

        [Fact]
        public void A_detached_floor_above_a_thin_plate_sits_about_two_metres_above_the_lowest_ground()
        {
            // Watch Towers-style thin plate (≤ 12): HollowFloorRaise = 5 voxels ≈ 2 m.
            long y = LandmarksOfLandmark.PartBase(Ground, 33, 10, 63, 6);
            Assert.Equal(Ground + 5, y + 63);
        }

        [Fact]
        public void A_detached_floor_above_a_thick_plate_sits_two_voxels_above_the_lowest_ground()
        {
            // Navigator-style thick contest plate: ThickPlateRaise = 2 after flat pad (flush sat ~2 voxels low).
            long y = LandmarksOfLandmark.PartBase(Ground, 1, 24, 52, 6);
            Assert.Equal(Ground + 2, y + 52);
        }
    }
}
