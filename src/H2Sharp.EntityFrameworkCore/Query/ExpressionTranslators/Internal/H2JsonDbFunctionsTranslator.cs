using System.Text.Json;
using H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;
using H2Sharp.EntityFrameworkCore.Storage.Internal;
using H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping;
using static H2Sharp.EntityFrameworkCore.Utilities.Statics;

namespace H2Sharp.EntityFrameworkCore.Query.ExpressionTranslators.Internal;

/// <summary>
///     Translates <see cref="H2JsonDbFunctionsExtensions" /> to the provider's registered JSON
///     functions. H2 2.5 has no jsonb containment or existence operators, so the arguments are
///     passed to the JSON value functions registered on the connection.
/// </summary>
public class H2JsonDbFunctionsTranslator : IMethodCallTranslator
{
    private readonly H2SqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _typeMappingSource;
    private readonly RelationalTypeMapping _jsonTypeMapping;

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public H2JsonDbFunctionsTranslator(
        IRelationalTypeMappingSource typeMappingSource,
        H2SqlExpressionFactory sqlExpressionFactory,
        IModel model)
    {
        _typeMappingSource = typeMappingSource;
        _sqlExpressionFactory = sqlExpressionFactory;
        _jsonTypeMapping = typeMappingSource.FindMapping(typeof(string), "json")!;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public virtual SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        if (method.DeclaringType != typeof(H2JsonDbFunctionsExtensions))
        {
            return null;
        }

        SqlExpression[] args = arguments
            // Skip the useless DbFunctions instance.
            .Skip(1)
            // JSON extensions accept object parameters, so the JSON argument arrives wrapped in
            // a Convert node; a POCO traversal may also carry one.
            .Select(RemoveConvert)
            .ToArray();

        if (!args.Any(a => a.TypeMapping is H2JsonTypeMapping or H2OwnedJsonTypeMapping
                || a is H2JsonTraversalExpression))
        {
            throw new InvalidOperationException("The JSON methods require a JSON parameter and none was found.");
        }

        switch (method.Name)
        {
            case nameof(H2JsonDbFunctionsExtensions.JsonContains):
                return Function(
                    H2JsonPathUdfs.ContainsName,
                    [JsonArgument(args[0]), JsonArgument(args[1])],
                    typeof(bool));

            case nameof(H2JsonDbFunctionsExtensions.JsonContained):
                return Function(
                    H2JsonPathUdfs.ContainedName,
                    [JsonArgument(args[0]), JsonArgument(args[1])],
                    typeof(bool));

            case nameof(H2JsonDbFunctionsExtensions.JsonExists):
                return Function(
                    H2JsonPathUdfs.ExistsName,
                    [JsonArgument(args[0]), _sqlExpressionFactory.ApplyDefaultTypeMapping(args[1])],
                    typeof(bool));

            case nameof(H2JsonDbFunctionsExtensions.JsonExistAny):
                return KeysArgument(args[1]) is { } anyKeys
                    ? Function(
                        H2JsonPathUdfs.ExistsAnyName,
                        [JsonArgument(args[0]), anyKeys],
                        typeof(bool))
                    : null;

            case nameof(H2JsonDbFunctionsExtensions.JsonExistAll):
                return KeysArgument(args[1]) is { } allKeys
                    ? Function(
                        H2JsonPathUdfs.ExistsAllName,
                        [JsonArgument(args[0]), allKeys],
                        typeof(bool))
                    : null;

            case nameof(H2JsonDbFunctionsExtensions.JsonTypeof):
                return Function(H2JsonPathUdfs.TypeofName, [JsonArgument(args[0])], typeof(string));

            default:
                return null;
        }
    }

    private SqlExpression Function(
        string name,
        IReadOnlyList<SqlExpression> arguments,
        Type returnType)
        => _sqlExpressionFactory.Function(
            name,
            arguments,
            nullable: true,
            TrueArrays[arguments.Count],
            returnType,
            _typeMappingSource.FindMapping(returnType));

    /// <summary>
    ///     The JSON functions take a JSON value, not text. A traversal that was built for a text
    ///     read is turned back into its JSON form; a bare constant or parameter is given the JSON
    ///     mapping, which also serializes POCOs and DOM values on the way in.
    /// </summary>
    private SqlExpression JsonArgument(SqlExpression expression)
    {
        if (expression is H2JsonTraversalExpression { ReturnsText: true } traversal)
        {
            expression = new H2JsonTraversalExpression(
                traversal.Expression, traversal.Path, returnsText: false, traversal.Type, traversal.TypeMapping);
        }

        if (expression is H2JsonTraversalExpression
            || expression.TypeMapping is H2JsonTypeMapping or H2OwnedJsonTypeMapping)
        {
            return expression;
        }

        if (expression is SqlConstantExpression or SqlParameterExpression)
        {
            return _sqlExpressionFactory.ApplyTypeMapping(expression, _jsonTypeMapping);
        }

        // A computed text value (a concatenated JSON document, for example) is not a literal:
        // H2 would read CAST(text AS JSON) as a JSON string instead of parsing the document, so
        // the registered parser turns the text into a JSON value first.
        return Function(H2JsonPathUdfs.ParseName, [expression], typeof(string));
    }

    /// <summary>
    ///     The reference operator takes a text array of keys. The engine's functions take the keys
    ///     as one JSON array; a constant array is serialized, and an array built from expressions
    ///     is passed through H2's JSON_ARRAY function.
    /// </summary>
    private SqlExpression? KeysArgument(SqlExpression expression)
    {
        switch (expression)
        {
            case SqlConstantExpression { Value: string[] keys }:
                return JsonConstant(JsonSerializer.Serialize(keys));

            case H2NewArrayExpression array:
            {
                SqlExpression[] elements = array.Expressions
                    .Select(e => _sqlExpressionFactory.ApplyDefaultTypeMapping(e))
                    .ToArray();

                return _sqlExpressionFactory.Function(
                    "JSON_ARRAY",
                    elements,
                    nullable: true,
                    TrueArrays[elements.Length],
                    typeof(string),
                    _jsonTypeMapping);
            }

            default:
                return null;
        }
    }

    private SqlExpression JsonConstant(string json)
        => _sqlExpressionFactory.ApplyTypeMapping(
            _sqlExpressionFactory.Constant(json), _jsonTypeMapping);

    private static SqlExpression RemoveConvert(SqlExpression expression)
    {
        while (expression is SqlUnaryExpression { OperatorType: ExpressionType.Convert or ExpressionType.ConvertChecked } unary)
        {
            expression = unary.Operand;
        }

        return expression;
    }
}
