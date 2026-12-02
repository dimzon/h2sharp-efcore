using Microsoft.EntityFrameworkCore.TestModels.Northwind;
using H2Sharp.EntityFrameworkCore.Internal;

namespace H2Sharp.EntityFrameworkCore.Query;

[Collection("Northwind")]
public class NorthwindWhereQueryH2Test : NorthwindWhereQueryRelationalTestBase<NorthwindQueryH2Fixture<NoopModelCustomizer>>
{
    // ReSharper disable once UnusedParameter.Local
    public NorthwindWhereQueryH2Test(NorthwindQueryH2Fixture<NoopModelCustomizer> fixture, ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        ClearLog();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    #region Date and time

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public Task Datetime_subtraction_uses_typed_timestamps(bool async)
    {
        var date = new DateTime(1997, 1, 1);
        return AssertQuery(
            async,
            ss => ss.Set<Order>().Where(o => o.OrderDate.HasValue && (o.OrderDate.Value - date).TotalDays > 365));
    }

    public override Task Where_datetime_now(bool async)
        => Task.CompletedTask; // See TimestampQueryTest

    public override Task Where_datetime_utcnow(bool async)
        => Task.CompletedTask; // See TimestampQueryTest

    public override async Task Where_datetime_today(bool async)
    {
        await base.Where_datetime_today(async);

        AssertSql(
            """
SELECT "e"."EmployeeID", "e"."City", "e"."Country", "e"."FirstName", "e"."ReportsTo", "e"."Title"
FROM "Employees" "e"
""");
    }

    public override async Task Time_of_day_datetime(bool async)
    {
        await base.Time_of_day_datetime(async);

        AssertSql(
            """
SELECT CAST("o"."OrderDate" AS time)
FROM "Orders" "o"
""");
    }

    public override async Task Where_datetime_date_component(bool async)
    {
        await base.Where_datetime_date_component(async);

        AssertSql(
            """
$__myDatetime_0='1998-05-04T00:00:00.0000000' (DbType = String)

SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE date_trunc('day', "o"."OrderDate") = $__myDatetime_0
""");
    }

    public override async Task Where_date_add_year_constant_component(bool async)
    {
        await base.Where_date_add_year_constant_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE year(TIMESTAMPADD('YEAR', -1, "o"."OrderDate")) = 1997
""");
    }

    public override async Task Where_datetime_year_component(bool async)
    {
        await base.Where_datetime_year_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE year("o"."OrderDate") = 1998
""");
    }

