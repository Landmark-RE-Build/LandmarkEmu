// JsonMergePatchTests.cs: RFC 7386 merge patches as the world's definition rows store an owner's edit (rewrite step
// S7; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Tests.Definitions.Seeding
{
    public sealed class JsonMergePatchTests
    {
        private static string Applied(string target, string patch)
            => JsonMergePatch.Apply(target == null ? null : JsonNode.Parse(target), JsonNode.Parse(patch))?.ToJsonString() ?? "null";

        /// <summary>The test cases of RFC 7386 appendix A, each target with its patch and the result.</summary>
        [Theory]
        [InlineData("{\"a\":\"b\"}", "{\"a\":\"c\"}", "{\"a\":\"c\"}")]
        [InlineData("{\"a\":\"b\"}", "{\"b\":\"c\"}", "{\"a\":\"b\",\"b\":\"c\"}")]
        [InlineData("{\"a\":\"b\"}", "{\"a\":null}", "{}")]
        [InlineData("{\"a\":\"b\",\"b\":\"c\"}", "{\"a\":null}", "{\"b\":\"c\"}")]
        [InlineData("{\"a\":[\"b\"]}", "{\"a\":\"c\"}", "{\"a\":\"c\"}")]
        [InlineData("{\"a\":\"c\"}", "{\"a\":[\"b\"]}", "{\"a\":[\"b\"]}")]
        [InlineData("{\"a\":{\"b\":\"c\"}}", "{\"a\":{\"b\":\"d\",\"c\":null}}", "{\"a\":{\"b\":\"d\"}}")]
        [InlineData("{\"a\":[{\"b\":\"c\"}]}", "{\"a\":[1]}", "{\"a\":[1]}")]
        [InlineData("[\"a\",\"b\"]", "[\"c\",\"d\"]", "[\"c\",\"d\"]")]
        [InlineData("{\"a\":\"b\"}", "[\"c\"]", "[\"c\"]")]
        [InlineData("{\"a\":\"foo\"}", "null", "null")]
        [InlineData("{\"a\":\"foo\"}", "\"bar\"", "\"bar\"")]
        [InlineData("{\"e\":null}", "{\"a\":1}", "{\"e\":null,\"a\":1}")]
        [InlineData("[1,2]", "{\"a\":\"b\",\"c\":null}", "{\"a\":\"b\"}")]
        [InlineData("{}", "{\"a\":{\"bb\":{\"ccc\":null}}}", "{\"a\":{\"bb\":{}}}")]
        public void Apply_FollowsRfc7386(string target, string patch, string expected)
            => Assert.Equal(expected, Applied(target, patch));

        /// <summary>A diff applied to its source gives the target, and nothing changes the arguments.</summary>
        [Theory]
        [InlineData("{\"id\":1,\"name\":\"a\",\"power\":3}", "{\"id\":1,\"name\":\"b\",\"power\":3}", "{\"name\":\"b\"}")]
        [InlineData("{\"id\":1,\"stats\":{\"hp\":5,\"mp\":2}}", "{\"id\":1,\"stats\":{\"hp\":6,\"mp\":2}}", "{\"stats\":{\"hp\":6}}")]
        [InlineData("{\"id\":1,\"tags\":[1,2]}", "{\"id\":1,\"tags\":[1,2,3]}", "{\"tags\":[1,2,3]}")]
        [InlineData("{\"id\":1,\"gone\":2}", "{\"id\":1}", "{\"gone\":null}")]
        [InlineData("{\"id\":1}", "{\"id\":1}", "{}")]
        public void Diff_IsTheSmallestPatch(string from, string to, string expected)
        {
            JsonNode a = JsonNode.Parse(from), b = JsonNode.Parse(to);
            JsonNode patch = JsonMergePatch.Diff(a, b);
            Assert.Equal(expected, patch.ToJsonString());
            Assert.True(JsonNode.DeepEquals(b, JsonMergePatch.Apply(a, patch)), "Apply(from, Diff(from, to)) is to");
            Assert.Equal(from, a.ToJsonString(), "Diff changed its source");
            Assert.Equal(JsonMergePatch.IsEmpty(patch), from == to, "an empty patch exactly for equal documents");
        }

        /// <summary>Two patches overlap when they touch a common field, at any depth; disjoint fields do not.</summary>
        [Theory]
        [InlineData("{\"a\":1}", "{\"a\":2}", true)]
        [InlineData("{\"a\":1}", "{\"b\":2}", false)]
        [InlineData("{\"a\":{\"x\":1}}", "{\"a\":{\"y\":1}}", false)]
        [InlineData("{\"a\":{\"x\":1}}", "{\"a\":{\"x\":null}}", true)]
        [InlineData("{\"a\":{\"x\":1}}", "{\"a\":5}", true)]
        [InlineData("{\"a\":null}", "{\"a\":{\"x\":1}}", true)]
        [InlineData("{}", "{\"a\":1}", false)]
        [InlineData("[1]", "{}", true)]
        public void Overlaps_FindsACommonField(string a, string b, bool expected)
        {
            Assert.Equal(expected, JsonMergePatch.Overlaps(JsonNode.Parse(a), JsonNode.Parse(b)));
            Assert.Equal(expected, JsonMergePatch.Overlaps(JsonNode.Parse(b), JsonNode.Parse(a)), "symmetric");
        }
    }
}
