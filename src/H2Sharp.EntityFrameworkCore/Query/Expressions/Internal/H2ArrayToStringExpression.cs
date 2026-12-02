namespace H2Sharp.EntityFrameworkCore.Query.Expressions.Internal;

/// <summary>
///     Joins the elements of an SQL ARRAY into a string, in array order.
/// </summary>
/// <remarks>
///     H2 2.5 has no ARRAY_TO_STRING function, so the expression is written as a scalar
///     subquery over a correlated LATERAL UNNEST (D-057):
///     <c>(SELECT LISTAGG(...) WITHIN GROUP (ORDER BY ordinality) FROM LATERAL UNNEST(array))</c>.
///     The array is the outer-query value; LISTAGG keeps the element order and the empty
///     result is COALESCEd to an empty string, matching <see cref="string.Join(string?, IEnumerable{string?})" />.
/// </remarks>
public class H2ArrayToStringExpression : SqlExpression, IEquatable<H2ArrayToStringExpression>
{
    private static ConstructorInfo? _quotingConstructor;

    /// <summary>
    ///     The array whose elements are joined.
    /// </summary>
    public virtual SqlExpression Array { get; }

    /// <summary>
    ///     The delimiter between elements.
    /// </summary>
    public virtual SqlExpression Delimiter { get; }

    /// <summary>
    ///     Creates a new instance of the <see cref="H2ArrayToStringExpression" /> class.
    /// </summary>
    /// <param name="array">The array whose elements are joined.</param>
    /// <param name="delimiter">The delimiter between elements.</param>
    /// <param name="type">The <see cref="Type" /> of the expression.</param>
    /// <param name="typeMapping">The <see cref="RelationalTypeMapping" /> associated with the expression.</param>
    public H2ArrayToStringExpression(
        SqlExpression array,
        SqlExpression delimiter,
        Type type,
        RelationalTypeMapping? typeMapping)
        : base(type, typeMapping)
    {
        Check.NotNull(array, nameof(array));
        Check.NotNull(delimiter, nameof(delimiter));

        Array = array;
        Delimiter = delimiter;
    }

    /// <summary>
    ///     Creates a new expression that is like this one, but using the supplied children. If all of the children are the same, it will
    ///     return this expression.
    /// </summary>
    /// <param name="array">The <see cref="Array" /> property of the result.</param>
    /// <param name="delimiter">The <see cref="Delimiter" /> property of the result.</param>
    /// <returns>This expression if no children changed, or an expression with the updated children.</returns>
    public virtual H2ArrayToStringExpression Update(SqlExpression array, SqlExpression delimiter)
        => array == Array && delimiter == Delimiter
            ? this
            : new H2ArrayToStringExpression(array, delimiter, Type, TypeMapping);

    /// <inheritdoc />
    public override Expression Quote()
        => New(
            _quotingConstructor ??= typeof(H2ArrayToStringExpression).GetConstructor(
                [typeof(SqlExpression), typeof(SqlExpression), typeof(Type), typeof(RelationalTypeMapping)])!,
            Array.Quote(),
            Delimiter.Quote(),
            Constant(Type),
            RelationalExpressionQuotingUtilities.QuoteTypeMapping(TypeMapping));

    /// <inheritdoc />
    protected override Expression VisitChildren(ExpressionVisitor visitor)
        => Update((SqlExpression)visitor.Visit(Array), (SqlExpression)visitor.Visit(Delimiter));

    /// <inheritdoc />
    public virtual bool Equals(H2ArrayToStringExpression? other)
        => ReferenceEquals(this, other)
            || other is not null
            && base.Equals(other)
            && Array.Equals(other.Array)
            && Delimiter.Equals(other.Delimiter);

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is H2ArrayToStringExpression e && Equals(e);

    /// <inheritdoc />
    public override int GetHashCode()
        => HashCode.Combine(base.GetHashCode(), Array, Delimiter);

    /// <inheritdoc />
    protected override void Print(ExpressionPrinter expressionPrinter)
    {
        expressionPrinter.Append("ARRAY_TO_STRING(");
        expressionPrinter.Visit(Array);
        expressionPrinter.Append(", ");
        expressionPrinter.Visit(Delimiter);
        expressionPrinter.Append(")");
    }

    /// <inheritdoc />
    public override string ToString() => $"ARRAY_TO_STRING({Array}, {Delimiter})";
}
