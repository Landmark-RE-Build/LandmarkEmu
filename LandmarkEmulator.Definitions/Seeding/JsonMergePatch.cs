// JsonMergePatch.cs: RFC 7386 JSON merge patches, the form a server owner's edit of a definition is stored in (the
// world's definition table; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// RFC 7386 merge patches on <see cref="JsonNode"/> documents:
    /// <list type="bullet">
    ///   <item><see cref="Apply"/>: a patch object sets each of its members (recursively for an object member), a
    ///     <c>null</c> member removes the field; any other patch value replaces the target whole (arrays included).</item>
    ///   <item><see cref="Diff"/>: the smallest patch that turns one document into another (equal documents give an
    ///     empty object).</item>
    ///   <item><see cref="Overlaps"/>: whether two patches set or remove a common field (one's path is the other's or
    ///     inside it); the seeder's conflict test (the shipped baseline changed a field the owner's patch also sets).</item>
    /// </list>
    /// A merge patch cannot set a field to <c>null</c> (that removes it); a definition field read back without its
    /// value takes the type's default, which for a reference-type field is null too. Nothing here changes its
    /// arguments: results are new nodes.
    /// </summary>
    public static class JsonMergePatch
    {
        /// <summary>The target with the patch applied (RFC 7386 section 2). A null target is an absent document.</summary>
        public static JsonNode Apply(JsonNode target, JsonNode patch)
        {
            if (patch is not JsonObject members)
                return patch?.DeepClone();
            JsonObject result = target is JsonObject existing ? (JsonObject)existing.DeepClone() : new JsonObject();
            foreach ((string name, JsonNode value) in members)
            {
                if (value == null)
                    result.Remove(name);
                else
                    result[name] = Apply(result.TryGetPropertyValue(name, out JsonNode current) ? current : null, value);
            }
            return result;
        }

        /// <summary>
        /// The patch that turns <paramref name="from"/> into <paramref name="to"/>: for two objects, the changed members
        /// (recursively) and a <c>null</c> for each removed one; otherwise <paramref name="to"/> itself. Two equal
        /// objects give an empty object.
        /// </summary>
        public static JsonNode Diff(JsonNode from, JsonNode to)
        {
            if (from is not JsonObject a || to is not JsonObject b)
                return JsonNode.DeepEquals(from, to) && to is JsonObject ? new JsonObject() : to?.DeepClone();
            var patch = new JsonObject();
            foreach ((string name, JsonNode value) in a)
                if (!b.ContainsKey(name))
                    patch[name] = null;
            foreach ((string name, JsonNode value) in b)
            {
                if (a.TryGetPropertyValue(name, out JsonNode old) && JsonNode.DeepEquals(old, value))
                    continue;
                patch[name] = value is JsonObject && old is JsonObject ? Diff(old, value) : value?.DeepClone();
            }
            return patch;
        }

        /// <summary>
        /// Whether two patches touch a common field: both are objects sharing a member whose values overlap, or either
        /// is not an object (it replaces the whole document at that point). Two empty objects do not overlap.
        /// </summary>
        public static bool Overlaps(JsonNode a, JsonNode b)
        {
            if (a is not JsonObject x || b is not JsonObject y)
                return true;
            foreach ((string name, JsonNode value) in x)
                if (y.TryGetPropertyValue(name, out JsonNode other) && Overlaps(value, other))
                    return true;
            return false;
        }

        /// <summary>Whether applying the patch changes nothing (an empty object).</summary>
        public static bool IsEmpty(JsonNode patch) => patch is JsonObject { Count: 0 };
    }
}
