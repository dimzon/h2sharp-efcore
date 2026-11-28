using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class NorthwindIncludeQueryH2Test : NorthwindIncludeQueryRelationalTestBase<NorthwindQueryH2Fixture<NoopModelCustomizer>>
{
    // ReSharper disable once UnusedParameter.Local
    public NorthwindIncludeQueryH2Test(NorthwindQueryH2Fixture<NoopModelCustomizer> fixture, ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    // H2 2.5 has no LATERAL for these ordered/filtered include shapes.
    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Filtered_include_with_multiple_ordering(bool async)
        => base.Filtered_include_with_multiple_ordering(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_OrderBy_empty_list_contains(bool async)
        => base.Include_collection_OrderBy_empty_list_contains(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_OrderBy_empty_list_does_not_contains(bool async)
        => base.Include_collection_OrderBy_empty_list_does_not_contains(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_OrderBy_list_contains(bool async)
        => base.Include_collection_OrderBy_list_contains(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_with_cross_apply_with_filter(bool async)
        => base.Include_collection_with_cross_apply_with_filter(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_with_multiple_conditional_order_by(bool async)
        => base.Include_collection_with_multiple_conditional_order_by(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_with_outer_apply_with_filter(bool async)
        => base.Include_collection_with_outer_apply_with_filter(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Include_collection_with_outer_apply_with_filter_non_equality(bool async)
        => base.Include_collection_with_outer_apply_with_filter_non_equality(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    [Trait("Category", "BlockedByPort")]
    public override Task Repro9735(bool async)
        => base.Repro9735(async);
}
