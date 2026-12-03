using H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;
using H2Sharp.EntityFrameworkCore.Storage.Internal;

// ReSharper disable once CheckNamespace
namespace H2Sharp.EntityFrameworkCore.Query.ExpressionTranslators.Internal;

/// <summary>
///     Translates the geometry members of NetTopologySuite to the registered spatial functions.
/// </summary>
public class H2NetTopologySuiteMemberTranslatorPlugin : IMemberTranslatorPlugin
{
    /// <summary>
    ///     Creates the plugin.
    /// </summary>
    public H2NetTopologySuiteMemberTranslatorPlugin(
        IRelationalTypeMappingSource typeMappingSource,
        ISqlExpressionFactory sqlExpressionFactory)
    {
        Translators = [new H2NetTopologySuiteMemberTranslator(sqlExpressionFactory, typeMappingSource)];
    }

    /// <inheritdoc />
    public virtual IEnumerable<IMemberTranslator> Translators { get; }
}

/// <summary>
///     Translates the geometry members of NetTopologySuite to the registered spatial functions.
/// </summary>
public class H2NetTopologySuiteMemberTranslator : IMemberTranslator
{
    private readonly ISqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    /// <summary>
    ///     Creates the translator.
    /// </summary>
    public H2NetTopologySuiteMemberTranslator(
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource typeMappingSource)
    {
        _sqlExpressionFactory = sqlExpressionFactory;
        _typeMappingSource = typeMappingSource;
    }

    /// <inheritdoc />
    public virtual SqlExpression? Translate(
        SqlExpression? instance,
        MemberInfo member,
        Type returnType,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        var declaringType = member.DeclaringType;

        if (instance is null || !typeof(Geometry).IsAssignableFrom(declaringType))
        {
            return null;
        }

        if (typeof(Point).IsAssignableFrom(declaringType))
        {
            string? coordinateFunction = member.Name switch
            {
                nameof(Point.X) => H2NetTopologySuiteUdfs.X,
                nameof(Point.Y) => H2NetTopologySuiteUdfs.Y,
                nameof(Point.Z) => H2NetTopologySuiteUdfs.Z,
                nameof(Point.M) => H2NetTopologySuiteUdfs.M,
                _ => null
            };

            if (coordinateFunction is not null)
            {
                return Function(coordinateFunction, [instance], typeof(double));
            }
        }

        if (typeof(LineString).IsAssignableFrom(declaringType) && member.Name == "Count")
        {
            return Function(H2NetTopologySuiteUdfs.NumPoints, [instance], typeof(int));
        }

        return member.Name switch
        {
            nameof(Geometry.Area) => Function(H2NetTopologySuiteUdfs.Area, [instance], typeof(double)),
            nameof(Geometry.Boundary) => GeometryFunction(H2NetTopologySuiteUdfs.Boundary, [instance], typeof(Geometry)),
            nameof(Geometry.Centroid) => GeometryFunction(H2NetTopologySuiteUdfs.Centroid, [instance], typeof(Point)),
            nameof(GeometryCollection.Count) => Function(H2NetTopologySuiteUdfs.NumGeometries, [instance], typeof(int)),
            nameof(Geometry.Dimension) => Function(H2NetTopologySuiteUdfs.Dimension, [instance], typeof(Dimension)),
            nameof(LineString.EndPoint) => GeometryFunction(H2NetTopologySuiteUdfs.EndPoint, [instance], typeof(Point)),
            nameof(Geometry.Envelope) => GeometryFunction(H2NetTopologySuiteUdfs.Envelope, [instance], typeof(Geometry)),
            nameof(Polygon.ExteriorRing) => GeometryFunction(
                H2NetTopologySuiteUdfs.ExteriorRing, [instance], typeof(LineString)),
            nameof(Geometry.GeometryType) => Function(H2NetTopologySuiteUdfs.GeometryType, [instance], typeof(string)),
            nameof(LineString.IsClosed) => Function(H2NetTopologySuiteUdfs.IsClosed, [instance], typeof(bool)),
            nameof(Geometry.IsEmpty) => Function(H2NetTopologySuiteUdfs.IsEmpty, [instance], typeof(bool)),
            nameof(LineString.IsRing) => Function(H2NetTopologySuiteUdfs.IsRing, [instance], typeof(bool)),
            nameof(Geometry.IsSimple) => Function(H2NetTopologySuiteUdfs.IsSimple, [instance], typeof(bool)),
            nameof(Geometry.IsValid) => Function(H2NetTopologySuiteUdfs.IsValid, [instance], typeof(bool)),
            nameof(Geometry.Length) => Function(H2NetTopologySuiteUdfs.Length, [instance], typeof(double)),
            nameof(Geometry.NumGeometries) => Function(H2NetTopologySuiteUdfs.NumGeometries, [instance], typeof(int)),
            nameof(Polygon.NumInteriorRings) => Function(
                H2NetTopologySuiteUdfs.NumInteriorRings, [instance], typeof(int)),
            nameof(Geometry.NumPoints) => Function(H2NetTopologySuiteUdfs.NumPoints, [instance], typeof(int)),
            nameof(Geometry.PointOnSurface) => GeometryFunction(
                H2NetTopologySuiteUdfs.PointOnSurface, [instance], typeof(Geometry)),
            nameof(Geometry.InteriorPoint) => GeometryFunction(
                H2NetTopologySuiteUdfs.InteriorPoint, [instance], typeof(Geometry)),
            nameof(Geometry.SRID) => Function(H2NetTopologySuiteUdfs.SRID, [instance], typeof(int)),
            nameof(LineString.StartPoint) => GeometryFunction(
                H2NetTopologySuiteUdfs.StartPoint, [instance], typeof(Point)),
            nameof(Geometry.OgcGeometryType) => Function(
                H2NetTopologySuiteUdfs.OgcGeometryType, [instance], typeof(OgcGeometryType)),
            _ => null
        };

        SqlExpression Function(string name, SqlExpression[] arguments, Type type)
            => _sqlExpressionFactory.Function(
                name,
                arguments,
                nullable: true,
                argumentsPropagateNullability: Enumerable.Repeat(true, arguments.Length).ToArray(),
                type,
                _typeMappingSource.FindMapping(type));

        SqlExpression GeometryFunction(string name, SqlExpression[] arguments, Type type)
            => _sqlExpressionFactory.Function(
                name,
                arguments,
                nullable: true,
                argumentsPropagateNullability: [true],
                type,
                _typeMappingSource.FindMapping(type, "geometry"));
    }
}
