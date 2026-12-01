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
    public void ExtractTreatsJsonNullAndMissingPropertyAsSqlNull()
    {
        byte[] jsonNull = Encoding.UTF8.GetBytes("""{"A":null}""");
        byte[] missing = Encoding.UTF8.GetBytes("""{"B":1}""");

        Assert.Null(H2JsonPathUdfs.JsonPath.ExtractText(jsonNull, "A"));
        Assert.Null(H2JsonPathUdfs.JsonPath.ExtractText(missing, "A"));
        Assert.Null(H2JsonPathUdfs.JsonPath.QueryJson(jsonNull, "A"));
        Assert.Null(H2JsonPathUdfs.JsonPath.QueryJson(missing, "A"));
    }

    [Fact]
    public void AnOutOfBoundsArrayIndexIsSqlNull()
    {
        byte[] document = Encoding.UTF8.GetBytes("""[{"Name":"first"}]""");

        Assert.Null(H2JsonPathUdfs.JsonPath.ExtractText(document, "25"));
        Assert.Null(H2JsonPathUdfs.JsonPath.ExtractText(document, "[25]"));
        Assert.Null(H2JsonPathUdfs.JsonPath.QueryJson(document, "25"));
    }

    [Fact]
    public void DecodeBytesReadsTheBase64Value()
    {
        byte[] document = Encoding.UTF8.GetBytes("""{"A":"AQID","B":null}""");

        Assert.Equal([1, 2, 3], H2JsonPathUdfs.JsonPath.DecodeBytes(document, "A"));
        Assert.Null(H2JsonPathUdfs.JsonPath.DecodeBytes(document, "B"));
        Assert.Null(H2JsonPathUdfs.JsonPath.DecodeBytes(document, "Missing"));
    }

    [Fact]
    public void ArrayElementsTextKeepsJsonNullAsSqlNull()
    {
        byte[] document = Encoding.UTF8.GetBytes("""[1,null,"x"]""");

        List<object?[]> rows = H2JsonPathUdfs.JsonPath.ArrayElementsText(document).Rows.ToList();

        Assert.Equal(3, rows.Count);
        Assert.Equal("1", rows[0][0]);
        Assert.Null(rows[1][0]);
        Assert.Equal("x", rows[2][0]);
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
