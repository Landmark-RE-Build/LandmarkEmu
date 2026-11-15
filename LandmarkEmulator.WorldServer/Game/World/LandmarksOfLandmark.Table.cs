namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class LandmarksOfLandmark
    {
        /// <summary>
        /// Which landmark stands on which landscape, per live world: the kind <c>landmarks-of-landmark</c>
        /// (<see cref="Defs.LandmarksOfLandmark"/>, data/definitions/world/landmarks-of-landmark.json; until step S6 of the
        /// rework a table here), made once per definition snapshot. The developers' list of 3 Aug 2016 (forum thread 57799
        /// "Landmarks of Landmark", Domino; the wiki page "Landmarks of Landmark A-Z (List)" copies it). 145 entries: 5
        /// worlds x 29 landscapes (24 islands + 5 Pioneer lands). The 2016 winners were placed first and empty islands
        /// filled with 2014 winners. Templates: the client's own CommonData/Voxel/templates
        /// (landmarks_of_landmark_2016_winner_-_*.otd = 2016, lm_&lt;creator&gt;_*.otd = 2014), matched to each entry by title
        /// and creator (trace/0695/landmarks-of-landmark-695.md has the table and the matching notes). Two entries were
        /// "combined on 1 claim": the Overland Express with its passenger and sleeper cars, and Landmark Boy &amp; Landmark
        /// Girl.
        /// </summary>
        private static Entry[] table => DefinitionStore.Derived("L11.LandmarksOfLandmark.table",
            () => Defs.LandmarksOfLandmark.InOrder
                .Select(e => new Entry(e.World, e.Zone, e.Title, e.Creators.ToArray(), e.Year, e.Templates.ToArray())).ToArray());
    }
}
