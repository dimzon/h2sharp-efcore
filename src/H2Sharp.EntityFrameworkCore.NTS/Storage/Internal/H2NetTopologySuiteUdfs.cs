using H2Sharp.Data;
using H2Sharp.Data.Extensions;
using H2Sharp.Values;
using NetTopologySuite.Geometries.Utilities;
using NetTopologySuite.IO;
using NetTopologySuite.Operation.Union;
using TypeInfo = H2Sharp.Values.TypeInfo;

namespace H2Sharp.EntityFrameworkCore.Storage.Internal;

/// <summary>
///     The spatial functions behind the NTS translator plugin.
/// </summary>
/// <remarks>
///     H2 2.5 has a GEOMETRY type but no spatial SQL functions (the reference knows only the
///     ENVELOPE aggregate). The provider therefore registers the functions the EF spatial API
///     asks for as .NET functions over NetTopologySuite (ADR-001). A geometry crosses the
///     function boundary as EWKT: H2's geometry value reads as EWKT through GetString, a
///     string parameter assigned to a GEOMETRY column is parsed by H2, and a string result
///     assigned to a GEOMETRY column is parsed there as well.
/// </remarks>
public static class H2NetTopologySuiteUdfs
{
    internal const string Area = "ST_Area";
    internal const string AsBinary = "ST_AsBinary";
    internal const string AsText = "ST_AsText";
    internal const string Boundary = "ST_Boundary";
    internal const string Buffer = "ST_Buffer";
    internal const string BufferWithSegments = "ST_Buffer";
    internal const string Centroid = "ST_Centroid";
    internal const string Contains = "ST_Contains";
    internal const string ConvexHull = "ST_ConvexHull";
    internal const string CoveredBy = "ST_CoveredBy";
    internal const string Covers = "ST_Covers";
    internal const string Crosses = "ST_Crosses";
    internal const string Difference = "ST_Difference";
    internal const string Dimension = "ST_Dimension";
    internal const string Disjoint = "ST_Disjoint";
    internal const string Distance = "ST_Distance";
    internal const string EndPoint = "ST_EndPoint";
    internal const string Envelope = "ST_Envelope";
    internal const string EqualsTopologically = "ST_Equals";
    internal const string ExteriorRing = "ST_ExteriorRing";
    internal const string Force2D = "ST_Force2D";
    internal const string GeometryType = "GeometryType";
    internal const string GetGeometryN = "ST_GeometryN";
    internal const string GetInteriorRingN = "ST_InteriorRingN";
    internal const string GetPointN = "ST_PointN";
    internal const string InteriorPoint = PointOnSurface;
    internal const string Intersection = "ST_Intersection";
    internal const string Intersects = "ST_Intersects";
    internal const string IsClosed = "ST_IsClosed";
    internal const string IsEmpty = "ST_IsEmpty";
    internal const string IsRing = "ST_IsRing";
    internal const string IsSimple = "ST_IsSimple";
    internal const string IsValid = "ST_IsValid";
    internal const string IsWithinDistance = "ST_DWithin";
    internal const string Length = "ST_Length";
    internal const string M = "ST_M";
    internal const string Normalized = "ST_Normalize";
    internal const string NumGeometries = "ST_NumGeometries";
    internal const string NumInteriorRings = "ST_NumInteriorRings";
    internal const string NumPoints = "ST_NumPoints";
    internal const string OgcGeometryType = "____ef_st_ogcgeometrytype";
    internal const string Overlaps = "ST_Overlaps";
    internal const string PointOnSurface = "ST_PointOnSurface";
    internal const string Relate = "ST_Relate";
    internal const string Reverse = "ST_Reverse";
    internal const string SRID = "ST_SRID";
    internal const string StartPoint = "ST_StartPoint";
    internal const string SymmetricDifference = "ST_SymDifference";
    internal const string Touches = "ST_Touches";
    internal const string Union = "ST_Union";
    internal const string UnaryUnion = "ST_UnaryUnion";
    internal const string Within = "ST_Within";
    internal const string X = "ST_X";
    internal const string Y = "ST_Y";
    internal const string Z = "ST_Z";
    internal const string CollectAggregate = "ST_Collect";
    internal const string UnionAggregate = "____ef_st_union_aggregate";
    internal const string ExtentAggregate = "ST_Extent";

