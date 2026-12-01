using Microsoft.EntityFrameworkCore.BulkUpdates;
using Microsoft.EntityFrameworkCore.TestModels.Northwind;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.BulkUpdates;

public class NorthwindBulkUpdatesH2Test(
    NorthwindBulkUpdatesH2Fixture<NoopModelCustomizer> fixture,
    ITestOutputHelper testOutputHelper)
    : NorthwindBulkUpdatesRelationalTestBase<NorthwindBulkUpdatesH2Fixture<NoopModelCustomizer>>(fixture, testOutputHelper)
{
    public override async Task Delete_Where_TagWith(bool async)
    {
        await base.Delete_Where_TagWith(async);

        AssertSql(
            """
-- MyDelete

DELETE FROM "Order Details" "o"
WHERE "o"."OrderID" < 10300
""");
    }

    public override async Task Delete_Where(bool async)
    {
        await base.Delete_Where(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE "o"."OrderID" < 10300
""");
    }

    public override async Task Delete_Where_parameter(bool async)
    {
        await base.Delete_Where_parameter(async);

        AssertSql(
            """
$__quantity_0='1' (Nullable = true) (DbType = Int16)

DELETE FROM "Order Details" "o"
WHERE "o"."Quantity" = $__quantity_0
""",
            //
            """
DELETE FROM "Order Details" "o"
WHERE FALSE
""");
    }

    public override async Task Delete_Where_OrderBy(bool async)
    {
        await base.Delete_Where_OrderBy(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    WHERE "o0"."OrderID" < 10300 AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_OrderBy_Skip(bool async)
    {
        await base.Delete_Where_OrderBy_Skip(async);

        AssertSql(
            """
$__p_0='100'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10300
        ORDER BY "o0"."OrderID" NULLS FIRST
        OFFSET $__p_0
    ) AS "o1"
    WHERE "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_OrderBy_Take(bool async)
    {
        await base.Delete_Where_OrderBy_Take(async);

        AssertSql(
            """
$__p_0='100'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10300
        ORDER BY "o0"."OrderID" NULLS FIRST
        LIMIT $__p_0
    ) AS "o1"
    WHERE "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_OrderBy_Skip_Take(bool async)
    {
        await base.Delete_Where_OrderBy_Skip_Take(async);

        AssertSql(
            """
$__p_0='100'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10300
        ORDER BY "o0"."OrderID" NULLS FIRST
        LIMIT $__p_0 OFFSET $__p_0
    ) AS "o1"
    WHERE "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_Skip(bool async)
    {
        await base.Delete_Where_Skip(async);

        AssertSql(
            """
$__p_0='100'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10300
        OFFSET $__p_0
    ) AS "o1"
    WHERE "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_Take(bool async)
    {
        await base.Delete_Where_Take(async);

        AssertSql(
            """
$__p_0='100'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10300
        LIMIT $__p_0
    ) AS "o1"
    WHERE "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_Skip_Take(bool async)
    {
        await base.Delete_Where_Skip_Take(async);

        AssertSql(
            """
$__p_0='100'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10300
        LIMIT $__p_0 OFFSET $__p_0
    ) AS "o1"
    WHERE "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_predicate_with_GroupBy_aggregate(bool async)
    {
        await base.Delete_Where_predicate_with_GroupBy_aggregate(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE "o"."OrderID" < (
    SELECT (
        SELECT "o1"."OrderID"
        FROM "Orders" "o1"
        WHERE "o0"."CustomerID" = "o1"."CustomerID" OR ("o0"."CustomerID" IS NULL AND "o1"."CustomerID" IS NULL)
        LIMIT 1)
    FROM "Orders" "o0"
    GROUP BY "o0"."CustomerID"
    HAVING CAST(count(*) AS integer) > 11
    LIMIT 1)
""");
    }

    public override async Task Delete_Where_predicate_with_GroupBy_aggregate_2(bool async)
    {
        await base.Delete_Where_predicate_with_GroupBy_aggregate_2(async);

        AssertSql(
"""
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    INNER JOIN "Orders" "o1" ON "o0"."OrderID" = "o1"."OrderID"
    WHERE "o1"."OrderID" IN (
        SELECT (
            SELECT "o3"."OrderID"
            FROM "Orders" "o3"
            WHERE "o2"."CustomerID" = "o3"."CustomerID" OR ("o2"."CustomerID" IS NULL AND "o3"."CustomerID" IS NULL)
            LIMIT 1)
        FROM "Orders" "o2"
        GROUP BY "o2"."CustomerID"
        HAVING CAST(count(*) AS integer) > 9
    ) AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_GroupBy_Where_Select(bool async)
    {
        await base.Delete_GroupBy_Where_Select(async);

        AssertSql();
    }

    public override async Task Delete_GroupBy_Where_Select_2(bool async)
    {
        await base.Delete_GroupBy_Where_Select_2(async);

        AssertSql();
    }

    public override async Task Delete_Where_Skip_Take_Skip_Take_causing_subquery(bool async)
    {
        await base.Delete_Where_Skip_Take_Skip_Take_causing_subquery(async);

        AssertSql(
            """
$__p_0='100'
$__p_2='5'
$__p_1='20'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM (
            SELECT "o1"."OrderID", "o1"."ProductID"
            FROM "Order Details" "o1"
            WHERE "o1"."OrderID" < 10300
            LIMIT $__p_0 OFFSET $__p_0
        ) AS "o0"
        LIMIT $__p_2 OFFSET $__p_1
    ) AS "o2"
    WHERE "o2"."OrderID" = "o"."OrderID" AND "o2"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_Distinct(bool async)
    {
        await base.Delete_Where_Distinct(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE "o"."OrderID" < 10300
""");
    }

    public override async Task Delete_SelectMany(bool async)
    {
        await base.Delete_SelectMany(async);

        AssertSql(
"""
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Orders" "o0"
    INNER JOIN "Order Details" "o1" ON "o0"."OrderID" = "o1"."OrderID"
    WHERE "o0"."OrderID" < 10250 AND "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_SelectMany_subquery(bool async)
    {
        await base.Delete_SelectMany_subquery(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Orders" "o0"
    INNER JOIN (
        SELECT "o2"."OrderID", "o2"."ProductID"
        FROM "Order Details" "o2"
        WHERE "o2"."ProductID" > 0
    ) AS "o1" ON "o0"."OrderID" = "o1"."OrderID"
    WHERE "o0"."OrderID" < 10250 AND "o1"."OrderID" = "o"."OrderID" AND "o1"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_using_navigation(bool async)
    {
        await base.Delete_Where_using_navigation(async);

        AssertSql(
"""
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    INNER JOIN "Orders" "o1" ON "o0"."OrderID" = "o1"."OrderID"
    WHERE year("o1"."OrderDate") = 2000 AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_using_navigation_2(bool async)
    {
        await base.Delete_Where_using_navigation_2(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    INNER JOIN "Orders" "o1" ON "o0"."OrderID" = "o1"."OrderID"
    LEFT JOIN "Customers" "c" ON "o1"."CustomerID" = "c"."CustomerID"
    WHERE "c"."CustomerID" LIKE 'F%' AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Union(bool async)
    {
        await base.Delete_Union(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID", "o0"."Discount", "o0"."Quantity", "o0"."UnitPrice"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10250
        UNION
        SELECT "o1"."OrderID", "o1"."ProductID", "o1"."Discount", "o1"."Quantity", "o1"."UnitPrice"
        FROM "Order Details" "o1"
        WHERE "o1"."OrderID" > 11250
    ) AS "u"
    WHERE "u"."OrderID" = "o"."OrderID" AND "u"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Concat(bool async)
    {
        await base.Delete_Concat(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10250
        UNION ALL
        SELECT "o1"."OrderID", "o1"."ProductID"
        FROM "Order Details" "o1"
        WHERE "o1"."OrderID" > 11250
    ) AS "u"
    WHERE "u"."OrderID" = "o"."OrderID" AND "u"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Intersect(bool async)
    {
        await base.Delete_Intersect(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID", "o0"."Discount", "o0"."Quantity", "o0"."UnitPrice"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10250
        INTERSECT
        SELECT "o1"."OrderID", "o1"."ProductID", "o1"."Discount", "o1"."Quantity", "o1"."UnitPrice"
        FROM "Order Details" "o1"
        WHERE "o1"."OrderID" > 11250
    ) AS "i"
    WHERE "i"."OrderID" = "o"."OrderID" AND "i"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Except(bool async)
    {
        await base.Delete_Except(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "o0"."OrderID", "o0"."ProductID", "o0"."Discount", "o0"."Quantity", "o0"."UnitPrice"
        FROM "Order Details" "o0"
        WHERE "o0"."OrderID" < 10250
        EXCEPT
        SELECT "o1"."OrderID", "o1"."ProductID", "o1"."Discount", "o1"."Quantity", "o1"."UnitPrice"
        FROM "Order Details" "o1"
        WHERE "o1"."OrderID" > 11250
    ) AS "e"
    WHERE "e"."OrderID" = "o"."OrderID" AND "e"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_non_entity_projection(bool async)
    {
        await base.Delete_non_entity_projection(async);

        AssertSql();
    }

    public override async Task Delete_non_entity_projection_2(bool async)
    {
        await base.Delete_non_entity_projection_2(async);

        AssertSql();
    }

    public override async Task Delete_non_entity_projection_3(bool async)
    {
        await base.Delete_non_entity_projection_3(async);

        AssertSql();
    }

    public override async Task Delete_FromSql_converted_to_subquery(bool async)
    {
        await base.Delete_FromSql_converted_to_subquery(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM (
        SELECT "OrderID", "ProductID", "UnitPrice", "Quantity", "Discount"
        FROM "Order Details"
        WHERE "OrderID" < 10300
    ) AS "m"
    WHERE "m"."OrderID" = "o"."OrderID" AND "m"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_Where_optional_navigation_predicate(bool async)
    {
        await base.Delete_Where_optional_navigation_predicate(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    INNER JOIN "Orders" "o1" ON "o0"."OrderID" = "o1"."OrderID"
    LEFT JOIN "Customers" "c" ON "o1"."CustomerID" = "c"."CustomerID"
    WHERE "c"."City" LIKE 'Se%' AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_with_join(bool async)
    {
        await base.Delete_with_join(async);

        AssertSql(
"""
$__p_1='100'
$__p_0='0'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    INNER JOIN (
        SELECT "o2"."OrderID"
        FROM "Orders" "o2"
        WHERE "o2"."OrderID" < 10300
        ORDER BY "o2"."OrderID" NULLS FIRST
        LIMIT $__p_1 OFFSET $__p_0
    ) AS "o1" ON "o0"."OrderID" = "o1"."OrderID"
    WHERE "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_with_left_join(bool async)
    {
        await base.Delete_with_left_join(async);

        AssertSql(
            """
$__p_1='100'
$__p_0='0'

DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    LEFT JOIN (
        SELECT "o2"."OrderID"
        FROM "Orders" "o2"
        WHERE "o2"."OrderID" < 10300
        ORDER BY "o2"."OrderID" NULLS FIRST
        LIMIT $__p_1 OFFSET $__p_0
    ) AS "o1" ON "o0"."OrderID" = "o1"."OrderID"
    WHERE "o0"."OrderID" < 10276 AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_with_cross_join(bool async)
    {
        await base.Delete_with_cross_join(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    CROSS JOIN (
        SELECT 1
        FROM "Orders" "o2"
        WHERE "o2"."OrderID" < 10300
        ORDER BY "o2"."OrderID" NULLS FIRST
        LIMIT 100 OFFSET 0
    ) AS "o1"
    WHERE "o0"."OrderID" < 10276 AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_with_cross_apply(bool async)
    {
        await base.Delete_with_cross_apply(async);

        AssertSql(
"""
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    CROSS JOIN LATERAL (
        SELECT 1
        FROM "Orders" "o2"
        WHERE "o2"."OrderID" < "o0"."OrderID"
        ORDER BY "o2"."OrderID" NULLS FIRST
        LIMIT 100 OFFSET 0
    ) AS "o1"
    WHERE "o0"."OrderID" < 10276 AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Delete_with_outer_apply(bool async)
    {
        await base.Delete_with_outer_apply(async);

        AssertSql(
            """
DELETE FROM "Order Details" "o"
WHERE EXISTS (
    SELECT 1
    FROM "Order Details" "o0"
    LEFT JOIN LATERAL (
        SELECT 1
        FROM "Orders" "o2"
        WHERE "o2"."OrderID" < "o0"."OrderID"
        ORDER BY "o2"."OrderID" NULLS FIRST
        LIMIT 100 OFFSET 0
    ) AS "o1" ON TRUE
    WHERE "o0"."OrderID" < 10276 AND "o0"."OrderID" = "o"."OrderID" AND "o0"."ProductID" = "o"."ProductID")
""");
    }

    public override async Task Update_Where_set_constant_TagWith(bool async)
    {
        await base.Update_Where_set_constant_TagWith(async);

        AssertExecuteUpdateSql(
            """
-- MyUpdate

UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_constant(bool async)
    {
        await base.Update_Where_set_constant(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_parameter_set_constant(bool async)
    {
        await base.Update_Where_parameter_set_constant(async);

        AssertExecuteUpdateSql(
            """
$__customer_0='ALFKI'

UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" = $__customer_0
""",
            //
            """
$__customer_0='ALFKI'

SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE "c"."CustomerID" = $__customer_0
""",
            //
            """
SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
FROM "Customers" "c"
WHERE FALSE
""",
            //
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE FALSE
""");
    }

    public override async Task Update_Where_set_parameter(bool async)
    {
        await base.Update_Where_set_parameter(async);

        AssertExecuteUpdateSql(
            """
$__value_0='Abc'

UPDATE "Customers" "c"
SET "ContactName" = $__value_0
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_parameter_from_closure_array(bool async)
    {
        await base.Update_Where_set_parameter_from_closure_array(async);

        AssertExecuteUpdateSql(
            """
$__p_0='Abc'

UPDATE "Customers" "c"
SET "ContactName" = $__p_0
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_parameter_from_inline_list(bool async)
    {
        await base.Update_Where_set_parameter_from_inline_list(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Abc'
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_parameter_from_multilevel_property_access(bool async)
    {
        await base.Update_Where_set_parameter_from_multilevel_property_access(async);

        AssertExecuteUpdateSql(
            """
$__container_Containee_Property_0='Abc'

UPDATE "Customers" "c"
SET "ContactName" = $__container_Containee_Property_0
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    // The upstream key has no ordering; CustomerID makes Skip/Take deterministic.
    public override Task Update_Where_Skip_set_constant(bool async)
        => AssertUpdate(
            async,
            ss => ss.Set<Customer>().Where(c => c.CustomerID.StartsWith("F"))
                .OrderBy(c => c.CustomerID).Skip(4),
            e => e,
            s => s.SetProperty(c => c.ContactName, "Updated"),
            rowsAffectedCount: 4,
            (b, a) => Assert.All(a, c => Assert.Equal("Updated", c.ContactName)));

    public override Task Update_Where_Take_set_constant(bool async)
        => AssertUpdate(
            async,
            ss => ss.Set<Customer>().Where(c => c.CustomerID.StartsWith("F"))
                .OrderBy(c => c.CustomerID).Take(4),
            e => e,
            s => s.SetProperty(c => c.ContactName, "Updated"),
            rowsAffectedCount: 4,
            (b, a) => Assert.All(a, c => Assert.Equal("Updated", c.ContactName)));

    public override Task Update_Where_Skip_Take_set_constant(bool async)
        => AssertUpdate(
            async,
            ss => ss.Set<Customer>().Where(c => c.CustomerID.StartsWith("F"))
                .OrderBy(c => c.CustomerID).Skip(2).Take(4),
            e => e,
            s => s.SetProperty(c => c.ContactName, "Updated"),
            rowsAffectedCount: 4,
            (b, a) => Assert.All(a, c => Assert.Equal("Updated", c.ContactName)));

    public override async Task Update_Where_OrderBy_set_constant(bool async)
    {
        await base.Update_Where_OrderBy_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "c1"
ON "c0"."CustomerID" = "c1"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Where_OrderBy_Skip_set_constant(bool async)
    {
        await base.Update_Where_OrderBy_Skip_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
$__p_0='4'

MERGE INTO "Customers" "c0"
USING (
    SELECT "c"."CustomerID"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    ORDER BY "c"."City" NULLS FIRST
    OFFSET $__p_0
) AS "c1"
ON "c0"."CustomerID" = "c1"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Where_OrderBy_Take_set_constant(bool async)
    {
        await base.Update_Where_OrderBy_Take_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
$__p_0='4'

MERGE INTO "Customers" "c0"
USING (
    SELECT "c"."CustomerID"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    ORDER BY "c"."City" NULLS FIRST
    LIMIT $__p_0
) AS "c1"
ON "c0"."CustomerID" = "c1"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Where_OrderBy_Skip_Take_set_constant(bool async)
    {
        await base.Update_Where_OrderBy_Skip_Take_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
$__p_1='4'
$__p_0='2'

MERGE INTO "Customers" "c0"
USING (
    SELECT "c"."CustomerID"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    ORDER BY "c"."City" NULLS FIRST
    LIMIT $__p_1 OFFSET $__p_0
) AS "c1"
ON "c0"."CustomerID" = "c1"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Where_OrderBy_Skip_Take_Skip_Take_set_constant(bool async)
    {
        await base.Update_Where_OrderBy_Skip_Take_Skip_Take_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
$__p_1='6'
$__p_0='2'

MERGE INTO "Customers" "c1"
USING (
    SELECT "c0"."CustomerID"
    FROM (
        SELECT "c"."CustomerID", "c"."City"
        FROM "Customers" "c"
        WHERE "c"."CustomerID" LIKE 'F%'
        ORDER BY "c"."City" NULLS FIRST
        LIMIT $__p_1 OFFSET $__p_0
    ) AS "c0"
    ORDER BY "c0"."City" NULLS FIRST
    LIMIT $__p_0 OFFSET $__p_0
) AS "c2"
ON "c1"."CustomerID" = "c2"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Where_GroupBy_aggregate_set_constant(bool async)
    {
        await base.Update_Where_GroupBy_aggregate_set_constant(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" = (
    SELECT "o"."CustomerID"
    FROM "Orders" "o"
    GROUP BY "o"."CustomerID"
    HAVING CAST(count(*) AS integer) > 11
    LIMIT 1)
""");
    }

    public override async Task Update_Where_GroupBy_First_set_constant(bool async)
    {
        await base.Update_Where_GroupBy_First_set_constant(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" = (
    SELECT (
        SELECT "o0"."CustomerID"
        FROM "Orders" "o0"
        WHERE "o"."CustomerID" = "o0"."CustomerID" OR ("o"."CustomerID" IS NULL AND "o0"."CustomerID" IS NULL)
        LIMIT 1)
    FROM "Orders" "o"
    GROUP BY "o"."CustomerID"
    HAVING CAST(count(*) AS integer) > 11
    LIMIT 1)
""");
    }

    public override async Task Update_Where_GroupBy_First_set_constant_2(bool async)
    {
        await base.Update_Where_GroupBy_First_set_constant_2(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_Where_GroupBy_First_set_constant_3(bool async)
    {
        await base.Update_Where_GroupBy_First_set_constant_3(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" IN (
    SELECT (
        SELECT "c0"."CustomerID"
        FROM "Orders" "o0"
        LEFT JOIN "Customers" "c0" ON "o0"."CustomerID" = "c0"."CustomerID"
        WHERE "o"."CustomerID" = "o0"."CustomerID" OR ("o"."CustomerID" IS NULL AND "o0"."CustomerID" IS NULL)
        LIMIT 1)
    FROM "Orders" "o"
    GROUP BY "o"."CustomerID"
    HAVING CAST(count(*) AS integer) > 11
)
""");
    }

    public override async Task Update_Where_Distinct_set_constant(bool async)
    {
        await base.Update_Where_Distinct_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "c1"
ON "c0"."CustomerID" = "c1"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Where_using_navigation_set_null(bool async)
    {
        await base.Update_Where_using_navigation_set_null(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Orders" "o0"
USING (
    SELECT DISTINCT "o"."OrderID"
    FROM "Orders" "o"
    LEFT JOIN "Customers" "c" ON "o"."CustomerID" = "c"."CustomerID"
    WHERE "c"."City" = 'Seattle'
) AS "s"
ON "o0"."OrderID" = "s"."OrderID"
WHEN MATCHED THEN UPDATE
SET "OrderDate" = NULL
""");
    }

    public override async Task Update_Where_using_navigation_2_set_constant(bool async)
    {
        await base.Update_Where_using_navigation_2_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Order Details" "o1"
USING (
    SELECT DISTINCT "o"."OrderID", "o"."ProductID"
    FROM "Order Details" "o"
    INNER JOIN "Orders" "o0" ON "o"."OrderID" = "o0"."OrderID"
    LEFT JOIN "Customers" "c" ON "o0"."CustomerID" = "c"."CustomerID"
    WHERE "c"."City" = 'Seattle'
) AS "s"
ON "o1"."OrderID" = "s"."OrderID" AND "o1"."ProductID" = "s"."ProductID"
WHEN MATCHED THEN UPDATE
SET "Quantity" = CAST(1 AS smallint)
""");
    }

    public override async Task Update_Where_SelectMany_set_null(bool async)
    {
        await base.Update_Where_SelectMany_set_null(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Orders" "o0"
USING (
    SELECT DISTINCT "o"."OrderID"
    FROM "Customers" "c"
    INNER JOIN "Orders" "o" ON "c"."CustomerID" = "o"."CustomerID"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "o0"."OrderID" = "s"."OrderID"
WHEN MATCHED THEN UPDATE
SET "OrderDate" = NULL
""");
    }

    public override async Task Update_Where_set_property_plus_constant(bool async)
    {
        await base.Update_Where_set_property_plus_constant(async);

                AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = CONCAT(COALESCE("c"."ContactName", ''), 'Abc')
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_property_plus_parameter(bool async)
    {
        await base.Update_Where_set_property_plus_parameter(async);

                AssertExecuteUpdateSql(
            """
$__value_0='Abc'

UPDATE "Customers" "c"
SET "ContactName" = CONCAT(COALESCE("c"."ContactName", ''), $__value_0)
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_property_plus_property(bool async)
    {
        await base.Update_Where_set_property_plus_property(async);

                AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = CONCAT(COALESCE("c"."ContactName", ''), "c"."CustomerID")
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_constant_using_ef_property(bool async)
    {
        await base.Update_Where_set_constant_using_ef_property(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = 'Updated'
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_set_null(bool async)
    {
        await base.Update_Where_set_null(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "ContactName" = NULL
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_without_property_to_set_throws(bool async)
    {
        await base.Update_without_property_to_set_throws(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_with_invalid_lambda_throws(bool async)
    {
        await base.Update_with_invalid_lambda_throws(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_Where_multiple_set(bool async)
    {
        await base.Update_Where_multiple_set(async);

        AssertExecuteUpdateSql(
            """
$__value_0='Abc'

UPDATE "Customers" "c"
SET "City" = 'Seattle',
    "ContactName" = $__value_0
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_with_invalid_lambda_in_set_property_throws(bool async)
    {
        await base.Update_with_invalid_lambda_in_set_property_throws(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_multiple_tables_throws(bool async)
    {
        await base.Update_multiple_tables_throws(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_unmapped_property_throws(bool async)
    {
        await base.Update_unmapped_property_throws(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_Union_set_constant(bool async)
    {
        await base.Update_Union_set_constant(async);

        AssertExecuteUpdateSql(
            """
MERGE INTO "Customers" "c1"
USING (
    SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    UNION
    SELECT "c0"."CustomerID", "c0"."Address", "c0"."City", "c0"."CompanyName", "c0"."ContactName", "c0"."ContactTitle", "c0"."Country", "c0"."Fax", "c0"."Phone", "c0"."PostalCode", "c0"."Region"
    FROM "Customers" "c0"
    WHERE "c0"."CustomerID" LIKE 'A%'
) AS "u"
ON "c1"."CustomerID" = "u"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Concat_set_constant(bool async)
    {
        await base.Update_Concat_set_constant(async);

        AssertExecuteUpdateSql(
            """
MERGE INTO "Customers" "c1"
USING (
    SELECT "c"."CustomerID"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    UNION ALL
    SELECT "c0"."CustomerID"
    FROM "Customers" "c0"
    WHERE "c0"."CustomerID" LIKE 'A%'
) AS "u"
ON "c1"."CustomerID" = "u"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Except_set_constant(bool async)
    {
        await base.Update_Except_set_constant(async);

        AssertExecuteUpdateSql(
            """
MERGE INTO "Customers" "c1"
USING (
    SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    EXCEPT
    SELECT "c0"."CustomerID", "c0"."Address", "c0"."City", "c0"."CompanyName", "c0"."ContactName", "c0"."ContactTitle", "c0"."Country", "c0"."Fax", "c0"."Phone", "c0"."PostalCode", "c0"."Region"
    FROM "Customers" "c0"
    WHERE "c0"."CustomerID" LIKE 'A%'
) AS "e"
ON "c1"."CustomerID" = "e"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_Intersect_set_constant(bool async)
    {
        await base.Update_Intersect_set_constant(async);

        AssertExecuteUpdateSql(
            """
MERGE INTO "Customers" "c1"
USING (
    SELECT "c"."CustomerID", "c"."Address", "c"."City", "c"."CompanyName", "c"."ContactName", "c"."ContactTitle", "c"."Country", "c"."Fax", "c"."Phone", "c"."PostalCode", "c"."Region"
    FROM "Customers" "c"
    WHERE "c"."CustomerID" LIKE 'F%'
    INTERSECT
    SELECT "c0"."CustomerID", "c0"."Address", "c0"."City", "c0"."CompanyName", "c0"."ContactName", "c0"."ContactTitle", "c0"."Country", "c0"."Fax", "c0"."Phone", "c0"."PostalCode", "c0"."Region"
    FROM "Customers" "c0"
    WHERE "c0"."CustomerID" LIKE 'A%'
) AS "i"
ON "c1"."CustomerID" = "i"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_with_join_set_constant(bool async)
    {
        await base.Update_with_join_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    INNER JOIN (
        SELECT "o"."CustomerID"
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300
    ) AS "o0" ON "c"."CustomerID" = "o0"."CustomerID"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c0"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_with_left_join_set_constant(bool async)
    {
        await base.Update_with_left_join_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    LEFT JOIN (
        SELECT "o"."CustomerID"
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300
    ) AS "o0" ON "c"."CustomerID" = "o0"."CustomerID"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c0"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_with_cross_join_set_constant(bool async)
    {
        await base.Update_with_cross_join_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    CROSS JOIN (
        SELECT 1
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300
    ) AS "o0"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c0"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_with_cross_apply_set_constant(bool async)
    {
        await base.Update_with_cross_apply_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    CROSS JOIN LATERAL (
        SELECT 1
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300 AND year("o"."OrderDate") < CAST(length("c"."ContactName") AS integer)
    ) AS "o0"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c0"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_with_outer_apply_set_constant(bool async)
    {
        await base.Update_with_outer_apply_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Customers" "c0"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    LEFT JOIN LATERAL (
        SELECT 1
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300 AND year("o"."OrderDate") < CAST(length("c"."ContactName") AS integer)
    ) AS "o0" ON TRUE
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c0"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    [ConditionalTheory]
    public override async Task Update_with_cross_join_left_join_set_constant(bool async)
    {
        await base.Update_with_cross_join_left_join_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
MERGE INTO "Customers" "c2"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    CROSS JOIN (
        SELECT 1
        FROM "Customers" "c0"
        WHERE "c0"."City" LIKE 'S%'
    ) AS "c1"
    LEFT JOIN (
        SELECT "o"."CustomerID"
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300
    ) AS "o0" ON "c"."CustomerID" = "o0"."CustomerID"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c2"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    [ConditionalTheory]
    public override async Task Update_with_cross_join_cross_apply_set_constant(bool async)
    {
        await base.Update_with_cross_join_cross_apply_set_constant(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Customers" "c2"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    CROSS JOIN (
        SELECT 1
        FROM "Customers" "c0"
        WHERE "c0"."City" LIKE 'S%'
    ) AS "c1"
    CROSS JOIN LATERAL (
        SELECT 1
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300 AND year("o"."OrderDate") < CAST(length("c"."ContactName") AS integer)
    ) AS "o0"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c2"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    [ConditionalTheory]
    public override async Task Update_with_cross_join_outer_apply_set_constant(bool async)
    {
        await base.Update_with_cross_join_outer_apply_set_constant(async);

                                AssertExecuteUpdateSql(
                    """
MERGE INTO "Customers" "c2"
USING (
    SELECT DISTINCT "c"."CustomerID"
    FROM "Customers" "c"
    CROSS JOIN (
        SELECT 1
        FROM "Customers" "c0"
        WHERE "c0"."City" LIKE 'S%'
    ) AS "c1"
    LEFT JOIN LATERAL (
        SELECT 1
        FROM "Orders" "o"
        WHERE "o"."OrderID" < 10300 AND year("o"."OrderDate") < CAST(length("c"."ContactName") AS integer)
    ) AS "o0" ON TRUE
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c2"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "ContactName" = 'Updated'
""");
    }

    public override async Task Update_FromSql_set_constant(bool async)
    {
        await base.Update_FromSql_set_constant(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_Where_SelectMany_subquery_set_null(bool async)
    {
        await base.Update_Where_SelectMany_subquery_set_null(async);

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Orders" "o1"
USING (
    SELECT DISTINCT "o0"."OrderID"
    FROM "Customers" "c"
    INNER JOIN (
        SELECT "o"."OrderID", "o"."CustomerID"
        FROM "Orders" "o"
        WHERE year("o"."OrderDate") = 1997
    ) AS "o0" ON "c"."CustomerID" = "o0"."CustomerID"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "o1"."OrderID" = "s"."OrderID"
WHEN MATCHED THEN UPDATE
SET "OrderDate" = NULL
""");
    }

    public override async Task Update_Where_Join_set_property_from_joined_single_result_table(bool async)
    {
        await base.Update_Where_Join_set_property_from_joined_single_result_table(async);

                AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "City" = COALESCE(CAST(year((
    SELECT "o"."OrderDate"
    FROM "Orders" "o"
    WHERE "c"."CustomerID" = "o"."CustomerID"
    ORDER BY "o"."OrderDate" DESC NULLS LAST
    LIMIT 1)) AS text), '')
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    public override async Task Update_Where_Join_set_property_from_joined_table(bool async)
    {
        await base.Update_Where_Join_set_property_from_joined_table(async);

                                AssertExecuteUpdateSql(
                    """
MERGE INTO "Customers" "c2"
USING (
    SELECT DISTINCT "c"."CustomerID", "c1"."City" AS "City0"
    FROM "Customers" "c"
    CROSS JOIN (
        SELECT "c0"."City"
        FROM "Customers" "c0"
        WHERE "c0"."CustomerID" = 'ALFKI'
    ) AS "c1"
    WHERE "c"."CustomerID" LIKE 'F%'
) AS "s"
ON "c2"."CustomerID" = "s"."CustomerID"
WHEN MATCHED THEN UPDATE
SET "City" = "s"."City0"
""");
    }

    public override async Task Update_Where_Join_set_property_from_joined_single_result_scalar(bool async)
    {
        await base.Update_Where_Join_set_property_from_joined_single_result_scalar(async);

                AssertExecuteUpdateSql(
            """
UPDATE "Customers" "c"
SET "City" = COALESCE(CAST(year((
    SELECT "o"."OrderDate"
    FROM "Orders" "o"
    WHERE "c"."CustomerID" = "o"."CustomerID"
    ORDER BY "o"."OrderDate" DESC NULLS LAST
    LIMIT 1)) AS text), '')
WHERE "c"."CustomerID" LIKE 'F%'
""");
    }

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override async Task Update_with_two_inner_joins(bool async)
    {
        await AssertUpdate(
            async,
            ss => ss
                .Set<OrderDetail>()
                .Where(od => od.Product.Discontinued && od.Order.OrderDate > new DateTime(1990, 1, 1)),
            e => e,
            s => s.SetProperty(od => od.Quantity, 1),
            rowsAffectedCount: 228,
            (b, a) => Assert.All(a, od => Assert.Equal(1, od.Quantity)));

                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Order Details" "o1"
USING (
    SELECT DISTINCT "o"."OrderID", "o"."ProductID"
    FROM "Order Details" "o"
    INNER JOIN "Products" "p" ON "o"."ProductID" = "p"."ProductID"
    INNER JOIN "Orders" "o0" ON "o"."OrderID" = "o0"."OrderID"
    WHERE "p"."Discontinued" AND "o0"."OrderDate" > TIMESTAMP '1990-01-01 00:00:00'
) AS "s"
ON "o1"."OrderID" = "s"."OrderID" AND "o1"."ProductID" = "s"."ProductID"
WHEN MATCHED THEN UPDATE
SET "Quantity" = CAST(1 AS smallint)
""");
    }

    [ConditionalFact]
    public virtual void Check_all_tests_overridden()
        => TestHelpers.AssertAllMethodsOverridden(GetType());

    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);

    private void AssertExecuteUpdateSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected, forUpdate: true);
}
