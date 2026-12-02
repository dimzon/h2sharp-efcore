#nullable enable

using System.Data.Common;
using H2Sharp.Data;
using H2Sharp.Data.Extensions;

namespace H2Sharp.EntityFrameworkCore.TestUtilities;

/// <summary>
///     The SQL functions the UDF test suite calls, expressed as .NET scalar and table UDFs.
/// </summary>
/// <remarks>
///     The PostgreSQL fixture creates these with <c>CREATE FUNCTION ... LANGUAGE SQL</c>.
///     H2 has no stored SQL bodies, and the reference stores executable aliases as Java classes;
///     the .NET extension surface of the engine is the registered function, so the same names and
///     signatures are registered here. Functions that need table data read through
///     <see cref="H2Database.CurrentSessionConnection" />, the borrowed view of the statement's
///     own session and transaction.
/// </remarks>
internal static class UdfSqlFunctions
{
    private static readonly H2TableUdfColumn[] OrderCountByYearColumns =
    [
        new("CustomerId", typeof(int)),
        new("Count", typeof(int)),
        new("Year", typeof(int)),
    ];

    private static readonly H2TableUdfColumn[] TopSellingProductColumns =
    [
        new("ProductId", typeof(int)),
        new("AmountSold", typeof(int)),
    ];

    private static readonly H2TableUdfColumn[] OrdersWithMultipleProductsColumns =
    [
        new("OrderId", typeof(int)),
        new("CustomerId", typeof(int)),
        new("OrderDate", typeof(DateTime)),
    ];

    public static void Register(IH2Extensions extensions)
    {
        extensions.RegisterUdf<int, int>("CustomerOrderCount", CustomerOrderCount);
        extensions.RegisterUdf<int, int, string>("StarValue", StarValue);
        extensions.RegisterUdf<int, string, string>("DollarValue", DollarValue);
        extensions.RegisterUdf<int, DateTime?>(
            "GetReportingPeriodStartDate", _ => new DateTime(1998, 1, 1));
        extensions.RegisterUdf<DateTime?, int>(
            "GetCustomerWithMostOrdersAfterDate", GetCustomerWithMostOrdersAfterDate);
        extensions.RegisterUdf<int, bool>("IsTopCustomer", customerId => customerId == 1);

        extensions.RegisterUdf<string, string>("IdentityString", value => value);
        extensions.RegisterUdf<string, string>("IdentityStringPropagateNull", value => value);
        extensions.RegisterUdf<string, string>("IdentityStringNonNullable", value => value);
        extensions.RegisterUdf<string, string>("IdentityStringNonNullableFluent", value => value);

        extensions.RegisterUdf<string, int>("StringLength", value => value.Length);
        extensions.RegisterUdf<int, int, int>("AddValues", (a, b) => a + b);
        extensions.RegisterUdf<string, bool>("IsDate", IsDate);

        // A correlated table UDF is asked for its column list while the statement is prepared,
        // before an outer column has a value; the argument is NULL then. NULL answers the empty
        // result, which still carries the columns; the rows are asked for again per row.
        extensions.RegisterTableUdf<int?>(
            "GetCustomerOrderCountByYear",
            customerId => customerId is null
                ? new H2TableUdfResult(OrderCountByYearColumns, [])
                : Query(
                    """
                    SELECT "CustomerId", CAST(COUNT("Id") AS integer), EXTRACT(YEAR FROM "OrderDate")
                    FROM "Orders"
                    WHERE "CustomerId" = ?
                    GROUP BY "CustomerId", EXTRACT(YEAR FROM "OrderDate")
                    ORDER BY EXTRACT(YEAR FROM "OrderDate")
                    """,
                    OrderCountByYearColumns,
                    customerId));

        extensions.RegisterTableUdf<int?, bool?>(
            "GetCustomerOrderCountByYearOnlyFrom2000",
            (customerId, onlyFrom2000) => customerId is null || onlyFrom2000 is null
                ? new H2TableUdfResult(OrderCountByYearColumns, [])
                : Query(
                    """
                    SELECT ?, CAST(COUNT("Id") AS integer), EXTRACT(YEAR FROM "OrderDate")
                    FROM "Orders"
                    WHERE "CustomerId" = 1
                        AND (NOT ? OR EXTRACT(YEAR FROM "OrderDate") = 2000)
                    GROUP BY "CustomerId", EXTRACT(YEAR FROM "OrderDate")
                    ORDER BY EXTRACT(YEAR FROM "OrderDate")
                    """,
                    OrderCountByYearColumns,
                    customerId,
                    onlyFrom2000));

        extensions.RegisterTableUdf(
            "GetTopTwoSellingProducts",
            () => Query(
                """
                SELECT "ProductId", CAST(SUM("Quantity") AS integer) AS "AmountSold"
                FROM "LineItem"
                GROUP BY "ProductId"
                ORDER BY "AmountSold" DESC
                LIMIT 2
                """,
                TopSellingProductColumns));

        extensions.RegisterTableUdf<int?>(
            "GetOrdersWithMultipleProducts",
            customerId => customerId is null
                ? new H2TableUdfResult(OrdersWithMultipleProductsColumns, [])
                : Query(
                    """
                    SELECT o."Id", ?, "OrderDate"
                    FROM "Orders" AS o
                    INNER JOIN "LineItem" AS li ON o."Id" = li."OrderId"
                    WHERE o."CustomerId" = ?
                    GROUP BY o."Id", "OrderDate"
                    HAVING COUNT("ProductId") > 1
                    ORDER BY o."Id"
                    """,
                    OrdersWithMultipleProductsColumns,
                    customerId,
                    customerId));
    }

