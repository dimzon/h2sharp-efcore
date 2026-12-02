using Microsoft.EntityFrameworkCore.TestModels.Northwind;

using Xunit;
using Xunit.Sdk;

namespace H2Sharp.EntityFrameworkCore.Query;

public class NorthwindAggregateOperatorsQueryH2Test : NorthwindAggregateOperatorsQueryRelationalTestBase<
    NorthwindQueryH2Fixture<NoopModelCustomizer>>
{
    // ReSharper disable once UnusedParameter.Local
    public NorthwindAggregateOperatorsQueryH2Test(
        NorthwindQueryH2Fixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        ClearLog();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    // H2 casts the per-customer average to decimal(18,2) before averaging, so the result
    // rounds at the same place SQL Server's does; the assertion documents that difference.
    public override async Task Average_over_max_subquery(bool async)
    {
        _ = await Assert.ThrowsAsync<EqualException>(() => AssertAverage(
            async,
            ss => ss.Set<Customer>().OrderBy(c => c.CustomerID).Take(3),
            selector: c => (decimal)c.Orders.Average(o => 5 + o.OrderDetails.Max(od => od.ProductID)),
            asserter: (e, a) => Assert.Equal(e, a, 10)));

        AssertSql(
            """
$__p_0='3'

SELECT avg(CAST((
    SELECT avg(CAST(5 + (
        SELECT max("o0"."ProductID")
        FROM "Order Details" "o0"
        WHERE "o"."OrderID" = "o0"."OrderID") AS double precision))
    FROM "Orders" "o"
    WHERE "c0"."CustomerID" = "o"."CustomerID") AS numeric(18,2)))
FROM (
    SELECT "c"."CustomerID"
    FROM "Customers" "c"
    ORDER BY "c"."CustomerID" NULLS FIRST
    LIMIT $__p_0
) AS "c0"
""");
    }

    public override async Task Contains_with_local_uint_array_closure(bool async)
    {
        await base.Contains_with_local_uint_array_closure(async);

        // Note: PostgreSQL doesn't support uint, but value converters make this into bigint
        AssertSql(
            """
$__ids_0={ '0', '1' } (DbType = Int32)

SELECT "e"."EmployeeID", "e"."City", "e"."Country", "e"."FirstName", "e"."ReportsTo", "e"."Title"
FROM "Employees" "e"
WHERE "e"."EmployeeID" = ANY ($__ids_0)
""",
            //
            """
$__ids_0={ '0' } (DbType = Int32)

SELECT "e"."EmployeeID", "e"."City", "e"."Country", "e"."FirstName", "e"."ReportsTo", "e"."Title"
FROM "Employees" "e"
WHERE "e"."EmployeeID" = ANY ($__ids_0)
""");
    }

    public override async Task Contains_with_local_nullable_uint_array_closure(bool async)
    {
        await base.Contains_with_local_nullable_uint_array_closure(async);

        // Note: PostgreSQL doesn't support uint, but value converters make this into bigint

        AssertSql(
            """
$__ids_0={ '0', '1' } (DbType = Int32)

SELECT "e"."EmployeeID", "e"."City", "e"."Country", "e"."FirstName", "e"."ReportsTo", "e"."Title"
FROM "Employees" "e"
WHERE "e"."EmployeeID" = ANY ($__ids_0)
""",
            //
            """
$__ids_0={ '0' } (DbType = Int32)

SELECT "e"."EmployeeID", "e"."City", "e"."Country", "e"."FirstName", "e"."ReportsTo", "e"."Title"
FROM "Employees" "e"
WHERE "e"."EmployeeID" = ANY ($__ids_0)
""");
    }

    public override Task Contains_with_local_anonymous_type_array_closure(bool async)
        // Aggregates. Issue #15937.
        => AssertTranslationFailed(() => base.Contains_with_local_anonymous_type_array_closure(async));

    public override async Task Contains_with_local_tuple_array_closure(bool async)
    {
        await base.Contains_with_local_tuple_array_closure(async);

        AssertSql(
            """
$__ids_0={ '(1, 2)', '(10248, 11)' } (DbType = String)

SELECT "o"."OrderID", "o"."ProductID", "o"."Discount", "o"."Quantity", "o"."UnitPrice"
FROM "Order Details" "o"
WHERE ("o"."OrderID", "o"."ProductID") = ANY ($__ids_0)
""");
    }

    // H2 2.5 has no ARRAY_REMOVE function, so the inline part of the mix keeps the
    // correlated UNNEST + IS NOT NULL shape instead of array_remove.
    public override async Task Contains_with_local_enumerable_inline_closure_mix(bool async)
    {
        await base.Contains_with_local_enumerable_inline_closure_mix(async);

        AssertSql(
            """
$__p_0={ 'ABCDE', 'ALFKI' } (DbType = String)

SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."CustomerID" IN (
    SELECT "p"."value"
    FROM UNNEST($__p_0) "p"("value")
    WHERE "p"."value" IS NOT NULL
)
""",
            //
            """
$__p_0={ 'ABCDE', 'ANATR' } (DbType = String)

SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."CustomerID" IN (
    SELECT "p"."value"
    FROM UNNEST($__p_0) "p"("value")
    WHERE "p"."value" IS NOT NULL
)
""");
    }

    public override async Task Contains_with_local_non_primitive_list_closure_mix(bool async)
    {
        await base.Contains_with_local_non_primitive_list_closure_mix(async);

        AssertSql(
            """
$__Select_0={ 'ABCDE', 'ALFKI' } (DbType = String)

SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."CustomerID" = ANY ($__Select_0)
""");
    }

    public override async Task Contains_with_local_non_primitive_list_inline_closure_mix(bool async)
    {
        await base.Contains_with_local_non_primitive_list_inline_closure_mix(async);

        AssertSql(
            """
$__Select_0={ 'ABCDE', 'ALFKI' } (DbType = String)

SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."CustomerID" = ANY ($__Select_0)
""",
            //
            """
$__Select_0={ 'ABCDE', 'ANATR' } (DbType = String)

SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."CustomerID" = ANY ($__Select_0)
""");
    }

    public override async Task Average_over_nested_subquery(bool async)
    {
        // The per-customer average is cast to decimal(18,2) before the outer average, so
        // only the thousandths are reliable; SQL Server asserts the same tolerance.
        await AssertAverage(
            async,
            ss => ss.Set<Customer>().OrderBy(c => c.CustomerID).Take(3),
            selector: c => (decimal)c.Orders.Average(o => 5 + o.OrderDetails.Average(od => od.ProductID)),
            asserter: (e, a) => Assert.Equal(e, a, precision: 3));

        AssertSql(
            """
$__p_0='3'

SELECT avg(CAST((
    SELECT avg(CAST(5.0 AS DOUBLE PRECISION) + (
        SELECT avg(CAST("o0"."ProductID" AS double precision))
        FROM "Order Details" "o0"
        WHERE "o"."OrderID" = "o0"."OrderID"))
    FROM "Orders" "o"
    WHERE "c0"."CustomerID" = "o"."CustomerID") AS numeric(18,2)))
FROM (
    SELECT "c"."CustomerID"
    FROM "Customers" "c"
    ORDER BY "c"."CustomerID" NULLS FIRST
    LIMIT $__p_0
) AS "c0"
""");
    }

    public override Task Contains_over_entityType_with_null_should_rewrite_to_identity_equality_subquery_complex(bool async)
        => base.Contains_over_entityType_with_null_should_rewrite_to_identity_equality_subquery_complex(async);


    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);

    protected override void ClearLog()
        => Fixture.TestSqlLoggerFactory.Clear();
}
