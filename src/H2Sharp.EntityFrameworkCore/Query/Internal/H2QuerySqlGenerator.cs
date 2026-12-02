using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using H2Sharp.EntityFrameworkCore.Query.Expressions;
using H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;
using H2Sharp.EntityFrameworkCore.Storage.Internal;
using H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping;

namespace H2Sharp.EntityFrameworkCore.Query.Internal;

/// <summary>
///     The default query SQL generator for H2.
/// </summary>
public class H2QuerySqlGenerator : QuerySqlGenerator
{
    private readonly ISqlGenerationHelper _sqlGenerationHelper;
    private readonly IRelationalTypeMappingSource _typeMappingSource;
    private RelationalTypeMapping? _textTypeMapping;

    /// <summary>
    ///     True if null ordering is reversed; otherwise false.
    /// </summary>
    private readonly bool _reverseNullOrderingEnabled;

    /// <inheritdoc />
    public H2QuerySqlGenerator(
        QuerySqlGeneratorDependencies dependencies,
        IRelationalTypeMappingSource typeMappingSource,
        bool reverseNullOrderingEnabled)
        : base(dependencies)
    {
        _sqlGenerationHelper = dependencies.SqlGenerationHelper;
        _typeMappingSource = typeMappingSource;
        _reverseNullOrderingEnabled = reverseNullOrderingEnabled;
    }

