using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.TestModels.Northwind;
using H2Sharp;
using H2Sharp.Data;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class FromSqlQueryH2Test(NorthwindQueryH2Fixture<NoopModelCustomizer> fixture)
    : FromSqlQueryTestBase<NorthwindQueryH2Fixture<NoopModelCustomizer>>(fixture)
{
    // The spec base creates PG-style '@name' parameters; H2 writes '$name'.
    protected override DbParameter CreateDbParameter(string name, object value)
        => new H2Parameter { ParameterName = name?.TrimStart('@'), Value = value };

    // H2 converts between the numeric CLR types used here, so the PG invalid-cast
    // expectations do not apply. The string key case still fails, but H2's message
    // points at the inner exception instead of naming the expected type.
    public override Task Bad_data_error_handling_invalid_cast(bool async)
        => AssertNotEmpty(async, @"SELECT [ProductID], [SupplierID] AS [UnitPrice], [ProductName], [SupplierID], [UnitsInStock], [Discontinued] FROM [Products]");

    public override async Task Bad_data_error_handling_invalid_cast_key(bool async)
    {
        using var context = CreateContext();
        var query = context.Set<Product>().FromSqlRaw(
            NormalizeDelimitersInRawString(
                @"SELECT [ProductName] AS [ProductID], [ProductID] AS [ProductName], [SupplierID], [UnitPrice], [UnitsInStock], [Discontinued]
                      FROM [Products]"));

        var error = async
            ? await Assert.ThrowsAsync<InvalidOperationException>(() => query.ToListAsync())
            : Assert.Throws<InvalidOperationException>(() => query.ToList());
        Assert.Equal(
            CoreStrings.ErrorMaterializingPropertyInvalidCast("Product", "ProductID", typeof(int), typeof(string)),
            error.Message);
    }

    public override async Task Bad_data_error_handling_invalid_cast_no_tracking(bool async)
    {
        using var context = CreateContext();
        var query = context.Set<Product>()
            .FromSqlRaw(
                NormalizeDelimitersInRawString(
                    @"SELECT [ProductName] AS [ProductID], [ProductID] AS [ProductName], [SupplierID], [UnitPrice], [UnitsInStock], [Discontinued]
                    FROM [Products]")).AsNoTracking();

        var error = async
            ? await Assert.ThrowsAsync<InvalidOperationException>(() => query.ToListAsync())
            : Assert.Throws<InvalidOperationException>(() => query.ToList());
        Assert.Equal(
            CoreStrings.ErrorMaterializingPropertyInvalidCast("Product", "ProductID", typeof(int), typeof(string)),
            error.Message);
    }

    public override async Task Bad_data_error_handling_invalid_cast_projection(bool async)
    {
        using var context = CreateContext();
        var query = context.Set<Product>()
            .FromSqlRaw(
                NormalizeDelimitersInRawString(
                    @"SELECT [ProductID], [SupplierID] AS [UnitPrice], [ProductName], [UnitsInStock], [Discontinued]
                      FROM [Products]"))
            .Select(p => p.UnitPrice);

        var values = async ? await query.ToListAsync() : query.ToList();
        Assert.NotEmpty(values);
    }

    public override async Task FromSqlRaw_queryable_simple_different_cased_columns_and_not_enough_columns_throws(bool async)
    {
        using var context = CreateContext();
        var query = ((DbSet<Customer>)context.Set<Customer>()).FromSqlRaw(
            NormalizeDelimitersInRawString(
                "SELECT [PostalCODE], [Phone], [Fax], [CustomerID], [Country], [ContactTitle], [ContactName], [CompanyName], [City], [Address] FROM [Customers]"));

        var error = async
            ? await Assert.ThrowsAsync<H2SharpException>(() => query.ToListAsync())
            : Assert.Throws<H2SharpException>(() => query.ToList());
        Assert.Contains("PostalCODE", error.Message, StringComparison.Ordinal);
    }

    private async Task AssertNotEmpty(bool async, string sql)
    {
        using var context = CreateContext();
        var query = context.Set<Product>().FromSqlRaw(NormalizeDelimitersInRawString(sql));
        var products = async ? await query.ToListAsync() : query.ToList();
        Assert.NotEmpty(products);
    }

    public override Task FromSql_Count_used_twice_with_parameters(bool async)
        => base.FromSql_Count_used_twice_with_parameters(async);

    public override Task FromSql_used_twice_with_parameters(bool async)
        => base.FromSql_used_twice_with_parameters(async);
}
