using Microsoft.EntityFrameworkCore.TestModels.ComplexNavigationsModel;

using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class ComplexNavigationsCollectionsSharedTypeQueryH2Test : ComplexNavigationsCollectionsSharedTypeQueryRelationalTestBase<
    ComplexNavigationsSharedTypeQueryH2Fixture>
{
    public ComplexNavigationsCollectionsSharedTypeQueryH2Test(
        ComplexNavigationsSharedTypeQueryH2Fixture fixture,
        ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }
    // The base query's FirstOrDefault has no ordering. SQL Server happens to read Level2 Id 1
    // first; H2 can read another row, and the projection then contains a different collection.
    // The order makes the test deterministic while keeping the same projection shape.
    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override async Task Complex_query_with_let_collection_projection_FirstOrDefault_with_ToList_on_inner_and_outer(bool async)
    {
        await AssertQuery(
            async,
            ss => from l1 in ss.Set<Level1>()
                  orderby l1.Id
                  let inner = (from l2 in ss.Set<Level2>().OrderBy(l2 => l2.Id)
                               where l2.Name != "Foo"
                               let innerL1s = (from innerL1 in ss.Set<Level1>()
                                               where innerL1.OneToMany_Optional1.Any(innerL2 => innerL2.Id == l2.Id)
                                               select innerL1.Name).AsEnumerable()
                               select innerL1s.ToList()).FirstOrDefault()
                  select inner.ToList(),
            assertOrder: true,
            elementAsserter: (e, a) => AssertCollection(e, a));
    }
}
