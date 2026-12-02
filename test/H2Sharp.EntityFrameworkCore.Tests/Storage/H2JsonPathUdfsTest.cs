using System.Text.Json;
using H2Sharp.EntityFrameworkCore.Storage.Internal;

namespace H2Sharp.EntityFrameworkCore.Storage;

public class H2JsonPathUdfsTest
{
    [Fact]
    public void Contains_matches_nested_objects_and_ignores_key_order()
    {
        JsonElement document = Parse("""{"a": 1, "b": {"c": "x", "d": [1, 2, 3]}}""");
        JsonElement contained = Parse("""{"b": {"d": [3, 1], "c": "x"}, "a": 1.0}""");

        Assert.True(H2JsonPathUdfs.JsonPath.Contains(document, contained));
        Assert.False(H2JsonPathUdfs.JsonPath.Contains(contained, document));
    }

    [Fact]
    public void Contains_treats_arrays_as_unordered_sets_and_compares_numbers_by_value()
    {
        JsonElement document = Parse("""{"values": [1, 2, 3, 4]}""");
        JsonElement contained = Parse("""{"values": [4.0, 2]}""");

        Assert.True(H2JsonPathUdfs.JsonPath.Contains(document, contained));
        Assert.False(H2JsonPathUdfs.JsonPath.Contains(document, Parse("""{"values": [5]}""")));
        Assert.False(H2JsonPathUdfs.JsonPath.Contains(document, Parse("""{"values": "2"}""")));
    }

    [Fact]
    public void Exists_checks_object_keys_and_string_array_elements()
    {
        JsonElement obj = Parse("""{"a": null}""");
        JsonElement array = Parse("""["a", "b"]""");

        Assert.True(H2JsonPathUdfs.JsonPath.Exists(obj, "a"));
        Assert.False(H2JsonPathUdfs.JsonPath.Exists(obj, "b"));
        Assert.True(H2JsonPathUdfs.JsonPath.Exists(array, "a"));
        Assert.False(H2JsonPathUdfs.JsonPath.Exists(array, null));
    }

    [Fact]
    public void ExistsAny_and_ExistsAll_use_the_json_key_array()
    {
        JsonElement document = Parse("""{"a": 1, "c": 3}""");
        JsonElement keys = Parse("""["b", "c"]""");

        Assert.True(H2JsonPathUdfs.JsonPath.ExistsAny(document, keys));
        Assert.False(H2JsonPathUdfs.JsonPath.ExistsAll(document, keys));
        Assert.True(H2JsonPathUdfs.JsonPath.ExistsAll(document, Parse("""["a", "c"]""")));
    }

    [Fact]
    public void Typeof_names_the_outermost_json_value()
    {
        Assert.Equal("object", H2JsonPathUdfs.JsonPath.Typeof(Parse("{}")));
        Assert.Equal("array", H2JsonPathUdfs.JsonPath.Typeof(Parse("[]")));
        Assert.Equal("string", H2JsonPathUdfs.JsonPath.Typeof(Parse("\"x\"")));
        Assert.Equal("number", H2JsonPathUdfs.JsonPath.Typeof(Parse("1.5")));
        Assert.Equal("boolean", H2JsonPathUdfs.JsonPath.Typeof(Parse("false")));
        Assert.Equal("null", H2JsonPathUdfs.JsonPath.Typeof(Parse("null")));
    }

    [Fact]
    public void ArrayLength_counts_only_json_arrays()
    {
        Assert.Equal(3, H2JsonPathUdfs.JsonPath.ArrayLength(Parse("[1, 2, 3]")));
        Assert.Null(H2JsonPathUdfs.JsonPath.ArrayLength(Parse("""{"a": 1}""")));
        Assert.Null(H2JsonPathUdfs.JsonPath.ArrayLength(null));
    }

    [Fact]
    public void Parse_keeps_a_json_string_scalar_instead_of_unwrapping_it()
    {
        JsonElement? parsed = H2JsonPathUdfs.JsonPath.Parse("\"foo\"");

        Assert.Equal(JsonValueKind.String, parsed!.Value.ValueKind);
        Assert.Equal("foo", parsed.Value.GetString());
    }

    private static JsonElement Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
