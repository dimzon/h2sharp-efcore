using System.Linq.Expressions;
using H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace H2Sharp.EntityFrameworkCore.Query.Internal;

/// <summary>
///     H2 2.5 has no LATERAL. A table-valued function whose arguments reference preceding tables
///     in FROM gives the same effect, so APPLY over a trivial subquery wrapping such a function
///     is rewritten into a regular CROSS/LEFT JOIN and its projections are inlined.
/// </summary>
internal sealed class H2ApplyFlatteningExpressionVisitor(ISqlExpressionFactory sqlExpressionFactory) : ExpressionVisitor
{
    private readonly SqlExpression alwaysTrue
        = sqlExpressionFactory.Equal(
            sqlExpressionFactory.ApplyDefaultTypeMapping(sqlExpressionFactory.Constant(true))!,
            sqlExpressionFactory.ApplyDefaultTypeMapping(sqlExpressionFactory.Constant(true))!)!;

    protected override Expression VisitExtension(Expression node)
    {
        if (node is ShapedQueryExpression shapedQuery)
        {
            return shapedQuery
                .UpdateQueryExpression(Visit(shapedQuery.QueryExpression))
                .UpdateShaperExpression(Visit(shapedQuery.ShaperExpression));
        }

        Expression visited = base.VisitExtension(node);
        return visited is SelectExpression select ? TryFlattenApplies(select) : visited;
    }

    private Expression TryFlattenApplies(SelectExpression select)
    {
        List<TableExpressionBase>? newTables = null;
        Dictionary<string, IReadOnlyDictionary<string, SqlExpression>>? inlinedProjections = null;

        for (var i = 0; i < select.Tables.Count; i++)
        {
            if (select.Tables[i] is not JoinExpressionBase { Table: SelectExpression applied } join
                || join is not (CrossApplyExpression or OuterApplyExpression)
                || !IsFlattenable(applied))
            {
                continue;
            }

            newTables ??= [.. select.Tables];
            newTables[i] = join is CrossApplyExpression
                ? new CrossJoinExpression(applied.Tables[0])
                : new LeftJoinExpression(applied.Tables[0], alwaysTrue);

            inlinedProjections ??= [];
            inlinedProjections[applied.Alias!] = applied.Projection.ToDictionary(p => p.Alias, p => p.Expression);
        }

        if (newTables is null)
        {
            return select;
        }

        var inliner = new ProjectionInliningVisitor(inlinedProjections!);
        return select.Update(
            newTables.Select(t => (TableExpressionBase)inliner.Visit(t)).ToList(),
            (SqlExpression?)inliner.Visit(select.Predicate),
            select.GroupBy.Select(g => (SqlExpression)inliner.Visit(g)).ToList(),
            (SqlExpression?)inliner.Visit(select.Having),
            select.Projection.Select(p => (ProjectionExpression)inliner.Visit(p)).ToList(),
            select.Orderings.Select(o => (OrderingExpression)inliner.Visit(o)).ToList(),
            (SqlExpression?)inliner.Visit(select.Offset),
            (SqlExpression?)inliner.Visit(select.Limit));
    }

    private static bool IsFlattenable(SelectExpression select)
        => select is
        {
            Tables: [H2TableValuedFunctionExpression],
            Predicate: null,
            GroupBy: [],
            Having: null,
            Orderings: [],
            Limit: null,
            Offset: null,
            IsDistinct: false
        };

    private sealed class ProjectionInliningVisitor(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, SqlExpression>> inlinedProjections)
        : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
            => node is ColumnExpression column
                && inlinedProjections.TryGetValue(column.TableAlias, out var projections)
                && projections.TryGetValue(column.Name, out SqlExpression? inlined)
                    ? inlined
                    : base.VisitExtension(node);
    }
}
