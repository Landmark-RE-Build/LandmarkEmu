namespace LandmarkEmulator.Database.World.Model
{
    /// <summary>
    /// A comment left on a build site's gallery entry (Showcase gallery, Game.Gallery; launch notes P4139 / P4686,
    /// 21 Mar / 22 Apr 2016: gallery entries got a comments area). The author's name is kept with the comment so it
    /// survives the character's deletion. A world table since the database split's step DB9: the claim id is one
    /// world's, so each world keeps its own comments (in the character database two worlds' site 5 shared them).
    /// </summary>
    public class GalleryCommentModel
    {
        public ulong Id { get; set; }
        /// <summary>The build site (ClaimModel.Id) the comment is on.</summary>
        public ulong ClaimId { get; set; }
        public ulong AuthorGuid { get; set; }
        public string AuthorName { get; set; } = "";
        public string Text { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
