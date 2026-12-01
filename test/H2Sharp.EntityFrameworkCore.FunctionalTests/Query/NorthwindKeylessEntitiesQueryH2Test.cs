using H2Sharp;

using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class NorthwindKeylessEntitiesQueryH2Test : NorthwindKeylessEntitiesQueryRelationalTestBase<
    NorthwindQueryH2Fixture<NoopModelCustomizer>>
{
    // EF emits the entity's name instead of its defining query for this shape (issue #21627),
    // and the store has no such object. SQL Server asserts the same failure.
    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override async Task KeylessEntity_with_nav_defining_query(bool async)
    {
        await Assert.ThrowsAsync<H2SharpException>(() => base.KeylessEntity_with_nav_defining_query(async));

        AssertSql(
            """
SELECT "c"."CompanyName", "c"."OrderCount", "c"."SearchTerm"
FROM "CustomerQueryWithQueryFilter" "c"
WHERE "c"."OrderCount" > 0
""");
    }

    // ReSharper disable once UnusedParameter.Local
    public NorthwindKeylessEntitiesQueryH2Test(
        NorthwindQueryH2Fixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }


    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);
}