    private static int CustomerOrderCount(int customerId)
        => Convert.ToInt32(
            Scalar(
                """SELECT COUNT(*) FROM "Orders" WHERE "CustomerId" = ?""",
                customerId),
            System.Globalization.CultureInfo.InvariantCulture);

    private static string StarValue(int starCount, int value)
        => new string('*', starCount) + value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string DollarValue(int starCount, string value)
        => new string('$', starCount) + value;

    private static int GetCustomerWithMostOrdersAfterDate(DateTime? startDate)
        => Convert.ToInt32(
            Scalar(
                """
                SELECT "CustomerId"
                FROM "Orders"
                WHERE "OrderDate" > ?
                GROUP BY "CustomerId"
                ORDER BY COUNT("Id") DESC
                LIMIT 1
                """,
                startDate),
            System.Globalization.CultureInfo.InvariantCulture);

    private static bool IsDate(string value)
        => DateOnly.TryParse(
            value,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out _);

    private static H2TableUdfResult Query(
        string sql,
        IReadOnlyList<H2TableUdfColumn> columns,
        params object?[] arguments)
    {
        using DbCommand command = CreateCommand(sql, arguments);
        List<object?[]> rows = [];
        using DbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            object?[] row = new object?[columns.Count];
            for (int i = 0; i < row.Length; i++)
            {
                row[i] = reader.GetValue(i);
            }

            rows.Add(row);
        }

        return new H2TableUdfResult(columns, rows);
    }

    private static object? Scalar(string sql, params object?[] arguments)
    {
        using DbCommand command = CreateCommand(sql, arguments);
        object? value = command.ExecuteScalar();
        return value is DBNull ? null : value;
    }

    private static DbCommand CreateCommand(string sql, params object?[] arguments)
    {
        H2Connection connection = H2Database.CurrentSessionConnection
            ?? throw new InvalidOperationException(
                "The UDF SQL functions are only available while a statement runs");

        DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        for (int i = 0; i < arguments.Length; i++)
        {
            command.Parameters.Add(new H2Parameter
            {
                ParameterName = "p" + i,
                Value = arguments[i] ?? DBNull.Value,
            });
        }

        return command;
    }
}
