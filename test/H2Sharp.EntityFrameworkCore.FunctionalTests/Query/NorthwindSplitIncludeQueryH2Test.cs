using Microsoft.EntityFrameworkCore.TestModels.Northwind;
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
    public override Task Filtered_include_with_multiple_ordering(bool async)
        => base.Filtered_include_with_multiple_ordering(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override Task Include_collection_OrderBy_empty_list_contains(bool async)
    {
        var list = new List<string>();
        return AssertQuery(
            async,
            ss => ss.Set<Customer>()
                .Include(c => c.Orders)
                .Where(c => c.CustomerID.StartsWith("A"))
                .OrderBy(c => list.Contains(c.CustomerID))
                .ThenBy(c => c.CustomerID)
                .Skip(1),
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Customer>(c => c.Orders)));
    }

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override Task Include_collection_OrderBy_empty_list_does_not_contains(bool async)
    {
        var list = new List<string>();
        return AssertQuery(
            async,
            ss => ss.Set<Customer>()
                .Include(c => c.Orders)
                .Where(c => c.CustomerID.StartsWith("A"))
                .OrderBy(c => !list.Contains(c.CustomerID))
                .ThenBy(c => c.CustomerID)
                .Skip(1),
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Customer>(c => c.Orders)));
    }

    // The upstream sort key ties on many rows; add the primary key as a deterministic tiebreaker.
    public override Task Include_collection_OrderBy_list_contains(bool async)
    {
        var list = new List<string> { "ALFKI" };
        return AssertQuery(
            async,
            ss => ss.Set<Customer>()
                .Include(c => c.Orders)
                .Where(c => c.CustomerID.StartsWith("A"))
                .OrderBy(c => list.Contains(c.CustomerID))
                .ThenBy(c => c.CustomerID)
                .Skip(1),
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Customer>(c => c.Orders)));
    }

    public override Task Include_collection_with_cross_apply_with_filter(bool async)
        => AssertQuery(
            async,
            ss => from c in ss.Set<Customer>().Include(c => c.Orders)
                  from o in ss.Set<Order>().Where(o => o.CustomerID == c.CustomerID)
                      .OrderBy(o => c.CustomerID).ThenBy(o => o.OrderID).Take(5)
                  where c.CustomerID.StartsWith("F")
                  select c,
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Customer>(c => c.Orders)));

    // Six orders share City="Aachen"; the primary key makes the order deterministic.
    public override Task Include_collection_with_multiple_conditional_order_by(bool async)
        => AssertQuery(
            async,
            ss => ss.Set<Order>()
                .Include(c => c.OrderDetails)
                .OrderBy(o => o.OrderID > 0)
                .ThenBy(o => o.Customer != null ? o.Customer.City : string.Empty)
                .ThenBy(o => o.OrderID)
                .Take(5),
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Order>(o => o.OrderDetails)));

    public override Task Include_collection_with_outer_apply_with_filter(bool async)
        => AssertQuery(
            async,
            ss => from c in ss.Set<Customer>().Include(c => c.Orders)
                  from o in ss.Set<Order>().Where(o => o.CustomerID == c.CustomerID)
                      .OrderBy(o => c.CustomerID).ThenBy(o => o.OrderID).Take(5).DefaultIfEmpty()
                  where c.CustomerID.StartsWith("F")
                  select c,
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Customer>(c => c.Orders)));

    public override Task Include_collection_with_outer_apply_with_filter_non_equality(bool async)
        => AssertQuery(
            async,
            ss => from c in ss.Set<Customer>().Include(c => c.Orders)
                  from o in ss.Set<Order>().Where(o => o.CustomerID != c.CustomerID)
                      .OrderBy(o => c.CustomerID).ThenBy(o => o.OrderID).Take(5).DefaultIfEmpty()
                  where c.CustomerID.StartsWith("F")
                  select c,
            elementAsserter: (e, a) => AssertInclude(e, a, new ExpectedInclude<Customer>(c => c.Orders)));
}
