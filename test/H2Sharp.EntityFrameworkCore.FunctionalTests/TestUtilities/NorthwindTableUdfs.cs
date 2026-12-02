#nullable enable

using System.Data.Common;
using H2Sharp.Data;
using H2Sharp.Data.Extensions;

namespace H2Sharp.EntityFrameworkCore.TestUtilities;

/// <summary>
///     The Northwind stored procedures the SQL Server tests call, expressed as table UDFs.
/// </summary>
/// <remarks>
///     H2 has no stored procedures and the converted Northwind script carries no
///     <c>CREATE FUNCTION</c> bodies (they are PostgreSQL syntax). Registering the two
///     functions as .NET table UDFs gives the raw-SQL executor tests the same objects to
///     call without adding SQL objects the reference database would not have.
///     The functions read through <see cref="H2Database.CurrentSessionConnection" />, the
///     borrowed view of the session that is running the outer statement, so they see the
///     same rows and transaction and never open a connection of their own.
/// </remarks>
internal static class NorthwindTableUdfs
{
    private static readonly H2TableUdfColumn[] TenMostExpensiveProductsColumns =
    [
        new("ProductName", typeof(string)),
        new("UnitPrice", typeof(decimal)),
    ];

    private static readonly H2TableUdfColumn[] CustomerOrderHistoryColumns =
    [
        new("ProductName", typeof(string)),
        new("Quantity", typeof(int)),
    ];

    public static void Register(IH2Extensions extensions)
    {
        extensions.RegisterTableUdf(
            "Ten Most Expensive Products",
            () => Query(
                """
                SELECT "ProductName", "UnitPrice"
                FROM "Products"
                ORDER BY "UnitPrice" DESC
                LIMIT 10
                """,
                TenMostExpensiveProductsColumns),
            deterministic: true);

        extensions.RegisterTableUdf<string?>(
            "CustOrderHist",
            customerId => customerId is null
                ? new H2TableUdfResult(CustomerOrderHistoryColumns, [])
                : Query(
                    """
                    SELECT "P"."ProductName", CAST(SUM("OD"."Quantity") AS integer)
                    FROM "Products" "P"
                    INNER JOIN "Order Details" "OD" ON "OD"."ProductID" = "P"."ProductID"
                    INNER JOIN "Orders" "O" ON "O"."OrderID" = "OD"."OrderID"
                    WHERE "O"."CustomerID" = ?
                    GROUP BY "P"."ProductName"
                    ORDER BY "P"."ProductName"
                    """,
                    CustomerOrderHistoryColumns,
                    customerId),
            deterministic: true);
    }

    private static H2TableUdfResult Query(
        string sql,
        IReadOnlyList<H2TableUdfColumn> columns,
        string? customerId = null)
    {
        H2Connection connection = H2Database.CurrentSessionConnection
            ?? throw new InvalidOperationException(
                "The Northwind table functions are only available while a statement runs");

        using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        if (customerId is not null)
        {
            command.Parameters.Add(new H2Parameter { ParameterName = "CustomerID", Value = customerId });
        }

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
}
