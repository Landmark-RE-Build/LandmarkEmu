// ReferenceDataKinds.cs: the definition kinds of the ReferenceData bodies the server sends at login (item categories,
// their groups and group links, item classes, profiles; rewrite step S3; docs/refactor-plan.md, "Static data"). The
// wire records live in Protocol (Zone/Records/Definitions/ReferenceData/).

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>item-categories</c>: the first list of ReferenceData sub 2 (<see cref="ItemCategoryList.Categories"/>), one
    /// <see cref="ItemCategoryDefinition"/> each, keyed by the category id, in wire order. The body's other two lists
    /// are <see cref="ItemCategoryGroupsKind"/> and <see cref="ItemCategoryGroupLinksKind"/>.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(ItemCategoryDefinition), Key = nameof(ItemCategoryDefinition.Id))]
    public static class ItemCategoriesKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "item-categories";

        /// <summary>The file (from the 39-ReferenceDataItemCategoryDefinitions dump).</summary>
        public const string File = "reference/item-categories.json";
    }

    /// <summary>
    /// <c>item-category-groups</c>: the second list of ReferenceData sub 2 (<see cref="ItemCategoryList.Groups"/>), one
    /// <see cref="ItemCategoryGroupDefinition"/> each, keyed by the group id, in wire order.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(ItemCategoryGroupDefinition), Key = nameof(ItemCategoryGroupDefinition.Id))]
    public static class ItemCategoryGroupsKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "item-category-groups";

        /// <summary>The file (from the 39-ReferenceDataItemCategoryDefinitions dump).</summary>
        public const string File = "reference/item-category-groups.json";
    }

    /// <summary>
    /// <c>item-category-group-links</c>: the third list of ReferenceData sub 2 (<see cref="ItemCategoryList.GroupLinks"/>,
    /// the client's group-to-category multimap), one <see cref="ItemCategoryGroupLink"/> each, in wire order. Keyed by
    /// the category id: in the capture every category has exactly one link (to its own group). The client's multimap
    /// would also take a category in two groups; a list that needs that gets a composite key through a schema upgrade.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(ItemCategoryGroupLink), Key = nameof(ItemCategoryGroupLink.CategoryId))]
    public static class ItemCategoryGroupLinksKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "item-category-group-links";

        /// <summary>The file (from the 39-ReferenceDataItemCategoryDefinitions dump).</summary>
        public const string File = "reference/item-category-group-links.json";
    }

    /// <summary>
    /// <c>item-classes</c>: ReferenceData sub 1, one <see cref="ItemClassDefinition"/> each, keyed by the class id. The
    /// server sends the list empty (a literal in its login sequence; there is no capture), so the file has no entries.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(ItemClassDefinition), Key = nameof(ItemClassDefinition.Id))]
    public static class ItemClassesKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "item-classes";

        /// <summary>The file (the server's own empty list).</summary>
        public const string File = "reference/item-classes.json";
    }

    /// <summary>
    /// <c>profile-definitions</c>: ReferenceData sub 3, kept as <b>one opaque entry</b> (<see cref="ProfileDefinitionsBody"/>:
    /// the record count and the undecoded records as <c>$bytes</c>) until the profile record layout is traced
    /// (OPEN-LEADS). Its key is the record count, the only value it has; the schema upgrade that decodes the records
    /// replaces it with one entry per profile.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(ProfileDefinitionsBody), Key = nameof(ProfileDefinitionsBody.Count))]
    public static class ProfileDefinitionsKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "profile-definitions";

        /// <summary>The file (from the 41-ReferenceDataProfileDefinitions dump).</summary>
        public const string File = "reference/profiles.json";
    }
}
