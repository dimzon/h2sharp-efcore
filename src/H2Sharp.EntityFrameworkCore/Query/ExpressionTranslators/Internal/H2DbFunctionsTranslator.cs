using H2Sharp.EntityFrameworkCore.Storage.Internal;
using static H2Sharp.EntityFrameworkCore.Utilities.Statics;

namespace H2Sharp.EntityFrameworkCore.Query.ExpressionTranslators.Internal;

/// <summary>
///     Translates the <see cref="H2DbFunctionsExtensions" /> methods that H2 2.5 has no built-in
///     for to the provider's registered functions: reverse, string_to_array, timestamp distance,
///     to_date and to_timestamp.
/// </summary>
public class H2DbFunctionsTranslator : IMethodCallTranslator
{
    private readonly H2SqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public H2DbFunctionsTranslator(
        IRelationalTypeMappingSource typeMappingSource,
        H2SqlExpressionFactory sqlExpressionFactory)
    {
        _typeMappingSource = typeMappingSource;
        _sqlExpressionFactory = sqlExpressionFactory;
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
        if (method.DeclaringType != typeof(H2DbFunctionsExtensions))
        {
            return null;
        }

        SqlExpression[] args = arguments.Skip(1).ToArray();

        switch (method.Name)
        {
            case nameof(H2DbFunctionsExtensions.Reverse):
                return Function(H2DbFunctionUdfs.ReverseName, args, typeof(string));

            case nameof(H2DbFunctionsExtensions.StringToArray) when args.Length == 2:
                return Function(H2DbFunctionUdfs.StringToArrayName, args, typeof(string[]));

            case nameof(H2DbFunctionsExtensions.StringToArray) when args.Length == 3:
                return Function(H2DbFunctionUdfs.StringToArrayNullName, args, typeof(string[]));

            case nameof(H2DbFunctionsExtensions.Distance):
                return method.ReturnType == typeof(int)
                    ? Function(H2DbFunctionUdfs.DistanceDateName, args, typeof(int))
                    : Function(H2DbFunctionUdfs.DistanceName, args, typeof(TimeSpan));

            case nameof(H2DbFunctionsExtensions.ToDate):
                return Function(H2DbFunctionUdfs.ToDateName, args, typeof(DateOnly));

            case nameof(H2DbFunctionsExtensions.ToTimestamp):
                return Function(H2DbFunctionUdfs.ToTimestampName, args, typeof(DateTime));

            default:
                return null;
        }
    }

    private SqlExpression Function(
        string name,
        IReadOnlyList<SqlExpression> arguments,
        Type returnType)
    {
        SqlExpression[] mappedArguments = arguments
            .Select(a => _sqlExpressionFactory.ApplyDefaultTypeMapping(a))
            .ToArray();

        RelationalTypeMapping? typeMapping = returnType == typeof(DateTime)
            ? _typeMappingSource.FindMapping(typeof(DateTime), "timestamp with time zone")
            : _typeMappingSource.FindMapping(returnType);

        return _sqlExpressionFactory.Function(
            name,
            mappedArguments,
            nullable: true,
            TrueArrays[mappedArguments.Length],
            returnType,
            typeMapping);
    }
}