    public override async Task Where_datetime_month_component(bool async)
    {
        await base.Where_datetime_month_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE month("o"."OrderDate") = 4
""");
    }

    public override async Task Where_datetime_dayOfYear_component(bool async)
    {
        await base.Where_datetime_dayOfYear_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE day_of_year("o"."OrderDate") = 68
""");
    }

    public override async Task Where_datetime_day_component(bool async)
    {
        await base.Where_datetime_day_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE day("o"."OrderDate") = 4
""");
    }

    public override async Task Where_datetime_hour_component(bool async)
    {
        await base.Where_datetime_hour_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE hour("o"."OrderDate") = 0
""");
    }

    public override async Task Where_datetime_minute_component(bool async)
    {
        await base.Where_datetime_minute_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE minute("o"."OrderDate") = 0
""");
    }

    public override async Task Where_datetime_second_component(bool async)
    {
        await base.Where_datetime_second_component(async);

        AssertSql(
            """
SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE second("o"."OrderDate") = 0
""");
    }

    public override Task Where_datetime_millisecond_component(bool async)
        => Task.CompletedTask; // SQL translation not implemented, too annoying

    public override Task Where_datetimeoffset_now_component(bool async)
        => Task.CompletedTask; // https://github.com/npgsql/efcore.pg/issues/873

    public override Task Where_datetimeoffset_utcnow_component(bool async)
        => Task.CompletedTask; // https://github.com/npgsql/efcore.pg/issues/873

    #endregion Date and time

    // Test uses DateTimeOffset with non-zero offset, which we don't support.
    // See supported DateTimeOffset scenarios in TimestampQueryTest
    public override Task Where_datetimeoffset_utcnow(bool async)
        => Task.CompletedTask;

    public override async Task Where_bitwise_xor(bool async)
    {
        await base.Where_bitwise_xor(async);

        AssertSql(
            """
SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE BITXOR(CAST("c"."CustomerID" = 'ALFKI' AS integer), CAST(TRUE AS integer)) = 1
""");
    }

    public override async Task Where_compare_constructed_equal(bool async)
    {
        // Anonymous type to constant comparison. Issue #14672.
        await AssertTranslationFailed(() => base.Where_compare_constructed_equal(async));

        AssertSql();
    }

    public override async Task Where_compare_constructed_multi_value_equal(bool async)
    {
        //  Anonymous type to constant comparison. Issue #14672.
        await AssertTranslationFailed(() => base.Where_compare_constructed_multi_value_equal(async));

        AssertSql();
    }

    public override async Task Where_compare_constructed_multi_value_not_equal(bool async)
    {
        //  Anonymous type to constant comparison. Issue #14672.
        await AssertTranslationFailed(() => base.Where_compare_constructed_multi_value_not_equal(async));

        AssertSql();
    }

    public override async Task Where_compare_tuple_constructed_equal(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<Customer>().Where(c => new Tuple<string>(c.City).Equals(new Tuple<string>("London"))));

        AssertSql(
            """
SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE ("c"."City") = ('London')
""");
    }

    public override async Task Where_compare_tuple_constructed_multi_value_equal(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<Customer>().Where(
                c => new Tuple<string, string>(c.City, c.Country).Equals(new Tuple<string, string>("Sao Paulo", "Brazil"))));

        AssertSql(
            """
SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE ("c"."City", "c"."Country") = ('Sao Paulo', 'Brazil')
""");
    }

    public override async Task Where_compare_tuple_constructed_multi_value_not_equal(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<Customer>().Where(
                c => !new Tuple<string, string>(c.City, c.Country).Equals(new Tuple<string, string>("Sao Paulo", "Brazil"))));

        AssertSql(
            """
SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."City" <> 'Sao Paulo' OR "c"."City" IS NULL OR "c"."Country" <> 'Brazil' OR "c"."Country" IS NULL
""");
    }

    public override async Task Where_compare_tuple_create_constructed_equal(bool async)
    {
        //  Anonymous type to constant comparison. Issue #14672.
        await AssertTranslationFailed(() => base.Where_compare_tuple_create_constructed_equal(async));

        AssertSql();
    }

    public override async Task Where_compare_tuple_create_constructed_multi_value_equal(bool async)
    {
        //  Anonymous type to constant comparison. Issue #14672.
        await AssertTranslationFailed(() => base.Where_compare_tuple_create_constructed_multi_value_equal(async));

        AssertSql();
    }

    public override async Task Where_compare_tuple_create_constructed_multi_value_not_equal(bool async)
    {
        //  Anonymous type to constant comparison. Issue #14672.
        await AssertTranslationFailed(() => base.Where_compare_tuple_create_constructed_multi_value_not_equal(async));

        AssertSql();
    }

    #region Row values

    [ConditionalFact]
    public async Task Row_value_GreaterThan()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.GreaterThan(
                    ValueTuple.Create(c.City, c.CustomerID),
                    ValueTuple.Create("Buenos Aires", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") > ('Buenos Aires', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_GreaterThan_with_differing_types()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Orders
            .Where(
                o => EF.Functions.GreaterThan(
                    ValueTuple.Create(o.CustomerID, o.OrderID),
                    ValueTuple.Create("ALFKI", 10702)))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Orders" "o"
WHERE ("o"."CustomerID", "o"."OrderID") > ('ALFKI', 10702)
""");
    }

    [ConditionalFact]
    public async Task Row_value_GreaterThan_with_parameter()
    {
        await using var ctx = CreateContext();

        var city1 = "Buenos Aires";

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.GreaterThan(
                    ValueTuple.Create(c.City, c.CustomerID),
                    ValueTuple.Create(city1, "OCEAN")))
            .CountAsync();

        AssertSql(
            """
$__city1_0='Buenos Aires'

SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") > ($__city1_0, 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_GreaterThan_with_parameter_with_ValueTuple_constructor()
    {
        await using var ctx = CreateContext();

        var city1 = "Buenos Aires";

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.GreaterThan(
                    new ValueTuple<string, string>(c.City, c.CustomerID),
                    new ValueTuple<string, string>(city1, "OCEAN")))
            .CountAsync();

        AssertSql(
            """
$__city1_0='Buenos Aires'

SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") > ($__city1_0, 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_LessThan()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.LessThan(
                    ValueTuple.Create(c.City, c.CustomerID),
                    ValueTuple.Create("Buenos Aires", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") < ('Buenos Aires', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_GreaterThanOrEqual()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.GreaterThanOrEqual(
                    ValueTuple.Create(c.City, c.CustomerID),
                    ValueTuple.Create("Buenos Aires", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") >= ('Buenos Aires', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_LessThanOrEqual()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.LessThanOrEqual(
                    ValueTuple.Create(c.City, c.CustomerID),
                    ValueTuple.Create("Buenos Aires", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") <= ('Buenos Aires', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_with_ValueTuple_constructor()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(
                c => EF.Functions.GreaterThan(
                    new ValueTuple<string, string>(c.City, c.CustomerID),
                    new ValueTuple<string, string>("Buenos Aires", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") > ('Buenos Aires', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_parameter_count_mismatch()
    {
        await using var ctx = CreateContext();

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => ctx.Customers
                .Where(
                    c => EF.Functions.LessThanOrEqual(
                        ValueTuple.Create(c.City, c.CustomerID),
                        ValueTuple.Create("Buenos Aires", "OCEAN", "foo")))
                .CountAsync());

        Assert.Equal(H2Strings.RowValueComparisonRequiresTuplesOfSameLength, exception.Message);
    }

    [ConditionalFact]
    public async Task Row_value_equals()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(
                c =>
                    ValueTuple.Create(c.City, c.CustomerID).Equals(
                        ValueTuple.Create("Buenos Aires", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."City", "c"."CustomerID") = ('Buenos Aires', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_not_equals()
    {
        await using var ctx = CreateContext();

        // Everything is non-nullable, so we use the nicer row value comparison syntax
        _ = await ctx.Customers
            .Where(c => !ValueTuple.Create(c.CustomerID, c.CustomerID).Equals(ValueTuple.Create("OCEAN", "OCEAN")))
            .CountAsync();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE ("c"."CustomerID", "c"."CustomerID") <> ('OCEAN', 'OCEAN')
""");
    }

    [ConditionalFact]
    public async Task Row_value_not_equals_with_nullable()
    {
        await using var ctx = CreateContext();

        _ = await ctx.Customers
            .Where(c => !ValueTuple.Create(c.City, c.CustomerID).Equals(ValueTuple.Create("Buenos Aires", "OCEAN")))
            .CountAsync();

        // City is nullable, so we must extract that comparison out of the row value
        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE "c"."CustomerID" <> 'OCEAN' OR "c"."City" <> 'Buenos Aires' OR "c"."City" IS NULL
""");
    }

    [ConditionalFact]
    public async Task Row_value_project()
    {
        await using var ctx = CreateContext();

        var (customerId, orderDate) = await ctx.Orders
            .Where(o => o.OrderID == 10248)
            .Select(o => ValueTuple.Create(o.CustomerID, o.OrderDate))
            .SingleAsync();

        Assert.Equal("VINET", customerId);
        Assert.Equal(new DateTime(1996, 7, 4), orderDate);

        AssertSql(
            """
SELECT ("o"."CustomerID", "o"."OrderDate")
FROM "Orders" "o"
WHERE "o"."OrderID" = 10248
LIMIT 2
""");
    }

    public override async Task Where_list_object_contains_over_value_type(bool async)
    {
        await base.Where_list_object_contains_over_value_type(async);

        AssertSql(
            """
$__orderIds_0={ '10248', '10249' } (DbType = Int32)

SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE "o"."OrderID" = ANY ($__orderIds_0)
""");
    }

    public override async Task Where_array_of_object_contains_over_value_type(bool async)
    {
        await base.Where_array_of_object_contains_over_value_type(async);

        AssertSql(
            """
$__orderIds_0={ '10248', '10249' } (DbType = Int32)

SELECT "o"."OrderID", "o"."CustomerID", "o"."EmployeeID", "o"."OrderDate"
FROM "Orders" "o"
WHERE "o"."OrderID" = ANY ($__orderIds_0)
""");
    }

    #endregion Row values

    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);

    protected override void ClearLog()
        => Fixture.TestSqlLoggerFactory.Clear();
}
