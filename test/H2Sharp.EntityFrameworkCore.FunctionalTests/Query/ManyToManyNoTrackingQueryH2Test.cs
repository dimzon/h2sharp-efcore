namespace H2Sharp.EntityFrameworkCore.Query;

public class ManyToManyNoTrackingQueryH2Test
    : ManyToManyNoTrackingQueryRelationalTestBase<ManyToManyQueryH2Fixture>
{
    // ReSharper disable once UnusedParameter.Local
    public ManyToManyNoTrackingQueryH2Test(ManyToManyQueryH2Fixture fixture, ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    // TODO: #1232
    // protected override bool CanExecuteQueryString => true;

    [ConditionalTheory]
    public override Task Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where(bool async)
        => base.Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where(async);

    [ConditionalTheory]
    public override Task Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where_EF_Property(bool async)
        => base.Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where_EF_Property(async);

    [ConditionalTheory]
    public override Task Skip_navigation_order_by_single_or_default(bool async)
        => base.Skip_navigation_order_by_single_or_default(async);
}
