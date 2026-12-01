using H2Sharp;

using Microsoft.EntityFrameworkCore.BulkUpdates;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.BulkUpdates;

public class TPHInheritanceBulkUpdatesH2Test(
    TPHInheritanceBulkUpdatesH2Fixture fixture,
    ITestOutputHelper testOutputHelper)
    : TPHInheritanceBulkUpdatesTestBase<TPHInheritanceBulkUpdatesH2Fixture>(fixture, testOutputHelper)
{
    public override async Task Delete_where_hierarchy(bool async)
    {
        await base.Delete_where_hierarchy(async);

        AssertSql(
            """
DELETE FROM "Animals" "a"
WHERE "a"."Name" = 'Great spotted kiwi'
""");
    }

    public override async Task Delete_where_hierarchy_derived(bool async)
    {
        await base.Delete_where_hierarchy_derived(async);

        AssertSql(
            """
DELETE FROM "Animals" "a"
WHERE "a"."Discriminator" = 'Kiwi' AND "a"."Name" = 'Great spotted kiwi'
""");
    }

    public override async Task Delete_where_using_hierarchy(bool async)
    {
        await base.Delete_where_using_hierarchy(async);

        AssertSql(
            """
DELETE FROM "Countries" "c"
WHERE (
    SELECT CAST(count(*) AS integer)
    FROM "Animals" "a"
    WHERE "c"."Id" = "a"."CountryId" AND "a"."CountryId" > 0) > 0
""");
    }

    public override async Task Delete_where_using_hierarchy_derived(bool async)
    {
        await base.Delete_where_using_hierarchy_derived(async);

        AssertSql(
            """
DELETE FROM "Countries" "c"
WHERE (
    SELECT CAST(count(*) AS integer)
    FROM "Animals" "a"
    WHERE "c"."Id" = "a"."CountryId" AND "a"."Discriminator" = 'Kiwi' AND "a"."CountryId" > 0) > 0
""");
    }

    public override async Task Delete_where_keyless_entity_mapped_to_sql_query(bool async)
    {
        await base.Delete_where_keyless_entity_mapped_to_sql_query(async);

        AssertSql();
    }

    public override async Task Update_base_type(bool async)
    {
        await base.Update_base_type(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Animals" "a"
SET "Name" = 'Animal'
WHERE "a"."Name" = 'Great spotted kiwi'
""");
    }

    public override async Task Update_base_type_with_OfType(bool async)
    {
        await base.Update_base_type_with_OfType(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Animals" "a"
SET "Name" = 'NewBird'
WHERE "a"."Discriminator" = 'Kiwi'
""");
    }

    public override async Task Delete_where_hierarchy_subquery(bool async)
    {
        await base.Delete_where_hierarchy_subquery(async);

        AssertSql(
            """
$__p_1='3'
$__p_0='0'

DELETE FROM "Animals" "a"
WHERE "a"."Id" IN (
    SELECT "a0"."Id"
    FROM "Animals" "a0"
    WHERE "a0"."Name" = 'Great spotted kiwi'
    ORDER BY "a0"."Name" NULLS FIRST
    LIMIT $__p_1 OFFSET $__p_0
)
""");
    }

    public override async Task Delete_GroupBy_Where_Select_First(bool async)
    {
        await base.Delete_GroupBy_Where_Select_First(async);

        AssertSql(
            """
DELETE FROM "Animals" "a"
WHERE EXISTS (
    SELECT 1
    FROM "Animals" "a0"
    GROUP BY "a0"."CountryId"
    HAVING CAST(count(*) AS integer) < 3 AND (
        SELECT "a1"."Id"
        FROM "Animals" "a1"
        WHERE "a0"."CountryId" = "a1"."CountryId"
        LIMIT 1) = "a"."Id")
""");
    }

    public override async Task Delete_GroupBy_Where_Select_First_2(bool async)
    {
        await base.Delete_GroupBy_Where_Select_First_2(async);

        AssertSql();
    }

    // The model's self-referencing FK rejects the rows selected by this delete. H2 2.5
    // rejects the same statement: deleting a row another selected row points at is an
    // integrity violation, and the reference reports it rather than deferring the check.
    public override async Task Delete_GroupBy_Where_Select_First_3(bool async)
    {
        await Assert.ThrowsAsync<H2SharpException>(() => base.Delete_GroupBy_Where_Select_First_3(async));

        AssertSql(
            """
DELETE FROM "Animals" "a"
WHERE "a"."Id" IN (
    SELECT (
        SELECT "a1"."Id"
        FROM "Animals" "a1"
        WHERE "a0"."CountryId" = "a1"."CountryId"
        LIMIT 1)
    FROM "Animals" "a0"
    GROUP BY "a0"."CountryId"
    HAVING CAST(count(*) AS integer) < 3
)
""");
    }

    public override async Task Update_where_hierarchy_subquery(bool async)
    {
        await base.Update_where_hierarchy_subquery(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_base_property_on_derived_type(bool async)
    {
        await base.Update_base_property_on_derived_type(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Animals" "a"
SET "Name" = 'SomeOtherKiwi'
WHERE "a"."Discriminator" = 'Kiwi'
""");
    }

    public override async Task Update_derived_property_on_derived_type(bool async)
    {
        await base.Update_derived_property_on_derived_type(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Animals" "a"
SET "FoundOn" = 0
WHERE "a"."Discriminator" = 'Kiwi'
""");
    }

    public override async Task Update_base_and_derived_types(bool async)
    {
        await base.Update_base_and_derived_types(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Animals" "a"
SET "FoundOn" = 0,
    "Name" = 'Kiwi'
WHERE "a"."Discriminator" = 'Kiwi'
""");
    }

    public override async Task Update_where_using_hierarchy(bool async)
    {
        await base.Update_where_using_hierarchy(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Countries" "c"
SET "Name" = 'Monovia'
WHERE (
    SELECT CAST(count(*) AS integer)
    FROM "Animals" "a"
    WHERE "c"."Id" = "a"."CountryId" AND "a"."CountryId" > 0) > 0
""");
    }

    public override async Task Update_where_using_hierarchy_derived(bool async)
    {
        await base.Update_where_using_hierarchy_derived(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Countries" "c"
SET "Name" = 'Monovia'
WHERE (
    SELECT CAST(count(*) AS integer)
    FROM "Animals" "a"
    WHERE "c"."Id" = "a"."CountryId" AND "a"."Discriminator" = 'Kiwi' AND "a"."CountryId" > 0) > 0
""");
    }

    public override async Task Update_where_keyless_entity_mapped_to_sql_query(bool async)
    {
        await base.Update_where_keyless_entity_mapped_to_sql_query(async);

        AssertExecuteUpdateSql();
    }

    public override async Task Update_with_interface_in_property_expression(bool async)
    {
        await base.Update_with_interface_in_property_expression(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Drinks" "d"
SET "SugarGrams" = 0
WHERE "d"."Discriminator" = 1
""");
    }

    public override async Task Update_with_interface_in_EF_Property_in_property_expression(bool async)
    {
        await base.Update_with_interface_in_EF_Property_in_property_expression(async);

        AssertExecuteUpdateSql(
            """
UPDATE "Drinks" "d"
SET "SugarGrams" = 0
WHERE "d"."Discriminator" = 1
""");
    }

    [ConditionalFact]
    public virtual void Check_all_tests_overridden()
        => TestHelpers.AssertAllMethodsOverridden(GetType());

    protected override void ClearLog()
        => Fixture.TestSqlLoggerFactory.Clear();

    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);

    private void AssertExecuteUpdateSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected, forUpdate: true);
}
