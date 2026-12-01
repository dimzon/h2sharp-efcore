using System.Diagnostics.CodeAnalysis;
using H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;

namespace H2Sharp.EntityFrameworkCore.Query.Internal;

/// <summary>
///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
///     the same compatibility standards as public APIs. It may be changed or removed without notice in
///     any release. You should only use it directly in your code with extreme caution and knowing that
///     doing so can result in application failures when updating to a new Entity Framework Core release.
/// </summary>
public class H2TypeMappingPostprocessor : RelationalTypeMappingPostprocessor
{
    private readonly IModel _model;
    private readonly IRelationalTypeMappingSource _typeMappingSource;
    private readonly ISqlExpressionFactory _sqlExpressionFactory;

    private SelectExpression? currentSelect;

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public H2TypeMappingPostprocessor(
        QueryTranslationPostprocessorDependencies dependencies,
        RelationalQueryTranslationPostprocessorDependencies relationalDependencies,
        RelationalQueryCompilationContext queryCompilationContext)
        : base(dependencies, relationalDependencies, queryCompilationContext)
    {
        _model = queryCompilationContext.Model;
        _typeMappingSource = relationalDependencies.TypeMappingSource;
        _sqlExpressionFactory = relationalDependencies.SqlExpressionFactory;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override bool TryGetInferredTypeMapping(
        string tableAlias,
        string columnName,
        [NotNullWhen(true)] out RelationalTypeMapping? inferredTypeMapping)
    {
        try
        {
            return base.TryGetInferredTypeMapping(tableAlias, columnName, out inferredTypeMapping);
        }
        catch (InvalidOperationException)
        {
            // H2 ignores the length of a character type in comparisons, so an UNNEST column
            // declared without a size and the sized column it is compared with are not a real
            // conflict. EF's inferred-mapping scan treats the two mappings as different; use
            // the column's CLR type to pick the provider mapping and keep the query.
            if (currentSelect is not null)
            {
                foreach (ProjectionExpression projection in currentSelect.Projection)
                {
                    if (projection.Expression is ColumnExpression column
                        && column.TableAlias == tableAlias
                        && column.Name == columnName
                        && _typeMappingSource.FindMapping(column.Type) is { } mapping)
                    {
                        inferredTypeMapping = mapping;
                        return true;
                    }
                }
            }

            throw;
        }
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitExtension(Expression expression)
    {
        if (expression is SelectExpression select)
        {
            SelectExpression? parent = currentSelect;
            currentSelect = select;
            try
            {
                return base.VisitExtension(expression);
            }
            finally
            {
                currentSelect = parent;
            }
        }

        switch (expression)
        {
            case H2UnnestExpression unnestExpression
                when TryGetInferredTypeMapping(unnestExpression.Alias, unnestExpression.ColumnName, out var elementTypeMapping):
            {
                var collectionTypeMapping = _typeMappingSource.FindMapping(unnestExpression.Array.Type, _model, elementTypeMapping);

                if (collectionTypeMapping is null)
                {
                    throw new InvalidOperationException(RelationalStrings.NullTypeMappingInSqlTree(expression.Print()));
                }

                return unnestExpression.Update(
                    _sqlExpressionFactory.ApplyTypeMapping(unnestExpression.Array, collectionTypeMapping));
            }

            default:
                return base.VisitExtension(expression);
        }
    }
}
