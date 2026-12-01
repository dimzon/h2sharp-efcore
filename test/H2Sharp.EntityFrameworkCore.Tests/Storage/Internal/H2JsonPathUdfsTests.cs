#nullable enable
using System.Text;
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
}
