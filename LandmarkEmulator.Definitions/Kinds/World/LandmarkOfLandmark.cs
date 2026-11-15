// LandmarkOfLandmark.cs: the definition kind of the Landmarks of Landmark winners and where each stands (rewrite step
// S6, the hard-coded tables to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/world/landmarks-of-landmark.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>landmarks-of-landmark</c>: one Landmarks of Landmark winner and the landscape it stands on, per live world
    /// (Game/World/LandmarksOfLandmark.cs), keyed by its title. The file order is the developers' list's.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Title))]
    public sealed class LandmarkOfLandmark
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "landmarks-of-landmark";

        /// <summary>The winner's title ("Halfling Mountain Manor").</summary>
        public string Title { get; set; }
        /// <summary>The live world it stood on ("Courage").</summary>
        public string World { get; set; }
        /// <summary>The landscape (zone id).</summary>
        public uint Zone { get; set; }
        /// <summary>Its builders.</summary>
        public List<string> Creators { get; set; } = new();
        /// <summary>The contest's year (2014 or 2016).</summary>
        public int Year { get; set; }
        /// <summary>The client's template files (CommonData/Voxel/templates, without the extension) that make it up.</summary>
        public List<string> Templates { get; set; } = new();
    }
}
