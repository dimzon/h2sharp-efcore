#nullable enable
using System.Text;
using System.Text.Json;
using H2Sharp.EntityFrameworkCore.Storage.Internal;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.Storage.Internal;

public sealed class H2JsonPathUdfsTests
{
    [Fact]
    public void ExtractUsesNumericSegmentAsArrayIndex()
    {
        byte[] document = Encoding.UTF8.GetBytes("""
            [{"Name":"first"},{"Name":"second"}]
            """);

        string? value = H2JsonPathUdfs.JsonPath.ExtractText(document, "1");

        Assert.Equal("{\"Name\":\"second\"}", value);
    }

    [Fact]
    public void QueryUsesNumericSegmentAsArrayIndex()
    {
        byte[] document = Encoding.UTF8.GetBytes("""
            [{"Name":"first"},{"Name":"second"}]
            """);

        byte[]? value = H2JsonPathUdfs.JsonPath.QueryJson(document, "1");

        Assert.NotNull(value);
        Assert.Equal("{\"Name\":\"second\"}", Encoding.UTF8.GetString(value!));
    }

    [Fact]
    public void SetReplacesAPropertyInACollectionElement()
    {
        using JsonDocument document = JsonDocument.Parse("""[{"A":1},{"A":2}]""");

        JsonElement? value = H2JsonPathUdfs.JsonPath.Set(document.RootElement, "$[1].A", "7", 2);

        Assert.NotNull(value);
        Assert.Equal("""[{"A":1},{"A":7}]""", value.Value.GetRawText());
    }

    [Fact]
    public void SetBuildsAnArrayFromAPrimitiveFragment()
    {
        using JsonDocument document = JsonDocument.Parse("""{"A":[1]}""");

        JsonElement? value = H2JsonPathUdfs.JsonPath.Set(document.RootElement, "$.A", "2,3", 1);

        Assert.NotNull(value);
        Assert.Equal("""{"A":[2,3]}""", value.Value.GetRawText());
    }

    [Fact]
    public void SetUnwrapsAScalarArray()
    {
        using JsonDocument document = JsonDocument.Parse("""{"A":false}""");

        JsonElement? value = H2JsonPathUdfs.JsonPath.Set(document.RootElement, "$.A", "[true]", 0);

        Assert.NotNull(value);
        Assert.Equal("""{"A":true}""", value.Value.GetRawText());
    }
}
