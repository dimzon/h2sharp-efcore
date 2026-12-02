using H2Sharp.EntityFrameworkCore.Storage.Internal;
using NetTopologySuite.Geometries;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.Storage;

public class H2JsonGeometryWktReaderWriterTest
{
    [Fact]
    public void ReaderAppliesTheSridPrefixInsteadOfTreatingItAsCoordinates()
    {
        Geometry geometry = (Geometry)H2JsonGeometryWktReaderWriter.Instance.FromJsonString(
            "\"SRID=4326;POINT (2 4)\"")!;

        Assert.Equal(4326, geometry.SRID);
        Assert.Equal(2, geometry.Coordinate.X);
        Assert.Equal(4, geometry.Coordinate.Y);
    }
}
