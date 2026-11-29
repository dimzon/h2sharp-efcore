using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class ComplexNavigationsCollectionsSplitQueryH2Test : ComplexNavigationsCollectionsSplitQueryRelationalTestBase<
    ComplexNavigationsQueryH2Fixture>
{
    public ComplexNavigationsCollectionsSplitQueryH2Test(
        ComplexNavigationsQueryH2Fixture fixture,
        ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }
    [Trait("Category", "BlockedByPort")]
    public override Task Complex_query_with_let_collection_projection_FirstOrDefault_with_ToList_on_inner_and_outer(bool async)
        => base.Complex_query_with_let_collection_projection_FirstOrDefault_with_ToList_on_inner_and_outer(async);
}
