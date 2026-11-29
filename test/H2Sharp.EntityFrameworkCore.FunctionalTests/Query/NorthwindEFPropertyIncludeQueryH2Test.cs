using Microsoft.EntityFrameworkCore.TestModels.Northwind;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class NorthwindEFPropertyIncludeQueryH2Test : NorthwindEFPropertyIncludeQueryTestBase<
    NorthwindQueryH2Fixture<NoopModelCustomizer>>
{
    // ReSharper disable once UnusedParameter.Local
    public NorthwindEFPropertyIncludeQueryH2Test(NorthwindQueryH2Fixture<NoopModelCustomizer> fixture)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
    }

    public override async Task Include_collection_with_last_no_orderby(bool async)
    {
        Assert.Equal(
            RelationalStrings.LastUsedWithoutOrderBy(nameof(Enumerable.Last)),
            (await Assert.ThrowsAsync<InvalidOperationException>(
                () => base.Include_collection_with_last_no_orderby(async))).Message);

        AssertSql();
    }

    // H2 2.5 has no LATERAL for these ordered/filtered include shapes.
    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override Task Filtered_include_with_multiple_ordering(bool async)
        => base.Filtered_include_with_multiple_ordering(async);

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

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override Task Include_collection_with_cross_apply_with_filter(bool async)
        => base.Include_collection_with_cross_apply_with_filter(async);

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

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override Task Include_collection_with_outer_apply_with_filter(bool async)
        => base.Include_collection_with_outer_apply_with_filter(async);

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override Task Include_collection_with_outer_apply_with_filter_non_equality(bool async)
        => base.Include_collection_with_outer_apply_with_filter_non_equality(async);

    public override Task Repro9735(bool async)
        => AssertQuery(
            async,
            ss => ss.Set<Order>()
                .Include(b => b.OrderDetails)
                .OrderBy(b => b.Customer.CustomerID != null)
                .ThenBy(b => b.Customer != null ? b.Customer.CustomerID : string.Empty)
                .ThenBy(b => b.OrderID)
                .Take(2));

    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);
}
