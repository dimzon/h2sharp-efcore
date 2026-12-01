using H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;

namespace H2Sharp.EntityFrameworkCore.Query.Internal;

/// <summary>
///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
///     the same compatibility standards as public APIs. It may be changed or removed without notice in
///     any release. You should only use it directly in your code with extreme caution and knowing that
///     doing so can result in application failures when updating to a new Entity Framework Core release.
/// </summary>
public class H2SqlTreePruner  : SqlTreePruner
{
    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override Expression VisitExtension(Expression node)
        // H2 2.5 requires the alias column list of a table function to name every column of
        // the function's result (TableFilter.setDerivedColumns); a prefix is not accepted.
        // The column infos therefore stay complete even when the query reads only some of
        // them, and the pruner only visits the arguments.
        => node is H2TableValuedFunctionExpression function
            ? function.Update(this.Visit(function.Arguments))
            : base.VisitExtension(node);
}
