using Microsoft.EntityFrameworkCore.BulkUpdates;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.BulkUpdates;

[Trait("Category", "BlockedByPort")]
public class TPTInheritanceBulkUpdatesH2Test(
    TPTInheritanceBulkUpdatesH2Fixture fixture,
    ITestOutputHelper testOutputHelper)
    : TPTInheritanceBulkUpdatesTestBase<TPTInheritanceBulkUpdatesH2Fixture>(fixture, testOutputHelper)
{
    public override async Task Delete_where_hierarchy(bool async)
    {
        await base.Delete_where_hierarchy(async);

        AssertSql();
    }

    public override async Task Delete_where_hierarchy_derived(bool async)
    {
        await base.Delete_where_hierarchy_derived(async);

        AssertSql();
    }

    public override async Task Delete_where_using_hierarchy(bool async)
    {
        await base.Delete_where_using_hierarchy(async);

        AssertSql();
    }

    public override async Task Delete_where_using_hierarchy_derived(bool async)
    {
        await base.Delete_where_using_hierarchy_derived(async);

        AssertSql();
    }

    public override async Task Delete_where_keyless_entity_mapped_to_sql_query(bool async)
    {
        await base.Delete_where_keyless_entity_mapped_to_sql_query(async);

        AssertSql();
    }

    public override async Task Delete_where_hierarchy_subquery(bool async)
    {
        await base.Delete_where_hierarchy_subquery(async);

        AssertSql();
    }

    public override async Task Delete_GroupBy_Where_Select_First_3(bool async)
    {
        await base.Delete_GroupBy_Where_Select_First_3(async);

        AssertSql();
    }

    public override async Task Update_base_type(bool async)
    {
        await base.Update_base_type(async);

        // TODO: This over-complex SQL would get pruned after https://github.com/dotnet/efcore/issues/31083
                                                                AssertExecuteUpdateSql(
                                    """
MERGE INTO "Animals" "a0"
USING (
    SELECT DISTINCT "a"."Id"
    FROM "Animals" "a"
    WHERE "a"."Name" = 'Great spotted kiwi'
) AS "s"
ON "a0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "Name" = 'Animal'
""");
    }

    public override async Task Update_base_type_with_OfType(bool async)
    {
        await base.Update_base_type_with_OfType(async);

        // TODO: This over-complex SQL would get pruned after https://github.com/dotnet/efcore/issues/31083
                                AssertExecuteUpdateSql(
                    """
MERGE INTO "Animals" "a0"
USING "Birds" "b"
CROSS JOIN "Kiwi" "k0"
CROSS JOIN (
    SELECT "a"."Id"
    FROM "Animals" "a"
    LEFT JOIN "Kiwi" "k" ON "a"."Id" = "k"."Id"
    WHERE "k"."Id" IS NOT NULL
) AS "s"
ON "a0"."Id" = "b"."Id" AND "a0"."Id" = "k0"."Id" AND "a0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "Name" = 'NewBird'
""");
    }

    public override async Task Delete_GroupBy_Where_Select_First(bool async)
    {
        await base.Delete_GroupBy_Where_Select_First(async);

        AssertSql();
    }

    public override async Task Delete_GroupBy_Where_Select_First_2(bool async)
    {
        await base.Delete_GroupBy_Where_Select_First_2(async);

        AssertSql();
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
MERGE INTO "Animals" "a0"
USING "Birds" "b0"
CROSS JOIN "Kiwi" "k0"
CROSS JOIN (
    SELECT "a"."Id"
    FROM "Animals" "a"
    INNER JOIN "Birds" "b" ON "a"."Id" = "b"."Id"
    INNER JOIN "Kiwi" "k" ON "a"."Id" = "k"."Id"
) AS "s"
ON "a0"."Id" = "b0"."Id" AND "a0"."Id" = "k0"."Id" AND "a0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "Name" = 'SomeOtherKiwi'
""");
    }

    public override async Task Update_derived_property_on_derived_type(bool async)
    {
        await base.Update_derived_property_on_derived_type(async);

                AssertExecuteUpdateSql(
            """
MERGE INTO "Kiwi" "k0"
USING "Animals" "a0"
CROSS JOIN "Birds" "b0"
CROSS JOIN (
    SELECT "a"."Id"
    FROM "Animals" "a"
    INNER JOIN "Birds" "b" ON "a"."Id" = "b"."Id"
    INNER JOIN "Kiwi" "k" ON "a"."Id" = "k"."Id"
) AS "s"
ON "a0"."Id" = "b0"."Id" AND "a0"."Id" = "k0"."Id" AND "a0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "FoundOn" = 0
""");
    }

    public override async Task Update_base_and_derived_types(bool async)
    {
        await base.Update_base_and_derived_types(async);

        AssertExecuteUpdateSql();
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
    LEFT JOIN "Kiwi" "k" ON "a"."Id" = "k"."Id"
    WHERE "c"."Id" = "a"."CountryId" AND "k"."Id" IS NOT NULL AND "a"."CountryId" > 0) > 0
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
MERGE INTO "Coke" "c0"
USING "Drinks" "d0"
CROSS JOIN (
    SELECT "d"."Id"
    FROM "Drinks" "d"
    INNER JOIN "Coke" "c" ON "d"."Id" = "c"."Id"
) AS "s"
ON "d0"."Id" = "c0"."Id" AND "d0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "SugarGrams" = 0
""");
    }

    public override async Task Update_with_interface_in_EF_Property_in_property_expression(bool async)
    {
        await base.Update_with_interface_in_EF_Property_in_property_expression(async);

                AssertExecuteUpdateSql(
            """
MERGE INTO "Coke" "c0"
USING "Drinks" "d0"
CROSS JOIN (
    SELECT "d"."Id"
    FROM "Drinks" "d"
    INNER JOIN "Coke" "c" ON "d"."Id" = "c"."Id"
) AS "s"
ON "d0"."Id" = "c0"."Id" AND "d0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "SugarGrams" = 0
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
