using H2Sharp.EntityFrameworkCore.Storage.Internal;
using ExpressionExtensions = Microsoft.EntityFrameworkCore.Query.ExpressionExtensions;

// ReSharper disable once CheckNamespace
namespace H2Sharp.EntityFrameworkCore.Query.ExpressionTranslators.Internal;

/// <summary>
///     Translates the NetTopologySuite methods to the registered spatial functions.
/// </summary>
public class H2NetTopologySuiteMethodCallTranslatorPlugin : IMethodCallTranslatorPlugin
{
    /// <summary>
    ///     Creates the plugin.
    /// </summary>
    public H2NetTopologySuiteMethodCallTranslatorPlugin(
        IRelationalTypeMappingSource typeMappingSource,
        ISqlExpressionFactory sqlExpressionFactory)
    {
        Translators = [new H2NetTopologySuiteMethodTranslator(sqlExpressionFactory, typeMappingSource)];
    }

    /// <inheritdoc />
    public virtual IEnumerable<IMethodCallTranslator> Translators { get; }
}

/// <summary>
///     Translates the NetTopologySuite methods to the registered spatial functions.
/// </summary>
public class H2NetTopologySuiteMethodTranslator : IMethodCallTranslator
{
    private static readonly MethodInfo CollectionItem
        = typeof(GeometryCollection).GetRuntimeProperty("Item")!.GetMethod!;

    private readonly ISqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    /// <summary>
    ///     Creates the translator.
    /// </summary>
    public H2NetTopologySuiteMethodTranslator(
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource typeMappingSource)
    {
        _sqlExpressionFactory = sqlExpressionFactory;
        _typeMappingSource = typeMappingSource;
    }

    /// <inheritdoc />
    public virtual SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
        => method.DeclaringType == typeof(H2NetTopologySuiteDbFunctionsExtensions)
            ? TranslateDbFunction(method, arguments)
            : instance is not null && typeof(Geometry).IsAssignableFrom(method.DeclaringType)
                ? TranslateGeometryMethod(instance, method, arguments)
                : null;

    private SqlExpression? TranslateDbFunction(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments)
        => method.Name switch
        {
            nameof(H2NetTopologySuiteDbFunctionsExtensions.Force2D) => GeometryFunction(
                H2NetTopologySuiteUdfs.Force2D,
                [arguments[1]],
                typeof(Geometry)),

            nameof(H2NetTopologySuiteDbFunctionsExtensions.Distance)
                or nameof(H2NetTopologySuiteDbFunctionsExtensions.DistanceKnn) => Function(
                    H2NetTopologySuiteUdfs.Distance,
                    [arguments[1], arguments[2]],
                    typeof(double)),

            nameof(H2NetTopologySuiteDbFunctionsExtensions.IsWithinDistance) => Function(
                H2NetTopologySuiteUdfs.IsWithinDistance,
                [arguments[1], arguments[2], arguments[3]],
                typeof(bool)),

            _ => null
        };

