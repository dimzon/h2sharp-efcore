using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class NorthwindSplitIncludeQueryH2Test : NorthwindSplitIncludeQueryTestBase<NorthwindQueryH2Fixture<NoopModelCustomizer>>
{
    // ReSharper disable once UnusedParameter.Local
    public NorthwindSplitIncludeQueryH2Test(
        NorthwindQueryH2Fixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        // TestSqlLoggerFactory.CaptureOutput(testOutputHelper);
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
}
