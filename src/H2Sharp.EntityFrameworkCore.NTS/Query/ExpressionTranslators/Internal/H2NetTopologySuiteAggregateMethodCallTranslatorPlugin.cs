using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries.Utilities;
using NetTopologySuite.Operation.Union;
using H2Sharp.EntityFrameworkCore.Storage.Internal;

// ReSharper disable once CheckNamespace
namespace H2Sharp.EntityFrameworkCore.Query.ExpressionTranslators.Internal;

/// <summary>
///     Translates the geometry aggregates supported by the NetTopologySuite functions.
/// </summary>
public class H2NetTopologySuiteAggregateMethodCallTranslatorPlugin : IAggregateMethodCallTranslatorPlugin
{
    /// <summary>
    ///     Creates the H2 geometry aggregate translators.
    /// </summary>
    public H2NetTopologySuiteAggregateMethodCallTranslatorPlugin(
        IRelationalTypeMappingSource typeMappingSource,
        ISqlExpressionFactory sqlExpressionFactory)
    {
        if (sqlExpressionFactory is not H2SqlExpressionFactory h2SqlExpressionFactory)
        {
            throw new ArgumentException($"Must be an {nameof(H2SqlExpressionFactory)}", nameof(sqlExpressionFactory));
        }

        Translators = [new H2NetTopologySuiteAggregateMethodTranslator(h2SqlExpressionFactory, typeMappingSource)];
    }

    /// <inheritdoc />
    public virtual IEnumerable<IAggregateMethodCallTranslator> Translators { get; }
}

/// <summary>
///     Translates the geometry aggregates to the registered spatial aggregates.
/// </summary>
public class H2NetTopologySuiteAggregateMethodTranslator : IAggregateMethodCallTranslator
{
    private static readonly MethodInfo GeometryCombineMethod
        = typeof(GeometryCombiner).GetRuntimeMethod(
            nameof(GeometryCombiner.Combine), [typeof(IEnumerable<Geometry>)])!;

    private static readonly MethodInfo ConvexHullMethod
        = typeof(ConvexHull).GetRuntimeMethod(
            nameof(ConvexHull.Create), [typeof(IEnumerable<Geometry>)])!;

    private static readonly MethodInfo UnionMethod
        = typeof(UnaryUnionOp).GetRuntimeMethod(
            nameof(UnaryUnionOp.Union), [typeof(IEnumerable<Geometry>)])!;

    private static readonly MethodInfo EnvelopeCombineMethod
        = typeof(EnvelopeCombiner).GetRuntimeMethod(
            nameof(EnvelopeCombiner.CombineAsGeometry), [typeof(IEnumerable<Geometry>)])!;

    private readonly H2SqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    /// <summary>
    ///     Creates an H2 geometry aggregate translator.
    /// </summary>
    public H2NetTopologySuiteAggregateMethodTranslator(
        H2SqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource typeMappingSource)
    {
        _sqlExpressionFactory = sqlExpressionFactory;
        _typeMappingSource = typeMappingSource;
    }

    /// <inheritdoc />
    public virtual SqlExpression? Translate(
        MethodInfo method,
        EnumerableExpression source,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        if (source.Selector is not SqlExpression expression)
        {
            return null;
        }

        if (method == ConvexHullMethod)
        {
            return GeometryFunction(
                H2NetTopologySuiteUdfs.ConvexHull,
                [Aggregate(H2NetTopologySuiteUdfs.CollectAggregate, expression, source)],
                typeof(Geometry));
        }

        if (method == EnvelopeCombineMethod)
        {
            // H2 has its own ENVELOPE aggregate; keep it instead of computing the box in .NET.
            return _sqlExpressionFactory.AggregateFunction(
                "ENVELOPE",
                [expression],
                source,
                nullable: true,
                argumentsPropagateNullability: [false],
                typeof(Geometry),
                _typeMappingSource.FindMapping(typeof(Geometry), "geometry"));
        }

        return method switch
        {
            _ when method == UnionMethod => GeometryFunction(
                null, [Aggregate(H2NetTopologySuiteUdfs.UnionAggregate, expression, source)], typeof(Geometry)),
            _ when method == GeometryCombineMethod => GeometryFunction(
                null, [Aggregate(H2NetTopologySuiteUdfs.CollectAggregate, expression, source)], typeof(Geometry)),
            _ => null
        };
    }

    private SqlExpression Aggregate(string name, SqlExpression expression, EnumerableExpression source)
        => _sqlExpressionFactory.AggregateFunction(
            name,
            [expression],
            source,
            nullable: true,
            argumentsPropagateNullability: [false],
            typeof(Geometry),
            _typeMappingSource.FindMapping(typeof(Geometry), "geometry"));

    private SqlExpression GeometryFunction(
        string? name,
        IReadOnlyList<SqlExpression> arguments,
        Type type)
        => name is null
            ? arguments[0]
            : _sqlExpressionFactory.Function(
                name,
                arguments,
                nullable: true,
                argumentsPropagateNullability: [true],
                type,
                _typeMappingSource.FindMapping(type, "geometry"));
}