    /// <summary>
    ///     Registers the spatial functions on a closed connection.
    /// </summary>
    public static void Register(IH2Extensions extensions)
    {
        extensions.RegisterUdf<string?, double?>(Area, g => Unary(g, x => x.Area), deterministic: true);
        extensions.RegisterUdf<string?, byte[]?>(
            AsBinary, g => UnaryRef(g, x => x.AsBinary()), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            AsText, g => UnaryRef(g, x => x.AsText()), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            Boundary, g => UnaryGeometry(g, x => x.Boundary), deterministic: true);
        extensions.RegisterUdf<string?, double?, string?>(
            Buffer,
            (g, distance) => distance is double value ? UnaryGeometry(g, x => x.Buffer(value)) : null,
            deterministic: true);
        extensions.RegisterUdf<string?, double?, int?, string?>(
            BufferWithSegments,
            (g, distance, segments) => distance is double value
                ? UnaryGeometry(g, x => x.Buffer(value, segments ?? 8))
                : null,
            deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            Centroid, g => UnaryGeometry(g, x => x.Centroid), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Contains, (a, b) => Binary(a, b, (x, y) => x.Contains(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            ConvexHull, g => UnaryGeometry(g, x => x.ConvexHull()), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            CoveredBy, (a, b) => Binary(a, b, (x, y) => x.CoveredBy(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Covers, (a, b) => Binary(a, b, (x, y) => x.Covers(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Crosses, (a, b) => Binary(a, b, (x, y) => x.Crosses(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?, string?>(
            Difference, (a, b) => BinaryGeometry(a, b, (x, y) => x.Difference(y)), deterministic: true);
        extensions.RegisterUdf<string?, int?>(
            Dimension, g => Unary(g, x => (int)x.Dimension), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Disjoint, (a, b) => Binary(a, b, (x, y) => x.Disjoint(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?, double?>(
            Distance, (a, b) => Binary(a, b, (x, y) => x.Distance(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            EndPoint, g => UnaryGeometry(g, x => (x as LineString)?.EndPoint), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            Envelope, g => UnaryGeometry(g, x => x.Envelope), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            EqualsTopologically,
            (a, b) => Binary(a, b, (x, y) => x.EqualsTopologically(y)),
            deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            ExteriorRing, g => UnaryGeometry(g, x => (x as Polygon)?.ExteriorRing), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            Force2D, g => UnaryRef(g, CopyWithoutZ), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            GeometryType, g => UnaryRef(g, x => x.GeometryType), deterministic: true);
        extensions.RegisterUdf<string?, int?, string?>(
            GetGeometryN,
            (g, index) => ReadText(g) is GeometryCollection collection
                && index is int position && position >= 1 && position <= collection.Count
                    ? ToEwkt(collection[position - 1])
                    : null,
            deterministic: true);
        extensions.RegisterUdf<string?, int?, string?>(
            GetInteriorRingN,
            (g, index) => ReadText(g) is Polygon polygon
                && index is int position && position >= 1 && position <= polygon.NumInteriorRings
                    ? ToEwkt(polygon.GetInteriorRingN(position - 1))
                    : null,
            deterministic: true);
        extensions.RegisterUdf<string?, int?, string?>(
            GetPointN,
            (g, index) => ReadText(g) is LineString line
                && index is int position && position >= 1 && position <= line.NumPoints
                    ? ToEwkt(line.GetPointN(position - 1))
                    : null,
            deterministic: true);
        extensions.RegisterUdf<string?, string?, string?>(
            Intersection, (a, b) => BinaryGeometry(a, b, (x, y) => x.Intersection(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Intersects, (a, b) => Binary(a, b, (x, y) => x.Intersects(y)), deterministic: true);
        extensions.RegisterUdf<string?, bool?>(
            IsClosed, g => Unary(g, x => (x as LineString)?.IsClosed ?? false), deterministic: true);
        extensions.RegisterUdf<string?, bool?>(IsEmpty, g => Unary(g, x => x.IsEmpty), deterministic: true);
        extensions.RegisterUdf<string?, bool?>(
            IsRing, g => Unary(g, x => (x as LineString)?.IsRing ?? false), deterministic: true);
        extensions.RegisterUdf<string?, bool?>(IsSimple, g => Unary(g, x => x.IsSimple), deterministic: true);
        extensions.RegisterUdf<string?, bool?>(IsValid, g => Unary(g, x => x.IsValid), deterministic: true);
        extensions.RegisterUdf<string?, string?, double?, bool?>(
            IsWithinDistance,
            (a, b, distance) => distance is double value
                ? Binary(a, b, (x, y) => x.IsWithinDistance(y, value))
                : null,
            deterministic: true);
        extensions.RegisterUdf<string?, double?>(Length, g => Unary(g, x => x.Length), deterministic: true);
        extensions.RegisterUdf<string?, double?>(M, g => Unary(g, x => x.Coordinate.M), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            Normalized, g => UnaryRef(g, NormalizedCopy), deterministic: true);
        extensions.RegisterUdf<string?, int?>(
            NumGeometries, g => Unary(g, x => x.NumGeometries), deterministic: true);
        extensions.RegisterUdf<string?, int?>(
            NumInteriorRings, g => Unary(g, x => (x as Polygon)?.NumInteriorRings ?? 0), deterministic: true);
        extensions.RegisterUdf<string?, int?>(NumPoints, g => Unary(g, x => x.NumPoints), deterministic: true);
        extensions.RegisterUdf<string?, int?>(
            OgcGeometryType, g => Unary(g, x => (int)x.OgcGeometryType), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Overlaps, (a, b) => Binary(a, b, (x, y) => x.Overlaps(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            PointOnSurface, g => UnaryGeometry(g, x => x.PointOnSurface), deterministic: true);
        extensions.RegisterUdf<string?, string?, string?, bool?>(
            Relate, (a, b, pattern) => ReadText(a) is { } x && ReadText(b) is { } y && pattern is not null
                ? x.Relate(y, pattern)
                : null,
            deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            Reverse, g => UnaryGeometry(g, x => x.Reverse()), deterministic: true);
        extensions.RegisterUdf<string?, int?>(SRID, g => Unary(g, x => x.SRID), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            StartPoint, g => UnaryGeometry(g, x => (x as LineString)?.StartPoint), deterministic: true);
        extensions.RegisterUdf<string?, string?, string?>(
            SymmetricDifference,
            (a, b) => BinaryGeometry(a, b, (x, y) => x.SymmetricDifference(y)),
            deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Touches, (a, b) => Binary(a, b, (x, y) => x.Touches(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?, string?>(
            Union, (a, b) => BinaryGeometry(a, b, (x, y) => x.Union(y)), deterministic: true);
        extensions.RegisterUdf<string?, string?>(
            UnaryUnion, g => UnaryGeometry(g, x => UnaryUnionOp.Union(x)), deterministic: true);
        extensions.RegisterUdf<string?, string?, bool?>(
            Within, (a, b) => Binary(a, b, (x, y) => x.Within(y)), deterministic: true);
        extensions.RegisterUdf<string?, double?>(X, g => Unary(g, x => x.Coordinate.X), deterministic: true);
        extensions.RegisterUdf<string?, double?>(Y, g => Unary(g, x => x.Coordinate.Y), deterministic: true);
        extensions.RegisterUdf<string?, double?>(Z, g => Unary(g, x => x.Coordinate.Z), deterministic: true);

        extensions.RegisterAggregate(
            CollectAggregate, new H2GeometryAggregateProvider(H2GeometryAggregateMode.Collect));
        extensions.RegisterAggregate(
            UnionAggregate, new H2GeometryAggregateProvider(H2GeometryAggregateMode.Union));
        extensions.RegisterAggregate(
            ExtentAggregate, new H2GeometryAggregateProvider(H2GeometryAggregateMode.Extent));
    }

    private static T? Unary<T>(string? text, Func<Geometry, T> selector)
        where T : struct
        => ReadText(text) is { } geometry ? selector(geometry) : null;

    private static T? UnaryRef<T>(string? text, Func<Geometry, T> selector)
        where T : class
        => ReadText(text) is { } geometry ? selector(geometry) : null;

    private static string? UnaryGeometry(string? text, Func<Geometry, Geometry?> selector)
        => ToEwkt(ReadText(text) is { } geometry ? selector(geometry) : null);

    private static T? Binary<T>(string? a, string? b, Func<Geometry, Geometry, T> selector)
        where T : struct
        => ReadText(a) is { } left && ReadText(b) is { } right ? selector(left, right) : null;

    private static string? BinaryGeometry(
        string? a,
        string? b,
        Func<Geometry, Geometry, Geometry?> selector)
        => ToEwkt(ReadText(a) is { } left && ReadText(b) is { } right ? selector(left, right) : null);

    internal static Geometry? ReadText(string? text)
    {
        if (text is null)
        {
            return null;
        }

        int srid = 0;
        if (text.StartsWith("SRID=", StringComparison.Ordinal))
        {
            int semicolon = text.IndexOf(';');
            if (semicolon > 5 && int.TryParse(text.AsSpan(5, semicolon - 5), out int parsed))
            {
                srid = parsed;
                text = text[(semicolon + 1)..];
            }
        }

        Geometry geometry = new WKTReader().Read(text);
        geometry.SRID = srid;
        return geometry;
    }

    internal static string? ToEwkt(Geometry? geometry)
        => geometry is null
            ? null
            : geometry.SRID > 0
                ? "SRID=" + geometry.SRID.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + ";" + geometry.AsText()
                : geometry.AsText();

    private static string CopyWithoutZ(Geometry geometry)
    {
        Geometry copy = geometry.Copy();
        foreach (Coordinate coordinate in copy.Coordinates)
        {
            if (coordinate is CoordinateZ z)
            {
                z.Z = double.NaN;
            }
        }

        copy.GeometryChanged();
        return ToEwkt(copy)!;
    }

    private static string NormalizedCopy(Geometry geometry)
    {
        Geometry copy = geometry.Copy();
        copy.Normalize();
        return ToEwkt(copy)!;
    }

    private enum H2GeometryAggregateMode
    {
        Collect,
        Union,
        Extent,
    }

    private sealed class H2GeometryAggregateProvider(H2GeometryAggregateMode mode) : IH2AggregateProvider
    {
        public AggregateOptions Options { get; } = new()
        {
            Deterministic = true,
            InvariantToDuplicates = mode != H2GeometryAggregateMode.Collect,
        };

        public IH2Aggregate CreateAggregate() => new H2GeometryAggregate(mode);
    }

    private sealed class H2GeometryAggregate : IH2Aggregate
    {
        private readonly H2GeometryAggregateMode mode;
        private readonly List<Geometry> geometries = [];

        public H2GeometryAggregate(H2GeometryAggregateMode mode)
            => this.mode = mode;

        public void Init()
        {
        }

        public TypeInfo GetResultType(IReadOnlyList<TypeInfo> inputTypes) => TypeInfo.TypeVarchar;

        public void Accumulate(object? value)
        {
            Geometry? geometry = value switch
            {
                string text => ReadText(text),
                byte[] bytes => new WKBReader { HandleSRID = true }.Read(bytes),
                _ => null
            };

            if (geometry is not null)
            {
                geometries.Add(geometry);
            }
        }

        public object? GetResult()
            => geometries.Count == 0
                ? null
                : ToEwkt(mode switch
                {
                    H2GeometryAggregateMode.Collect => GeometryCombiner.Combine(geometries),
                    H2GeometryAggregateMode.Union => UnaryUnionOp.Union(geometries),
                    H2GeometryAggregateMode.Extent => EnvelopeCombiner.CombineAsGeometry(geometries),
                    _ => throw new ArgumentOutOfRangeException()
                });
    }
}