    /// <inheritdoc />
    protected override Expression VisitTable(TableExpression tableExpression)
    {
        // The table's alias is written without the AS: SQL allows an alias without it, H2 reads
        // both forms, and the reference H2 2.5 was asked and takes "FROM "Rows" "r"" as readily as
        // "FROM "Rows" AS "r"". Of the two forms the bare one is the shorter, and the engine's
        // parser reads it as well.
        Sql.Append(_sqlGenerationHelper.DelimitIdentifier(tableExpression.Name, tableExpression.Schema));

        if (tableExpression.Alias is { } alias)
        {
            Sql.Append(" ").Append(_sqlGenerationHelper.DelimitIdentifier(alias));
        }

        return tableExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitExtension(Expression extensionExpression)
        => extensionExpression switch
        {
            H2AllExpression e => VisitArrayAll(e),
            H2AnyExpression e => VisitArrayAny(e),
            H2ArrayIndexExpression e => VisitArrayIndex(e),
            H2ArraySliceExpression e => VisitArraySlice(e),
            H2ArrayToStringExpression e => VisitArrayToString(e),
            H2BinaryExpression e => VisitH2Binary(e),
            H2DeleteExpression e => VisitH2Delete(e),
            H2FunctionExpression e => VisitH2Function(e),
            H2ILikeExpression e => VisitILike(e),
            H2JsonTraversalExpression e => VisitJsonPathTraversal(e),
            H2NewArrayExpression e => VisitNewArray(e),
            H2RegexMatchExpression e => VisitRegexMatch(e),
            H2RowValueExpression e => VisitRowValue(e),
            H2UnknownBinaryExpression e => VisitUnknownBinary(e),
            H2TableValuedFunctionExpression e => VisitH2TableValuedFunctionExpression(e),

            _ => base.VisitExtension(extensionExpression)
        };

    /// <inheritdoc />
    protected override void GenerateRootCommand(Expression queryExpression)
    {
        switch (queryExpression)
        {
            case H2DeleteExpression h2DeleteExpression:
                GenerateTagsHeaderComment(h2DeleteExpression.Tags);
                VisitH2Delete(h2DeleteExpression);
                break;

            default:
                base.GenerateRootCommand(queryExpression);
                break;
        }
    }

    /// <inheritdoc />
    protected override void GenerateLimitOffset(SelectExpression selectExpression)
    {
        Check.NotNull(selectExpression, nameof(selectExpression));

        if (selectExpression.Limit is not null)
        {
            Sql.AppendLine().Append("LIMIT ");
            Visit(selectExpression.Limit);
        }

        if (selectExpression.Offset is not null)
        {
            if (selectExpression.Limit is null)
            {
                Sql.AppendLine();
            }
            else
            {
                Sql.Append(" ");
            }

            Sql.Append("OFFSET ");
            Visit(selectExpression.Offset);
        }
    }

    /// <inheritdoc />
    protected override string GetOperator(SqlBinaryExpression e)
        => e.OperatorType switch
        {
            // The strings and the arrays are joined with the functions of H2 2.5, CONCAT and
            // ARRAY_CAT, and the exclusive or is BITXOR: the pipes ("||") and the hash ("#")
            // are not in the grammar of H2 2.5. The three are written in VisitSqlBinary.
            ExpressionType.And when e.Type == typeof(bool) => " AND ",
            ExpressionType.Or when e.Type == typeof(bool) => " OR ",

            _ => base.GetOperator(e)
        };

    private static bool IsNullableArray(SqlExpression expression)
    {
        var elementType = expression.Type.TryGetSequenceType();
        if (elementType is null && expression.TypeMapping is H2ArrayTypeMapping arrayMapping)
        {
            elementType = arrayMapping.ElementTypeMapping?.ClrType;
        }

        return elementType is not null && Nullable.GetUnderlyingType(elementType) is not null;
    }

    /// <inheritdoc />
    protected override Expression VisitOrdering(OrderingExpression ordering)
    {
        var result = base.VisitOrdering(ordering);

        if (_reverseNullOrderingEnabled)
        {
            Sql.Append(ordering.IsAscending ? " NULLS FIRST" : " NULLS LAST");
        }

        return result;
    }

    /// <inheritdoc />
    protected override void GenerateTop(SelectExpression selectExpression)
    {
        // H2 2.5 has no TOP(), see GenerateLimitOffset
    }

    /// <summary>
    ///     A correlated UNNEST is a LATERAL table reference (D-057): it has to be written as
    ///     CROSS JOIN LATERAL after the table it reads from, never as a bare FROM item.
    /// </summary>
    protected override void GenerateFrom(SelectExpression selectExpression)
    {
        var tables = selectExpression.Tables;
        if (tables.Count == 0)
        {
            base.GenerateFrom(selectExpression);
            return;
        }

        Sql.AppendLine().Append("FROM ");
        for (int i = 0; i < tables.Count; i++)
        {
            if (i > 0)
            {
                Sql.AppendLine();
            }

            if (IsCorrelatedTable(tables[i]))
            {
                Sql.Append(i == 0 ? "LATERAL " : "CROSS JOIN LATERAL ");
            }

            Visit(tables[i]);
        }
    }

    private static bool IsCorrelatedTable(TableExpressionBase table)
        => (table is H2UnnestExpression unnest
                && UnnestCorrelationFinder.IsCorrelated(unnest.Array))
            || (table is H2TableValuedFunctionExpression function
                && UnnestCorrelationFinder.IsCorrelated(function))
            || (table is ValuesExpression values
                && UnnestCorrelationFinder.IsCorrelated(values))
            || (table is SelectExpression subquery
                && UnnestCorrelationFinder.IsCorrelated(subquery));

    /// <summary>
    ///     Generates SQL for an inner join, marking a correlated right side as LATERAL (D-057).
    /// </summary>
    protected override Expression VisitInnerJoin(InnerJoinExpression innerJoinExpression)
    {
        if (!IsCorrelatedTable(innerJoinExpression.Table))
        {
            return base.VisitInnerJoin(innerJoinExpression);
        }

        Sql.Append("INNER JOIN LATERAL ");
        Visit(innerJoinExpression.Table);
        Sql.Append(" ON ");
        Visit(innerJoinExpression.JoinPredicate);
        return innerJoinExpression;
    }

    /// <summary>
    ///     Generates SQL for a left join, marking a correlated right side as LATERAL (D-057).
    /// </summary>
    protected override Expression VisitLeftJoin(LeftJoinExpression leftJoinExpression)
    {
        if (!IsCorrelatedTable(leftJoinExpression.Table))
        {
            return base.VisitLeftJoin(leftJoinExpression);
        }

        Sql.Append("LEFT JOIN LATERAL ");
        Visit(leftJoinExpression.Table);
        Sql.Append(" ON ");
        Visit(leftJoinExpression.JoinPredicate);
        return leftJoinExpression;
    }

    /// <summary>
    ///     Generates SQL for a cross join, marking a correlated right side as LATERAL (D-057).
    /// </summary>
    protected override Expression VisitCrossJoin(CrossJoinExpression crossJoinExpression)
    {
        if (!IsCorrelatedTable(crossJoinExpression.Table))
        {
            return base.VisitCrossJoin(crossJoinExpression);
        }

        Sql.Append("CROSS JOIN LATERAL ");
        Visit(crossJoinExpression.Table);
        return crossJoinExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitCrossApply(CrossApplyExpression crossApplyExpression)
    {
        // D-057: the engine now accepts a correlated derived table after LATERAL.
        Sql.Append("CROSS JOIN LATERAL ");
        Visit(crossApplyExpression.Table);
        return crossApplyExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitOuterApply(OuterApplyExpression outerApplyExpression)
    {
        // D-057: LEFT JOIN LATERAL keeps the outer row when the correlated query is empty.
        Sql.Append("LEFT JOIN LATERAL ");
        Visit(outerApplyExpression.Table);
        Sql.Append(" ON TRUE");
        return outerApplyExpression;
    }

    /// <inheritdoc />
    protected override Expression VisitSqlBinary(SqlBinaryExpression binary)
    {
        switch (binary.OperatorType)
        {
            case ExpressionType.Equal
                when IsNullableArray(binary.Left) || IsNullableArray(binary.Right):
                // C# SequenceEqual treats NULL elements as equal; H2's "=" yields UNKNOWN when
                // either array contains NULL, and the row disappears from WHERE.
                Visit(binary.Left);
                Sql.Append(" IS NOT DISTINCT FROM ");
                Visit(binary.Right);
                return binary;

            case ExpressionType.Add when binary.Type == typeof(string):
                // The strings are joined with CONCAT, the function H2 2.5 has. The pipes
                // ("a || b") mean something else: they make the whole result NULL when
                // one of the parts is NULL, while CONCAT ignores the NULL parts. The reference H2
                // 2.5 was asked about both: CONCAT('a', NULL) is 'a', and 'a' || NULL is NULL.
                Sql.Append("CONCAT(");
                Visit(binary.Left);
                Sql.Append(", ");
                Visit(binary.Right);
                Sql.Append(")");
                return binary;

            case ExpressionType.Add
                when binary.Left.TypeMapping is H2ArrayTypeMapping && binary.Right.TypeMapping is H2ArrayTypeMapping:
                // Use H2's ARRAY_CAT for array concatenation.
                Sql.Append("ARRAY_CAT(");
                Visit(binary.Left);
                Sql.Append(", ");
                Visit(binary.Right);
                Sql.Append(")");
                return binary;

            case ExpressionType.ExclusiveOr
                when binary.Type == typeof(bool) || Nullable.GetUnderlyingType(binary.Type) == typeof(bool):
                // H2 2.5 has no boolean "^": the reference rejects it. Boolean operands cast to
                // 1/0, so the engine's own BITXOR gives the same three-valued result; comparing
                // with 1 turns the integer back into a predicate.
                Sql.Append("BITXOR(CAST(");
                Visit(binary.Left);
                Sql.Append(" AS integer), CAST(");
                Visit(binary.Right);
                Sql.Append(" AS integer)) = 1");
                return binary;

            case ExpressionType.ExclusiveOr
                when binary.Type != typeof(bool) && Nullable.GetUnderlyingType(binary.Type) != typeof(bool):
                // The exclusive or is BITXOR, the function H2 2.5 has. The hash ("a # b") is
                // not in the grammar of H2 2.5.
                Sql.Append("BITXOR(");
                Visit(binary.Left);
                Sql.Append(", ");
                Visit(binary.Right);
                Sql.Append(")");
                return binary;

            case ExpressionType.And when binary.Type != typeof(bool):
                // H2 2.5 has no "&": the reference reads the BITAND function instead.
                Sql.Append("BITAND(");
                Visit(binary.Left);
                Sql.Append(", ");
                Visit(binary.Right);
                Sql.Append(")");
                return binary;

            case ExpressionType.Or when binary.Type != typeof(bool):
                // H2 2.5 has no "|": the reference reads the BITOR function instead.
                Sql.Append("BITOR(");
                Visit(binary.Left);
                Sql.Append(", ");
                Visit(binary.Right);
                Sql.Append(")");
                return binary;

            case ExpressionType.Equal or ExpressionType.NotEqual
                when binary.Left is ExistsExpression || binary.Right is ExistsExpression:
                // H2 2.5 reads EXISTS as a predicate, not as an operand of a comparison:
                // "EXISTS (...) = EXISTS (...)" is a syntax error until each side is wrapped
                // in parentheses. The comparison itself is valid once they are.
                VisitExistsOperand(binary.Left);
                Sql.Append(binary.OperatorType == ExpressionType.Equal ? " = " : " <> ");
                VisitExistsOperand(binary.Right);
                return binary;

            case ExpressionType.Subtract
                when binary.Left.Type.UnwrapNullableType() == typeof(DateTime)
                && binary.Right.Type.UnwrapNullableType() == typeof(DateTime):
                // H2 needs both operands of TIMESTAMP subtraction to be timestamps. EF writes
                // the DateTime constant/parameter without a CAST, and the engine then reads it
                // as UNKNOWN and refuses "TIMESTAMP - UNKNOWN".
                {
                    if (binary.Left.TypeMapping is not null
                        && binary.Right.TypeMapping is not null
                        && binary.Left is not SqlParameterExpression
                        && binary.Right is not SqlParameterExpression)
                    {
                        return base.VisitSqlBinary(binary);
                    }

                    string timestampStoreType = binary.Left.TypeMapping?.StoreType ?? "timestamp";
                    Sql.Append("CAST(");
                    Visit(binary.Left);
                    Sql.Append(" AS ").Append(timestampStoreType).Append(") - CAST(");
                    Visit(binary.Right);
                    Sql.Append(" AS ").Append(timestampStoreType).Append(")");
                    return binary;
                }

            case ExpressionType.ArrayIndex:
                return VisitArrayIndex(binary);

            default:
                return base.VisitSqlBinary(binary);
        }
    }

    private void VisitExistsOperand(SqlExpression expression)
    {
        if (expression is ExistsExpression)
        {
            Sql.Append("(");
            Visit(expression);
            Sql.Append(")");
            return;
        }

        Visit(expression);
    }

    // NonQueryConvertingExpressionVisitor converts the relational DeleteExpression to H2DeleteExpression, so we should never
    // get here
    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitDelete(DeleteExpression deleteExpression)
        => throw new InvalidOperationException("Inconceivable!");

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    /// <remarks>
    ///     H2's EXTRACT is a syntax and not a call of a function: EXTRACT(field FROM value). The
    ///     reference refuses the call -- "SELECT extract('epoch', x)" answers "expected "FROM"" --
    ///     and takes the syntax with the field in single quotes as well as with a bare word.
    /// </remarks>
    protected override Expression VisitSqlFunction(SqlFunctionExpression expression)
    {
        if (expression.Name.Equals("extract", StringComparison.OrdinalIgnoreCase)
            && expression.Arguments is { Count: 2 })
        {
            Sql.Append("EXTRACT(");
            Visit(expression.Arguments[0]);
            Sql.Append(" FROM ");
            Visit(expression.Arguments[1]);
            Sql.Append(")");

            return expression;
        }

        return base.VisitSqlFunction(expression);
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitH2Delete(H2DeleteExpression h2DeleteExpression)
    {
        Sql.Append("DELETE FROM ");
        Visit(h2DeleteExpression.Table);

        if (h2DeleteExpression.FromItems.Count > 0)
        {
            throw new NotSupportedException(
                "H2 2.5 cannot delete with other tables in the statement: the USING clause is PostgreSQL's, "
                + "and the reference rejects it. Restate the delete with a predicate over a subquery instead.");
        }

        if (h2DeleteExpression.Predicate != null)
        {
            Sql.AppendLine().Append("WHERE ");
            Visit(h2DeleteExpression.Predicate);
        }

        return h2DeleteExpression;
    }

    /// <summary>Generates an UPDATE statement.</summary>
    protected override Expression VisitUpdate(UpdateExpression updateExpression)
    {
        var selectExpression = updateExpression.SelectExpression;

        if (selectExpression.Offset != null
            || selectExpression.Limit != null
            || selectExpression.Having != null
            || selectExpression.Orderings.Count != 0
            || selectExpression.GroupBy.Count != 0
            || selectExpression.Projection.Count != 0)
        {
            throw new InvalidOperationException(
                RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(
                    nameof(EntityFrameworkQueryableExtensions.ExecuteUpdate)));
        }

        // H2 2.5 has no UPDATE ... FROM: the reference rejects the clause. A source that needs a
        // second table arrives from EF as the target joined on its key to the original query, and
        // that shape is written as MERGE ... USING, which H2 reads.
        TableExpression targetTable = ResolveTargetTable(updateExpression, selectExpression);
        bool splitTarget = false;
        if (!TargetCoversSetters(updateExpression, targetTable))
        {
            // Entity splitting: EF pushes the entity root into an outer query, while the
            // setters belong to another table of the split. The target is the table of the
            // source query that owns every setter column.
            TableExpression? byColumns = FindTargetByColumns(selectExpression, updateExpression);
            if (byColumns is not null)
            {
                targetTable = byColumns;
                splitTarget = true;
            }
        }

        List<TableExpressionBase> sources = [];
        List<SqlExpression> predicates = [];
        foreach (TableExpressionBase source in selectExpression.Tables)
        {
            CollectMergeTables(source, sources, predicates);
        }

        if (selectExpression.Predicate is not null)
        {
            predicates.Add(selectExpression.Predicate);
        }

        if (splitTarget)
        {
            for (int i = 0; i < predicates.Count; i++)
            {
                predicates[i] = RewriteColumnAlias(
                    predicates[i], updateExpression.Table.Alias, targetTable.Alias);
            }
        }

        sources.RemoveAll(source => splitTarget
            ? source is TableExpression && source.Alias == updateExpression.Table.Alias
            : source.Alias == targetTable.Alias);

        if (sources.Count == 0)
        {
            Sql.Append("UPDATE ");
            Visit(updateExpression.Table);
            Sql.AppendLine();
            Sql.Append("SET ");
            Sql.Append(
                $"{_sqlGenerationHelper.DelimitIdentifier(updateExpression.ColumnValueSetters[0].Column.Name)} = ");
            Visit(updateExpression.ColumnValueSetters[0].Value);
            using (Sql.Indent())
            {
                foreach (var columnValueSetter in updateExpression.ColumnValueSetters.Skip(1))
                {
                    Sql.AppendLine(",");
                    Sql.Append($"{_sqlGenerationHelper.DelimitIdentifier(columnValueSetter.Column.Name)} = ");
                    Visit(columnValueSetter.Value);
                }
            }

            if (selectExpression.Predicate != null)
            {
                Sql.AppendLine().Append("WHERE ");
                Visit(selectExpression.Predicate);
            }

            return updateExpression;
        }

        if (sources is [SelectExpression sourceSelect]
            && sourceSelect.Orderings.Count == 0
            && sourceSelect.Limit is null
            && sourceSelect.Offset is null)
        {
            sourceSelect.ApplyDistinct();
        }

        AppendMergeUpdate(updateExpression, targetTable, sources, predicates);
        return updateExpression;
    }

    private void AppendMergeUpdate(
        UpdateExpression updateExpression,
        TableExpression target,
        IReadOnlyList<TableExpressionBase> sources,
        IReadOnlyList<SqlExpression> predicates)
    {
        Sql.Append("MERGE INTO ");
        Visit(target);
        Sql.AppendLine().Append("USING ");
        AppendMergeSource(sources);

        Sql.AppendLine().Append("ON ");
        if (predicates.Count == 0)
        {
            Sql.Append("TRUE");
        }
        else
        {
            for (int i = 0; i < predicates.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(" AND ");
                }

                Visit(predicates[i]);
            }
        }

        Sql.AppendLine();
        Sql.Append("WHEN MATCHED THEN UPDATE");
        Sql.AppendLine();
        Sql.Append("SET ");
        Sql.Append(
            $"{_sqlGenerationHelper.DelimitIdentifier(updateExpression.ColumnValueSetters[0].Column.Name)} = ");
        Visit(updateExpression.ColumnValueSetters[0].Value);
        using (Sql.Indent())
        {
            foreach (ColumnValueSetter setter in updateExpression.ColumnValueSetters.Skip(1))
            {
                Sql.AppendLine(",");
                Sql.Append($"{_sqlGenerationHelper.DelimitIdentifier(setter.Column.Name)} = ");
                Visit(setter.Value);
            }
        }
    }

    private void AppendMergeSource(IReadOnlyList<TableExpressionBase> sources)
    {
        bool first = true;
        foreach (TableExpressionBase source in sources)
        {
            if (!first)
            {
                Sql.AppendLine().Append("CROSS JOIN ");
            }

            Visit(source);
            first = false;
        }
    }

    private static TableExpression ResolveTargetTable(
        UpdateExpression updateExpression, SelectExpression selectExpression)
    {
        string? alias = updateExpression.ColumnValueSetters
            .Select(setter => setter.Column.TableAlias)
            .FirstOrDefault(tableAlias => tableAlias is not null);
        if (alias is null)
        {
            return updateExpression.Table;
        }

        List<TableExpressionBase> tables = [];
        List<SqlExpression> predicates = [];
        foreach (TableExpressionBase source in selectExpression.Tables)
        {
            CollectMergeTables(source, tables, predicates);
        }

        return tables.OfType<TableExpression>()
            .FirstOrDefault(table => table.Alias == alias) ?? updateExpression.Table;
    }

    private static bool TargetCoversSetters(UpdateExpression updateExpression, TableExpression target)
        => updateExpression.ColumnValueSetters.All(setter => target.Table.Columns
            .Any(column => column.Name.Equals(setter.Column.Name, StringComparison.OrdinalIgnoreCase)));

    private static TableExpression? FindTargetByColumns(
        SelectExpression selectExpression, UpdateExpression updateExpression)
    {
        List<TableExpression> candidates = [];
        foreach (TableExpressionBase source in selectExpression.Tables)
        {
            CollectTableExpressions(source, candidates);
        }

        HashSet<string> setterColumns = new(
            updateExpression.ColumnValueSetters.Select(setter => setter.Column.Name),
            StringComparer.OrdinalIgnoreCase);
        string? setterAlias = updateExpression.ColumnValueSetters
            .Select(setter => setter.Column.TableAlias)
            .FirstOrDefault(alias => alias is not null);

        bool Covers(TableExpression candidate)
            => setterColumns.All(setterColumn => candidate.Table.Columns
                .Any(column => column.Name.Equals(setterColumn, StringComparison.OrdinalIgnoreCase)));

        return candidates.FirstOrDefault(candidate => candidate.Alias == setterAlias && Covers(candidate))
            ?? candidates.FirstOrDefault(Covers);
    }

    private static void CollectTableExpressions(
        TableExpressionBase source, List<TableExpression> tables)
    {
        switch (source)
        {
            case TableExpression table:
                tables.Add(table);
                break;
            case SelectExpression select:
                foreach (TableExpressionBase nested in select.Tables)
                {
                    CollectTableExpressions(nested, tables);
                }

                break;
            case JoinExpressionBase join:
                CollectTableExpressions(join.Table, tables);
                break;
        }
    }

    private static SqlExpression RewriteColumnAlias(
        SqlExpression expression, string from, string to)
        => (SqlExpression)new ColumnAliasRewriter(from, to).Visit(expression)!;

    private sealed class ColumnAliasRewriter(string from, string to) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
            => node is ColumnExpression column && column.TableAlias == from
                ? new ColumnExpression(column.Name, to, column.Type, column.TypeMapping, column.IsNullable)
                : base.VisitExtension(node);
    }

    private static void CollectMergeTables(
        TableExpressionBase source,
        List<TableExpressionBase> tables,
        List<SqlExpression> predicates)
    {
        switch (source)
        {
            case TableExpression or SelectExpression or FromSqlExpression or SetOperationBase:
                tables.Add(source);
                break;
            case CrossJoinExpression cross:
                CollectMergeTables(cross.Table, tables, predicates);
                break;
            case InnerJoinExpression join:
                CollectMergeTables(join.Table, tables, predicates);
                predicates.Add(join.JoinPredicate);
                break;
            default:
                throw UnsupportedUpdateSource();
        }
    }

    private static NotSupportedException UnsupportedUpdateSource()
        => new(
            "H2 2.5 cannot update from another table: the FROM clause is PostgreSQL's, and the "
            + "reference rejects it.");

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitNewArray(H2NewArrayExpression h2NewArrayExpression)
    {
        Debug.Assert(h2NewArrayExpression.TypeMapping is not null);

        Sql.Append("ARRAY[");
        var first = true;
        foreach (var initializer in h2NewArrayExpression.Expressions)
        {
            if (!first)
            {
                Sql.Append(",");
            }

            first = false;
            // A bare parameter has no type H2 can infer inside ARRAY[...]: the reference
            // reports "Unknown data type: ?" until the element is cast to its store type.
            if (initializer is SqlParameterExpression { TypeMapping: { } parameterMapping })
            {
                Sql.Append("CAST(");
                Visit(initializer);
                Sql.Append(" AS ").Append(parameterMapping.StoreType).Append(")");
            }
            else
            {
                Visit(initializer);
            }
        }

        Sql.Append("]");

        // No cast after the brackets: H2 2.5 says what the array holds without one
        // ("ARRAY[1,2]" is enough), and it has no such cast: the type of the array
        // follows from the elements and from the place the array stands in.
        return h2NewArrayExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitH2Binary(H2BinaryExpression binaryExpression)
    {
        Check.NotNull(binaryExpression, nameof(binaryExpression));
        // These inherited nodes describe PostgreSQL's array, network, range, text-search,
        // JSON-key and KNN operators. H2 equivalents must use their own translations.
        throw new NotSupportedException(
            $"H2 2.5 has no SQL form for the inherited '{binaryExpression.OperatorType}' operator.");
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitArrayIndex(SqlBinaryExpression expression)
    {
        Visit(expression.Left);
        Sql.Append("[");
        Visit(expression.Right);
        Sql.Append("]");
        return expression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitSqlUnary(SqlUnaryExpression sqlUnaryExpression)
    {
        Debug.Assert(sqlUnaryExpression.TypeMapping is not null);
        Debug.Assert(sqlUnaryExpression.Operand.TypeMapping is not null);

        switch (sqlUnaryExpression.OperatorType)
        {
            case ExpressionType.Convert:
            {
                // Use standard CAST with H2 type names. The reference also accepts x::y.
                Sql.Append("CAST(");
                Visit(sqlUnaryExpression.Operand);
                Sql.Append(" AS ");
                Sql.Append(sqlUnaryExpression.TypeMapping.StoreType);
                Sql.Append(")");
                return sqlUnaryExpression;
            }

            // NOT over expression types which have fancy embedded negation
            case ExpressionType.Not
                when sqlUnaryExpression.Type == typeof(bool):
            {
                switch (sqlUnaryExpression.Operand)
                {
                    case H2RegexMatchExpression regexMatch:
                        VisitRegexMatch(regexMatch, negated: true);
                        return sqlUnaryExpression;

                    case H2ILikeExpression iLike:
                        VisitILike(iLike, negated: true);
                        return sqlUnaryExpression;
                }

                break;
            }
        }

        return base.VisitSqlUnary(sqlUnaryExpression);
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override void GenerateSetOperationOperand(SetOperationBase setOperation, SelectExpression operand)
    {
        // The operands of a set operation are written in parentheses when they carry their own
        // ORDER BY or LIMIT
        if (operand.Orderings.Count > 0 || operand.Limit is not null)
        {
            Sql.AppendLine("(");
            using (Sql.Indent())
            {
                Visit(operand);
            }

            Sql.AppendLine().Append(")");
            return;
        }

        base.GenerateSetOperationOperand(setOperation, operand);
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitCollate(CollateExpression collateExpression)
    {
        Check.NotNull(collateExpression, nameof(collateExpression));

        Visit(collateExpression.Operand);

        // H2 2.5 has no collation of an expression: the reference reads "COLLATE" only in the
        // compatibility mode.
        throw new NotSupportedException(
            "H2 2.5 has no collation of an expression, so it cannot be written as SQL.");
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override bool TryGenerateWithoutWrappingSelect(SelectExpression selectExpression)
        // H2 2.5 supports VALUES as a top-level statement - and directly under set operations.
        // However, when on the left side of a set operation, we need the column coming out of VALUES to be named, so we need the wrapping
        // SELECT for that.
        => selectExpression.Tables is not [ValuesExpression]
            && base.TryGenerateWithoutWrappingSelect(selectExpression);

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override void GenerateSetOperation(SetOperationBase setOperation)
    {
        GenerateSetOperationOperand(setOperation, setOperation.Source1);

        Sql
            .AppendLine()
            .Append(
                setOperation switch
                {
                    ExceptExpression => "EXCEPT",
                    IntersectExpression => "INTERSECT",
                    UnionExpression => "UNION",
                    _ => throw new InvalidOperationException(CoreStrings.UnknownEntity("SetOperationType"))
                })
            .AppendLine(setOperation.IsDistinct ? string.Empty : " ALL");

        // For ValuesExpression, we can remove its wrapping SelectExpression but only if on the right side of a set operation, since on
        // the left side we need the column name to be specified.
        if (setOperation.Source2 is
            {
                Tables: [ValuesExpression valuesExpression],
                Offset: null,
                Limit: null,
                IsDistinct: false,
                Predicate: null,
                Having: null,
                Orderings.Count: 0,
                GroupBy.Count: 0,
            } rightSelectExpression
            && rightSelectExpression.Projection.Count == valuesExpression.ColumnNames.Count
            && rightSelectExpression.Projection.Select(
                    (pe, index) => pe.Expression is ColumnExpression column
                        && column.Name == valuesExpression.ColumnNames[index])
                .All(e => e))
        {
            GenerateValues(valuesExpression);
        }
        else
        {
            GenerateSetOperationOperand(setOperation, setOperation.Source2);
        }
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitValues(ValuesExpression valuesExpression)
    {
        base.VisitValues(valuesExpression);

        // H2 2.5 supports setting the projects column names: FROM (VALUES (1), (2)) AS v(foo)
        Sql.Append("(");

        for (var i = 0; i < valuesExpression.ColumnNames.Count; i++)
        {
            if (i > 0)
            {
                Sql.Append(", ");
            }

            Sql.Append(_sqlGenerationHelper.DelimitIdentifier(valuesExpression.ColumnNames[i]));
        }

        Sql.Append(")");

        return valuesExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override void GenerateValues(ValuesExpression valuesExpression)
    {
        if (valuesExpression.RowValues is null)
        {
            throw new UnreachableException();
        }

        if (valuesExpression.RowValues.Count == 0)
        {
            throw new InvalidOperationException(RelationalStrings.EmptyCollectionNotSupportedAsInlineQueryRoot);
        }

        // H2 2.5 supports providing the names of columns projected out of VALUES: (VALUES (1, 3), (2, 4)) AS x(a, b).
        // But since other databases sometimes don't, the default relational implementation is complex, involving a SELECT for the first row
        // and a UNION All on the rest. Override to do the nice simple thing.
        var rowValues = valuesExpression.RowValues;

        Sql.Append("VALUES ");

        for (var i = 0; i < rowValues.Count; i++)
        {
            // TODO: Do we want newlines here?
            if (i > 0)
            {
                Sql.Append(", ");
            }

            Visit(valuesExpression.RowValues[i]);
        }
    }

    #region Provider-specific expression types

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitArrayAll(H2AllExpression expression)
    {
        Visit(expression.Item);

        Sql
            .Append(" ")
            .Append(
                expression.OperatorType switch
                {
                    H2AllOperatorType.Like => "LIKE",
                    H2AllOperatorType.ILike => "ILIKE",
                    _ => throw new ArgumentOutOfRangeException($"Unhandled operator type: {expression.OperatorType}")
                })
            .Append(" ALL (");

        Visit(expression.Array);

        Sql.Append(")");

        return expression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitArrayAny(H2AnyExpression expression)
    {
        Visit(expression.Item);

        Sql
            .Append(" ")
            .Append(
                expression.OperatorType switch
                {
                    H2AnyOperatorType.Equal => "=",
                    H2AnyOperatorType.Like => "LIKE",
                    H2AnyOperatorType.ILike => "ILIKE",
                    _ => throw new ArgumentOutOfRangeException($"Unhandled operator type: {expression.OperatorType}")
                })
            .Append(" ANY (");

        Visit(expression.Array);

        Sql.Append(")");

        return expression;
    }

    /// <summary>
    ///     Produces SQL array index expression (e.g. arr[1]).
    /// </summary>
    protected virtual Expression VisitArrayIndex(H2ArrayIndexExpression expression)
    {
        var requiresParentheses = RequiresParentheses(expression, expression.Array);

        if (requiresParentheses)
        {
            Sql.Append("(");
        }

        Visit(expression.Array);

        if (requiresParentheses)
        {
            Sql.Append(")");
        }

        Sql.Append("[");
        Visit(expression.Index);
        Sql.Append("]");
        return expression;
    }

    /// <summary>
    ///     Produces SQL for joining an array into a string.
    /// </summary>
    /// <remarks>
    ///     H2 2.5 has no ARRAY_TO_STRING, so the join is written as a scalar subquery over
    ///     the correlated LATERAL UNNEST (D-057). LISTAGG preserves the array order via
    ///     WITH ORDINALITY, and the empty-array result is COALESCEd to an empty string.
    /// </remarks>
    protected virtual Expression VisitArrayToString(H2ArrayToStringExpression expression)
    {
        Sql.Append("(SELECT COALESCE(LISTAGG(COALESCE(CAST(");
        Sql.Append(_sqlGenerationHelper.DelimitIdentifier("value"));
        Sql.Append(" AS VARCHAR), ''), COALESCE(");
        Visit(expression.Delimiter);
        Sql.Append(", '')) WITHIN GROUP (ORDER BY ");
        Sql.Append(_sqlGenerationHelper.DelimitIdentifier("ordinality"));
        Sql.Append("), '') FROM LATERAL UNNEST(");
        Visit(expression.Array);
        Sql.Append(") WITH ORDINALITY ");
        Sql.Append(_sqlGenerationHelper.DelimitIdentifier("____ef_array"));
        Sql.Append("(").Append(_sqlGenerationHelper.DelimitIdentifier("value")).Append(", ");
        Sql.Append(_sqlGenerationHelper.DelimitIdentifier("ordinality")).Append("))");
        return expression;
    }

    /// <summary>
    ///     Produces SQL array slice expression (e.g. arr[1:2]).
    /// </summary>
    protected virtual Expression VisitArraySlice(H2ArraySliceExpression expression)
    {
        // H2 returns NULL for out-of-range slice bounds, while LINQ Skip/Take truncate
        // the requested range or return an empty array. Clamp the bounds and handle empties.
        Sql.Append("CASE WHEN ");
        Lower();
        Sql.Append(" > ");
        Upper();
        Sql.Append(" THEN ARRAY[] ELSE ");
        Sql.Append("ARRAY_SLICE(");
        Visit(expression.Array);
        Sql.Append(", ");
        Lower();
        Sql.Append(", ");
        Upper();
        Sql.Append(") END");
        return expression;

        void Lower()
        {
            if (expression.LowerBound is null)
            {
                Sql.Append("1");
            }
            else
            {
                Sql.Append("GREATEST(1, ");
                Visit(expression.LowerBound);
                Sql.Append(")");
            }
        }

        void Upper()
        {
            if (expression.UpperBound is not null)
            {
                Sql.Append("LEAST(");
                Visit(expression.UpperBound);
                Sql.Append(", ");
            }
            Sql.Append("CARDINALITY(");
            Visit(expression.Array);
            Sql.Append(")");
            if (expression.UpperBound is not null)
            {
                Sql.Append(")");
            }
        }
    }

    /// <summary>
    ///     Produces SQL for the regex matching of H2 2.5.
    /// </summary>
    /// <remarks>
    ///     The functions of H2 2.5 are in the frozen documentation of the engine:
    ///     <c>../h2sharp/docs/functions.html</c>.
    /// </remarks>
    protected virtual Expression VisitRegexMatch(H2RegexMatchExpression expression, bool negated = false)
    {
        var options = expression.Options;

        Visit(expression.Match);

        if (options.HasFlag(RegexOptions.IgnoreCase))
        {
            Sql.Append(negated ? " !~* " : " ~* ");
            options &= ~RegexOptions.IgnoreCase;
        }
        else
        {
            Sql.Append(negated ? " !~ " : " ~ ");
        }

        // Java reads the inline flags the way .NET spells them: (?m) is multiline,
        // (?s) makes "." match newlines (the Singleline option), (?x) ignores whitespace
        // in the pattern. With none of them the pattern is read as written, in .NET and
        // in H2 alike: both leave newlines out of "." unless told otherwise.
        var inlineFlags = new StringBuilder();

        if (options.HasFlag(RegexOptions.Multiline))
        {
            inlineFlags.Append('m');
        }

        if (options.HasFlag(RegexOptions.Singleline))
        {
            inlineFlags.Append('s');
        }

        if (options.HasFlag(RegexOptions.IgnorePatternWhitespace))
        {
            inlineFlags.Append('x');
        }

        var constantPattern = (expression.Pattern as SqlConstantExpression)?.Value as string;

        if (constantPattern is null)
        {
            Sql.Append("(");
        }

        if (inlineFlags.Length == 0)
        {
            Visit(expression.Pattern);
        }
        else
        {
            Sql.Append("'(?");
            Sql.Append(inlineFlags.ToString());
            Sql.Append(")");

            if (constantPattern is null)
            {
                Sql.Append("' || ");
                Visit(expression.Pattern);
            }
            else
            {
                Sql.Append(constantPattern.Replace("'", "''"));
                Sql.Append("'");
            }
        }

        if (constantPattern is null)
        {
            Sql.Append(")");
        }

        // Sql.Append(")' || ");
        // Visit(expression.Pattern);
        // Sql.Append(")");

        return expression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitRowValue(H2RowValueExpression rowValueExpression)
    {
        Sql.Append("(");

        var values = rowValueExpression.Values;
        var count = values.Count;
        for (var i = 0; i < count; i++)
        {
            Visit(values[i]);

            if (i < count - 1)
            {
                Sql.Append(", ");
            }
        }

        Sql.Append(")");

        return rowValueExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitILike(H2ILikeExpression likeExpression, bool negated = false)
    {
        Visit(likeExpression.Match);

        if (negated)
        {
            Sql.Append(" NOT");
        }

        Sql.Append(" ILIKE ");

        Visit(likeExpression.Pattern);

        if (likeExpression.EscapeChar is not null)
        {
            Sql.Append(" ESCAPE ");
            Visit(likeExpression.EscapeChar);
        }

        return likeExpression;
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitJsonScalar(JsonScalarExpression jsonScalarExpression)
    {
        // TODO: Stop producing empty JsonScalarExpressions, #30768
        var path = jsonScalarExpression.Path;
        if (path.Count == 0)
        {
            Visit(jsonScalarExpression.Json);
            return jsonScalarExpression;
        }

        switch (jsonScalarExpression.TypeMapping)
        {
            // This case is for when a nested JSON entity is being accessed. We want the json/jsonb fragment in this case (not text),
            // so we can perform further JSON operations on it.
            case H2OwnedJsonTypeMapping:
                GenerateJsonPath(returnsText: false);
                break;

            // No need to cast the output when we expect a string anyway
            case StringTypeMapping:
                GenerateJsonPath(returnsText: true);
                break;

            // The JSON document stores a byte array as a base64 string; decode it so the
            // result is a real binary value and compares with the byte[] constants.
            case H2ByteArrayTypeMapping:
                GenerateJsonPathWithLast(H2JsonPathUdfs.BytesName);
                break;

            // Build the SQL array from the provider's table UDF: its ordinality column keeps the
            // order of the JSON array, which matters for ordered query results.
            case H2ArrayTypeMapping arrayMapping:
                Sql.Append("(ARRAY(SELECT CAST(\"value\" AS ").Append(arrayMapping.ElementTypeMapping.StoreType)
                    .Append(") FROM LATERAL ").Append(H2JsonPathUdfs.ArrayElementsText).Append("(");
                GenerateJsonPath(returnsText: false);
                Sql.Append(") ORDER BY \"ordinality\"))");
                break;

            default:
                Sql.Append("CAST(");
                GenerateJsonPath(returnsText: true);
                Sql.Append(" AS ");
                Sql.Append(jsonScalarExpression.TypeMapping!.StoreType);
                Sql.Append(")");
                break;
        }

        return jsonScalarExpression;

        void GenerateJsonPath(bool returnsText)
            => this.GenerateJsonPath(
                jsonScalarExpression.Json,
                returnsText: returnsText,
                PathSegments());

        void GenerateJsonPathWithLast(string lastFunction)
            => this.GenerateJsonPath(
                jsonScalarExpression.Json,
                lastFunction,
                PathSegments());

        List<SqlExpression> PathSegments()
            => jsonScalarExpression.Path.Select(
                s => s switch
                {
                    { PropertyName: string propertyName }
                        => new SqlConstantExpression(propertyName, _textTypeMapping ??= _typeMappingSource.FindMapping(typeof(string))),
                    { ArrayIndex: SqlExpression arrayIndex } => arrayIndex,
                    _ => throw new UnreachableException()
                }).ToList();
    }

    /// <summary>
    ///     Visits the children of an <see cref="H2JsonTraversalExpression" />.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>
    ///     An <see cref="Expression" />.
    /// </returns>
    protected virtual Expression VisitJsonPathTraversal(H2JsonTraversalExpression expression)
    {
        // H2 2.5 has no way to step into a JSON document: the operators ->, ->>, #> and #>> are
        // PostgreSQL's, and the JSON type of H2 2.5 holds the document as text.
        throw new NotSupportedException(
            "H2 2.5 cannot step into a JSON document: the operators ->, ->>, #> and #>> are "
            + "PostgreSQL's, and the JSON type of H2 2.5 holds the document as text.");
    }

    private void GenerateJsonPath(SqlExpression expression, bool returnsText, IReadOnlyList<SqlExpression> path)
        => WritePath(
            expression,
            returnsText ? H2JsonPathUdfs.ExtractName : H2JsonPathUdfs.QueryName,
            path,
            path.Count - 1);

    private void GenerateJsonPath(SqlExpression expression, string lastFunction, IReadOnlyList<SqlExpression> path)
        => WritePath(expression, lastFunction, path, path.Count - 1);

    private void WritePath(
        SqlExpression expression, string lastFunction, IReadOnlyList<SqlExpression> path, int index)
    {
        if (index < 0)
        {
            Visit(expression);
            return;
        }

        // The last segment decides whether the caller needs a JSON fragment (nested entity),
        // a scalar text value or decoded bytes. Earlier segments always navigate within the
        // document.
        var function = index == path.Count - 1
            ? lastFunction
            : H2JsonPathUdfs.ExtractName;
        Sql.Append(function).Append("(");
        WritePath(expression, lastFunction, path, index - 1);
        Sql.Append(", ");

        SqlExpression segment = path[index];
        if (segment is SqlConstantExpression { Value: string propertyName })
        {
            Sql.Append("'").Append(propertyName.Replace("'", "''")).Append("'");
        }
        else
        {
            Sql.Append("CAST(");
            Visit(segment);
            Sql.Append(" AS VARCHAR)");
        }

        Sql.Append(")");
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected virtual Expression VisitH2TableValuedFunctionExpression(H2TableValuedFunctionExpression tableValuedFunctionExpression)
    {
        if (tableValuedFunctionExpression is H2UnnestExpression unnest)
        {
            // Correlated arguments are emitted by GenerateFrom as CROSS JOIN LATERAL (D-057).
            Sql.Append("UNNEST(");
            Visit(unnest.Array);
            Sql.Append(")");

            if (unnest.WithOrdinality)
            {
                Sql.Append(" WITH ORDINALITY");
            }

            Sql.Append(" ").Append(_sqlGenerationHelper.DelimitIdentifier(unnest.Alias));
            Sql.Append("(").Append(_sqlGenerationHelper.DelimitIdentifier(unnest.ColumnName));
            if (unnest.WithOrdinality)
            {
                Sql.Append(", ").Append(_sqlGenerationHelper.DelimitIdentifier("ordinality"));
            }

            Sql.Append(")");
            return unnest;
        }

        // H2TableValuedFunctionExpression extends the standard TableValuedFunctionExpression, adding the possibility to specify
        // column names and types at the end, as well as an optional WITH ORDINALITY to project an index out.

        // Note that a column definition (with type) *and* WITH ORDINALITY cannot be named
        // together; but the function invocation and the column definition can be wrapped
        // inside ROWS FROM, with the table alias and WITH ORDINALITY outside.
        // We take care of that here.
        if (tableValuedFunctionExpression is
            {
                WithOrdinality: true,
                ColumnInfos: { } columnInfos
            }
            && columnInfos.Any(ci => ci.TypeMapping is not null))
        {
            Sql.Append("ROWS FROM (");

            Sql.Append(tableValuedFunctionExpression.Name).Append("(");
            GenerateList(tableValuedFunctionExpression.Arguments, e => Visit(e));
            Sql.Append(") AS ");

            GenerateColumnDefinition();

            Sql.Append(") WITH ORDINALITY AS ").Append(_sqlGenerationHelper.DelimitIdentifier(tableValuedFunctionExpression.Alias));
        }
        else
        {
            Sql.Append(tableValuedFunctionExpression.Name).Append("(");
            GenerateList(tableValuedFunctionExpression.Arguments, e => Visit(e));
            Sql.Append(")");

            if (tableValuedFunctionExpression.WithOrdinality)
            {
                Sql.Append(" WITH ORDINALITY");
            }

            Sql.Append(AliasSeparator).Append(_sqlGenerationHelper.DelimitIdentifier(tableValuedFunctionExpression.Alias));

            if (tableValuedFunctionExpression.ColumnInfos is not null)
            {
                GenerateColumnDefinition();
            }
        }

        return tableValuedFunctionExpression;

        void GenerateColumnDefinition()
        {
            Sql.Append("(");

            if (tableValuedFunctionExpression.ColumnInfos is [var singleColumnInfo])
            {
                GenerateColumnInfo(singleColumnInfo);
            }
            else
            {
                Sql.AppendLine();
                using var _ = Sql.Indent();

                for (var i = 0; i < tableValuedFunctionExpression.ColumnInfos.Count; i++)
                {
                    var columnInfo = tableValuedFunctionExpression.ColumnInfos[i];

                    if (i > 0)
                    {
                        Sql.AppendLine(",");
                    }

                    GenerateColumnInfo(columnInfo);
                }

                Sql.AppendLine();
            }

            Sql.Append(")");

            void GenerateColumnInfo(H2TableValuedFunctionExpression.ColumnInfo columnInfo)
            {
                Sql.Append(_sqlGenerationHelper.DelimitIdentifier(columnInfo.Name));

                if (columnInfo.TypeMapping is not null)
                {
                    Sql.Append(" ").Append(columnInfo.TypeMapping.StoreType);
                }
            }
        }
    }

    private sealed class UnnestCorrelationFinder : ExpressionVisitor
    {
        private readonly HashSet<string> _localAliases = [];
        private bool _collectAliases = true;
        private bool _correlated;

        public static bool IsCorrelated(SqlExpression array)
            => IsCorrelated((Expression)array);

        public static bool IsCorrelated(Expression expression)
        {
            var finder = new UnnestCorrelationFinder();
            finder.Visit(expression);
            finder._collectAliases = false;
            finder.Visit(expression);
            return finder._correlated;
        }

        protected override Expression VisitExtension(Expression node)
        {
            if (_collectAliases && node is TableExpressionBase { Alias: { } alias })
            {
                _localAliases.Add(alias);
            }
            else if (!_collectAliases && node is ColumnExpression column && !_localAliases.Contains(column.TableAlias))
            {
                _correlated = true;
            }

            return base.VisitExtension(node);
        }
    }

    /// <summary>
    ///     Visits the children of a <see cref="H2UnknownBinaryExpression" />.
    /// </summary>
    /// <param name="unknownBinaryExpression">The expression.</param>
    /// <returns>
    ///     An <see cref="Expression" />.
    /// </returns>
    protected virtual Expression VisitUnknownBinary(H2UnknownBinaryExpression unknownBinaryExpression)
    {
        Check.NotNull(unknownBinaryExpression, nameof(unknownBinaryExpression));

        var requiresParentheses = RequiresParentheses(unknownBinaryExpression, unknownBinaryExpression.Left);

        if (requiresParentheses)
        {
            Sql.Append("(");
        }

        Visit(unknownBinaryExpression.Left);

        if (requiresParentheses)
        {
            Sql.Append(")");
        }

        Sql
            .Append(" ")
            .Append(unknownBinaryExpression.Operator)
            .Append(" ");

        requiresParentheses = RequiresParentheses(unknownBinaryExpression, unknownBinaryExpression.Right);

        if (requiresParentheses)
        {
            Sql.Append("(");
        }

        Visit(unknownBinaryExpression.Right);

        if (requiresParentheses)
        {
            Sql.Append(")");
        }

        return unknownBinaryExpression;
    }

    /// <summary>
    ///     Visits the children of a <see cref="H2FunctionExpression" />.
    /// </summary>
    /// <param name="e">The expression.</param>
    /// <returns>
    ///     An <see cref="Expression" />.
    /// </returns>
    protected virtual Expression VisitH2Function(H2FunctionExpression e)
    {
        Check.NotNull(e, nameof(e));

        if (e.IsBuiltIn)
        {
            Sql.Append(e.Name);
        }
        else
        {
            if (!string.IsNullOrEmpty(e.Schema))
            {
                Sql
                    .Append(_sqlGenerationHelper.DelimitIdentifier(e.Schema))
                    .Append(".");
            }

            // TODO: Quote user-defined function names with upper-case (also for regular SqlFunctionExpression)

            Sql.Append(_sqlGenerationHelper.DelimitIdentifier(e.Name));
        }

        Sql.Append("(");

        if (e.IsAggregateDistinct)
        {
            Sql.Append("DISTINCT ");
        }

        for (var i = 0; i < e.Arguments.Count; i++)
        {
            if (i < e.ArgumentNames.Count && e.ArgumentNames[i] is { } argumentName)
            {
                Sql
                    .Append(argumentName)
                    .Append(" => ");
            }

            Visit(e.Arguments[i]);

            if (i < e.Arguments.Count - 1)
            {
                Sql.Append(
                    e.Name.Equals("JSON_OBJECTAGG", StringComparison.OrdinalIgnoreCase)
                        ? " VALUE "
                        : i < e.ArgumentSeparators.Count && e.ArgumentSeparators[i] is not null
                        ? $" {e.ArgumentSeparators[i]} "
                        : ", ");
            }
        }

        if (e.AggregateOrderings.Count > 0 && TakesOrderInsideParentheses(e.Name))
        {
            Sql.Append(" ORDER BY ");

            for (var i = 0; i < e.AggregateOrderings.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(", ");
                }

                Visit(e.AggregateOrderings[i]);
            }
        }

        Sql.Append(")");

        if (!string.IsNullOrEmpty(e.Suffix))
        {
            Sql.Append(" ").Append(e.Suffix);
        }

        if (e.AggregateOrderings.Count > 0 && !TakesOrderInsideParentheses(e.Name))
        {
            if (!TakesOrderInWithinGroup(e.Name))
            {
                throw new InvalidOperationException(
                    $"H2 2.5 has no place for the order of the rows of the aggregate '{e.Name}': " +
                    "the order of the string aggregate goes into a WITHIN GROUP clause, and the " +
                    "aggregate of arrays takes it inside the parentheses. See docs/DIVERGENCES.md.");
            }

            // WITHIN GROUP (ORDER BY ...): the order of the rows of the string aggregate.
            Sql.Append(" WITHIN GROUP (ORDER BY ");

            for (var i = 0; i < e.AggregateOrderings.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(", ");
                }

                Visit(e.AggregateOrderings[i]);
            }

            Sql.Append(")");
        }

        if (e.AggregatePredicate is not null)
        {
            // FILTER (WHERE ...): the filter of the rows of the aggregate, and it comes after
            // everything else: "LISTAGG(x, ', ') WITHIN GROUP (ORDER BY y) FILTER (WHERE z)".
            Sql.Append(" FILTER (WHERE ");

            Visit(e.AggregatePredicate);

            Sql.Append(")");
        }

        return e;
    }

    /// <summary>
    ///     Whether the aggregate takes the order of the rows inside its parentheses.
    /// </summary>
    /// <param name="name">The name of the aggregate function.</param>
    /// <returns>True for the aggregates that take it that way in H2 2.5.</returns>
    private static bool TakesOrderInsideParentheses(string name)
        => name.Equals("ARRAY_AGG", StringComparison.OrdinalIgnoreCase)
            || name.Equals("JSON_ARRAYAGG", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Whether the aggregate takes the order of the rows in a WITHIN GROUP clause.
    /// </summary>
    /// <param name="name">The name of the aggregate function.</param>
    /// <returns>True for the aggregates that take it that way in H2 2.5.</returns>
    private static bool TakesOrderInWithinGroup(string name)
        => name.Equals("LISTAGG", StringComparison.OrdinalIgnoreCase);

    #endregion Provider-specific expression types

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override bool RequiresParentheses(SqlExpression outerExpression, SqlExpression innerExpression)
    {
        switch (innerExpression)
        {
            // PG doesn't support ~-, -~, ~~, -- so we add parentheses
            case SqlUnaryExpression innerUnary when outerExpression is SqlUnaryExpression outerUnary
                && (innerUnary.OperatorType is ExpressionType.Negate
                    || innerUnary.OperatorType is ExpressionType.Not && innerUnary.Type != typeof(bool))
                && (outerUnary.OperatorType is ExpressionType.Negate
                    || outerUnary.OperatorType is ExpressionType.Not && outerUnary.Type != typeof(bool)):
                return true;

            // Copy paste of QuerySqlGenerator.RequiresParentheses for SqlBinaryExpression
            case H2BinaryExpression innerBinary:
            {
                // If the provider defined precedence for the two expression, use that
                if (TryGetOperatorInfo(outerExpression, out var outerPrecedence, out var isOuterAssociative)
                    && TryGetOperatorInfo(innerExpression, out var innerPrecedence, out _))
                {
                    return outerPrecedence.CompareTo(innerPrecedence) switch
                    {
                        > 0 => true,
                        < 0 => false,

                        // If both operators have the same precedence, add parentheses unless they're the same operator, and
                        // that operator is associative (e.g. a + b + c)
                        _ => outerExpression is not H2BinaryExpression outerBinary
                            || outerBinary.OperatorType != innerBinary.OperatorType
                            || !isOuterAssociative
                            // Arithmetic operators on floating points aren't associative, because of rounding errors.
                            || outerExpression.Type == typeof(float)
                            || outerExpression.Type == typeof(double)
                            || innerExpression.Type == typeof(float)
                            || innerExpression.Type == typeof(double)
                    };
                }

                // Otherwise always parenthesize for safety
                return true;
            }

            case H2UnknownBinaryExpression:
                return true;

            default:
                return base.RequiresParentheses(outerExpression, innerExpression);
        }
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override bool TryGetOperatorInfo(SqlExpression expression, out int precedence, out bool isAssociative)
    {
        // The precedence of the operations is the one of H2 2.5: the frozen grammar of the engine
        // says it in ../h2sharp/docs/grammar.html
        (precedence, isAssociative) = expression switch
        {
            // TODO: Exponent => 1300

            SqlBinaryExpression sqlBinaryExpression => sqlBinaryExpression.OperatorType switch
            {
                // Multiplication, division, modulo
                ExpressionType.Multiply => (1200, true),
                ExpressionType.Divide => (1200, false),
                ExpressionType.Modulo => (1200, false),

                // Addition, subtraction (binary)
                ExpressionType.Add => (1100, true),
                ExpressionType.Subtract => (1100, false),

                // All other native and user-defined operators => 1000
                ExpressionType.LeftShift => (1000, true),
                ExpressionType.RightShift => (1000, true),
                ExpressionType.And when sqlBinaryExpression.Type != typeof(bool) => (1000, true),
                ExpressionType.Or when sqlBinaryExpression.Type != typeof(bool) => (1000, true),

                // Comparison operators
                ExpressionType.Equal => (800, false),
                ExpressionType.NotEqual => (800, false),
                ExpressionType.LessThan => (800, false),
                ExpressionType.LessThanOrEqual => (800, false),
                ExpressionType.GreaterThan => (800, false),
                ExpressionType.GreaterThanOrEqual => (800, false),

                // Logical operators
                ExpressionType.AndAlso => (500, true),
                ExpressionType.OrElse => (500, true),
                ExpressionType.And when sqlBinaryExpression.Type == typeof(bool) => (500, true),
                ExpressionType.Or when sqlBinaryExpression.Type == typeof(bool) => (500, true),

                _ => default,
            },

            SqlUnaryExpression sqlUnaryExpression => sqlUnaryExpression.OperatorType switch
            {
                ExpressionType.Convert => (1600, false),
                ExpressionType.Negate => (1400, false),
                ExpressionType.Not when sqlUnaryExpression.Type != typeof(bool) => (1000, false),
                ExpressionType.Equal => (700, false), // IS NULL
                ExpressionType.NotEqual => (700, false), // IS NOT NULL
                ExpressionType.Not when sqlUnaryExpression.Type == typeof(bool) => (600, false),

                _ => default,
            },

            // There's an "any other operator" category in the PG operator precedence table, we assign that a numeric value of 1000.
            // TODO: Some operators here may be associative
            H2BinaryExpression => (1000, false),

            CollateExpression => (1000, false),
            AtTimeZoneExpression => (1100, false),
            InExpression => (900, false),
            H2JsonTraversalExpression => (1000, false),
            H2ArrayIndexExpression => (1500, false),
            H2AllExpression or H2AnyExpression => (800, false),
            LikeExpression or H2ILikeExpression or H2RegexMatchExpression => (900, false),

            _ => default,
        };

        return precedence != default;
    }

    private void GenerateList<T>(
        IReadOnlyList<T> items,
        Action<T> generationAction,
        Action<IRelationalCommandBuilder>? joinAction = null)
    {
        joinAction ??= (isb => isb.Append(", "));

        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0)
            {
                joinAction(Sql);
            }

            generationAction(items[i]);
        }
    }

}
