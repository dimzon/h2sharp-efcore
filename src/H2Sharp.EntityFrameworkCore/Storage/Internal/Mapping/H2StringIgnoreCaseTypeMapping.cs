namespace H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping;

/// <summary>
///     The mapping of H2's <c>VARCHAR_IGNORECASE</c>, used for PostgreSQL's <c>citext</c>.
/// </summary>
/// <remarks>
///     A model written for PostgreSQL carries the store type <c>citext</c>. The clones of this
///     mapping must keep H2's own spelling: EF writes the mapping's store type into
///     <c>CAST</c> expressions, and H2 does not know <c>CITEXT</c>.
/// </remarks>
public class H2StringIgnoreCaseTypeMapping : H2StringTypeMapping
{
    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public H2StringIgnoreCaseTypeMapping()
        : base("varchar_ignorecase")
    {
    }

    private H2StringIgnoreCaseTypeMapping(RelationalTypeMappingParameters parameters)
        : base(parameters)
    {
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        => new H2StringIgnoreCaseTypeMapping(
            new RelationalTypeMappingParameters(
                parameters.CoreParameters,
                "varchar_ignorecase",
                parameters.StoreTypePostfix,
                parameters.DbType,
                parameters.Unicode,
                parameters.Size,
                parameters.FixedLength,
                parameters.Precision,
                parameters.Scale));
}