    private SqlExpression? TranslateGeometryMethod(
        SqlExpression instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments)
    {
        var typeMapping = ExpressionExtensions.InferTypeMapping(
            arguments.Prepend(instance).Where(e => typeof(Geometry).IsAssignableFrom(e.Type)).ToArray());

        instance = _sqlExpressionFactory.ApplyTypeMapping(
            instance,
            _typeMappingSource.FindMapping(instance.Type, typeMapping?.StoreType ?? "geometry"));

        SqlExpression[] mappedArguments = arguments
            .Select(a => _sqlExpressionFactory.ApplyTypeMapping(
                a,
                typeof(Geometry).IsAssignableFrom(a.Type)
                    ? _typeMappingSource.FindMapping(a.Type, typeMapping?.StoreType ?? "geometry")
                    : _typeMappingSource.FindMapping(a.Type)))
            .ToArray();

        if (method == CollectionItem
            || method is { Name: "get_Item", DeclaringType: { } declaringType }
            && typeof(GeometryCollection).IsAssignableFrom(declaringType))
        {
            // A null collection must project NULL, not call the function with a null argument:
            // EF's materializer would try to index the null result.
            RelationalTypeMapping? geometryMapping = _typeMappingSource.FindMapping(method.ReturnType, "geometry");
            return _sqlExpressionFactory.Case(
                [
                    new CaseWhenClause(
                        _sqlExpressionFactory.IsNull(instance),
                        _sqlExpressionFactory.Constant(null, typeof(Geometry), geometryMapping))
                ],
                GeometryFunction(
                    H2NetTopologySuiteUdfs.GetGeometryN,
                    [instance, OneBased(mappedArguments[0])],
                    method.ReturnType));
        }

        return method.Name switch
        {
            nameof(Geometry.AsBinary) => Function(
                H2NetTopologySuiteUdfs.AsBinary, [instance], typeof(byte[])),
            nameof(Geometry.AsText) => Function(
                H2NetTopologySuiteUdfs.AsText, [instance], typeof(string)),
            nameof(Geometry.Buffer) when arguments.Count == 1 => GeometryFunction(
                H2NetTopologySuiteUdfs.Buffer, [instance, mappedArguments[0]], typeof(Geometry)),
            nameof(Geometry.Buffer) when arguments.Count == 2 => GeometryFunction(
                H2NetTopologySuiteUdfs.BufferWithSegments,
                [instance, mappedArguments[0], mappedArguments[1]],
                typeof(Geometry)),
            nameof(Geometry.Contains) => Function(
                H2NetTopologySuiteUdfs.Contains, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.ConvexHull) => GeometryFunction(
                H2NetTopologySuiteUdfs.ConvexHull, [instance], typeof(Geometry)),
            nameof(Geometry.CoveredBy) => Function(
                H2NetTopologySuiteUdfs.CoveredBy, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Covers) => Function(
                H2NetTopologySuiteUdfs.Covers, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Crosses) => Function(
                H2NetTopologySuiteUdfs.Crosses, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Difference) => GeometryFunction(
                H2NetTopologySuiteUdfs.Difference, [instance, mappedArguments[0]], typeof(Geometry)),
            nameof(Geometry.Disjoint) => Function(
                H2NetTopologySuiteUdfs.Disjoint, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Distance) => Function(
                H2NetTopologySuiteUdfs.Distance,
                [instance, mappedArguments[0]],
                typeof(double)),
            nameof(Geometry.EqualsTopologically) => Function(
                H2NetTopologySuiteUdfs.EqualsTopologically, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.GetGeometryN) => GeometryFunction(
                H2NetTopologySuiteUdfs.GetGeometryN,
                [instance, OneBased(mappedArguments[0])],
                typeof(Geometry)),
            nameof(Polygon.GetInteriorRingN) => GeometryFunction(
                H2NetTopologySuiteUdfs.GetInteriorRingN,
                [instance, OneBased(mappedArguments[0])],
                typeof(Geometry)),
            nameof(LineString.GetPointN) => GeometryFunction(
                H2NetTopologySuiteUdfs.GetPointN,
                [instance, OneBased(mappedArguments[0])],
                typeof(Geometry)),
            nameof(Geometry.Intersection) => GeometryFunction(
                H2NetTopologySuiteUdfs.Intersection, [instance, mappedArguments[0]], typeof(Geometry)),
            nameof(Geometry.Intersects) => Function(
                H2NetTopologySuiteUdfs.Intersects, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.IsWithinDistance) => Function(
                H2NetTopologySuiteUdfs.IsWithinDistance,
                [instance, mappedArguments[0], mappedArguments[1]],
                typeof(bool)),
            nameof(Geometry.Normalized) => GeometryFunction(
                H2NetTopologySuiteUdfs.Normalized, [instance], typeof(Geometry)),
            nameof(Geometry.Overlaps) => Function(
                H2NetTopologySuiteUdfs.Overlaps, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Relate) => Function(
                H2NetTopologySuiteUdfs.Relate,
                [instance, mappedArguments[0], mappedArguments[1]],
                typeof(bool)),
            nameof(Geometry.Reverse) => GeometryFunction(
                H2NetTopologySuiteUdfs.Reverse, [instance], typeof(Geometry)),
            nameof(Geometry.SymmetricDifference) => GeometryFunction(
                H2NetTopologySuiteUdfs.SymmetricDifference, [instance, mappedArguments[0]], typeof(Geometry)),
            nameof(Geometry.ToBinary) => Function(
                H2NetTopologySuiteUdfs.AsBinary, [instance], typeof(byte[])),
            nameof(Geometry.ToText) => Function(
                H2NetTopologySuiteUdfs.AsText, [instance], typeof(string)),
            nameof(Geometry.Touches) => Function(
                H2NetTopologySuiteUdfs.Touches, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Within) => Function(
                H2NetTopologySuiteUdfs.Within, [instance, mappedArguments[0]], typeof(bool)),
            nameof(Geometry.Union) when arguments.Count == 0 => GeometryFunction(
                H2NetTopologySuiteUdfs.UnaryUnion, [instance], typeof(Geometry)),
            nameof(Geometry.Union) when arguments.Count == 1 => GeometryFunction(
                H2NetTopologySuiteUdfs.Union, [instance, mappedArguments[0]], typeof(Geometry)),
            _ => null
        };
    }

    private SqlExpression OneBased(SqlExpression argument)
        => argument is SqlConstantExpression constant
            ? _sqlExpressionFactory.Constant(Convert.ToInt32(constant.Value) + 1, constant.TypeMapping)
            : _sqlExpressionFactory.Add(argument, _sqlExpressionFactory.Constant(1));

    private SqlExpression Function(string name, IReadOnlyList<SqlExpression> arguments, Type type)
        => _sqlExpressionFactory.Function(
            name,
            arguments,
            nullable: true,
            argumentsPropagateNullability: Enumerable.Repeat(true, arguments.Count).ToArray(),
            type,
            _typeMappingSource.FindMapping(type));

    private SqlExpression GeometryFunction(string name, IReadOnlyList<SqlExpression> arguments, Type type)
        => _sqlExpressionFactory.Function(
            name,
            arguments,
            nullable: true,
            argumentsPropagateNullability: Enumerable.Repeat(true, arguments.Count).ToArray(),
            type,
            _typeMappingSource.FindMapping(type, "geometry"));
}
