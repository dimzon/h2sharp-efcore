namespace H2Sharp.EntityFrameworkCore.Infrastructure;

/// <summary>
///     The default name translator: folds identifiers to upper case and keeps enum labels.
/// </summary>
/// <remarks>
///     Upper case is H2's own folding rule for an unquoted identifier, so a name translated this way
///     is reachable without quoting as well as with it. That is the safest default here: it is the
///     spelling a plain H2 client would have written by hand.
///     <para>
///         Enum labels are not identifiers: H2 stores them as the case-sensitive strings written in
///         <c>CREATE TYPE ... AS ENUM</c>. Folding them would make the label differ from
///         <c>Enum.ToString()</c>, and a query that casts the column to text no longer answers what
///         the same expression answers over the CLR values. The member name is therefore kept as is.
///     </para>
/// </remarks>
public sealed class H2UpperCaseNameTranslator : IH2NameTranslator
{
    /// <summary>
    ///     The shared instance. The translator is stateless.
    /// </summary>
    public static readonly H2UpperCaseNameTranslator Instance = new();

    /// <inheritdoc />
    public string Translate(string identifier)
        => Check.NotNull(identifier, nameof(identifier)).ToUpperInvariant();

    /// <inheritdoc />
    public string TranslateTypeName(string identifier)
        => Check.NotNull(identifier, nameof(identifier)).ToUpperInvariant();

    /// <inheritdoc />
    public string TranslateMemberName(string identifier)
        => Check.NotNull(identifier, nameof(identifier));
}
