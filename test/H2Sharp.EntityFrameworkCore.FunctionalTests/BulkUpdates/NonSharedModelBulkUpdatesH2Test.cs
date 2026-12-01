using Microsoft.EntityFrameworkCore.BulkUpdates;
using H2Sharp.EntityFrameworkCore.TestUtilities;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.Update;

public class NonSharedModelBulkUpdatesH2Test : NonSharedModelBulkUpdatesRelationalTestBase
{
    protected override ITestStoreFactory TestStoreFactory
        => H2TestStoreFactory.Instance;

    protected override string StoreName
        => "NonSharedModelBulkUpdates";

    [ConditionalFact]
    public virtual void Check_all_tests_overridden()
        => TestHelpers.AssertAllMethodsOverridden(GetType());

    public override async Task Delete_aggregate_root_when_eager_loaded_owned_collection(bool async)
    {
        await base.Delete_aggregate_root_when_eager_loaded_owned_collection(async);

        AssertSql(
            """
DELETE FROM "Owner" "o"
""");
    }

    public override async Task Delete_with_owned_collection_and_non_natively_translatable_query(bool async)
    {
        await base.Delete_with_owned_collection_and_non_natively_translatable_query(async);

        AssertSql(
            """
$__p_0='1'

DELETE FROM "Owner" "o"
WHERE "o"."Id" IN (
    SELECT "o0"."Id"
    FROM "Owner" "o0"
    ORDER BY "o0"."Title" NULLS FIRST
    OFFSET $__p_0
)
""");
    }

    public override async Task Delete_aggregate_root_when_table_sharing_with_owned(bool async)
    {
        await base.Delete_aggregate_root_when_table_sharing_with_owned(async);

        AssertSql(
            """
DELETE FROM "Owner" "o"
""");
    }

    public override async Task Replace_ColumnExpression_in_column_setter(bool async)
    {
        await base.Replace_ColumnExpression_in_column_setter(async);

        AssertSql(
            """
MERGE INTO "OwnedCollection" "o1"
USING (
    SELECT DISTINCT "o0"."OwnerId", "o0"."Id"
    FROM "Owner" "o"
    INNER JOIN "OwnedCollection" "o0" ON "o"."Id" = "o0"."OwnerId"
) AS "s"
ON "o1"."OwnerId" = "s"."OwnerId" AND "o1"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "Value" = 'SomeValue'
""");
    }

    public override async Task Delete_aggregate_root_when_table_sharing_with_non_owned_throws(bool async)
    {
        await base.Delete_aggregate_root_when_table_sharing_with_non_owned_throws(async);

        AssertSql();
    }

    public override async Task Update_non_owned_property_on_entity_with_owned(bool async)
    {
        await base.Update_non_owned_property_on_entity_with_owned(async);

        AssertSql(
            """
UPDATE "Owner" "o"
SET "Title" = 'SomeValue'
""");
    }

    public override async Task Delete_predicate_based_on_optional_navigation(bool async)
    {
        await base.Delete_predicate_based_on_optional_navigation(async);

        AssertSql(
            """
DELETE FROM "Posts" "p"
WHERE "p"."Id" IN (
    SELECT "p0"."Id"
    FROM "Posts" "p0"
    LEFT JOIN "Blogs" "b" ON "p0"."BlogId" = "b"."Id"
    WHERE "b"."Title" LIKE 'Arthur%'
)
""");
    }

    public override async Task Update_non_owned_property_on_entity_with_owned2(bool async)
    {
        await base.Update_non_owned_property_on_entity_with_owned2(async);

                AssertSql(
            """
UPDATE "Owner" "o"
SET "Title" = CONCAT(COALESCE("o"."Title", ''), '_Suffix')
""");
    }

    public override async Task Update_non_owned_property_on_entity_with_owned_in_join(bool async)
    {
        await base.Update_non_owned_property_on_entity_with_owned_in_join(async);

        AssertSql(
            """
MERGE INTO "Owner" "o1"
USING (
    SELECT DISTINCT "o"."Id"
    FROM "Owner" "o"
    INNER JOIN "Owner" "o0" ON "o"."Id" = "o0"."Id"
) AS "s"
ON "o1"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "Title" = 'NewValue'
""");
    }

    public override async Task Update_owned_and_non_owned_properties_with_table_sharing(bool async)
    {
        await base.Update_owned_and_non_owned_properties_with_table_sharing(async);

                AssertSql(
            """
UPDATE "Owner" "o"
SET "OwnedReference_Number" = CAST(length("o"."Title") AS integer),
    "Title" = COALESCE(CAST("o"."OwnedReference_Number" AS text), '')
""");
    }

    public override async Task Update_main_table_in_entity_with_entity_splitting(bool async)
    {
        // Overridden/duplicated because we update DateTime, which H2 requires to be a UTC timestamp
        var contextFactory = await InitializeAsync<DbContext>(
            onModelCreating: mb => mb.Entity<Blog>()
                .ToTable("Blogs")
                .SplitToTable(
                    "BlogsPart1", tb =>
                    {
                        tb.Property(b => b.Title);
                        tb.Property(b => b.Rating);
                    }),
            seed: async context =>
            {
                context.Set<Blog>().Add(new Blog { Title = "SomeBlog" });
                await context.SaveChangesAsync();
            });

        await AssertUpdate(
            async,
            contextFactory.CreateContext,
            ss => ss.Set<Blog>(),
            s => s.SetProperty(b => b.CreationTimestamp, b => new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            rowsAffectedCount: 1);

        AssertSql(
            """
MERGE INTO "Blogs" "b0"
USING (
    SELECT DISTINCT "b"."Id"
    FROM "Blogs" "b"
) AS "s"
ON "b0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "CreationTimestamp" = TIMESTAMP '2020-01-01 00:00:00'
""");
    }

    public override async Task Update_non_main_table_in_entity_with_entity_splitting(bool async)
    {
        await base.Update_non_main_table_in_entity_with_entity_splitting(async);

        AssertSql(
            """
MERGE INTO "BlogsPart1" "b0"
USING (
    SELECT DISTINCT "b"."Id", "b0"."Rating", "b0"."Title"
    FROM "Blogs" "b"
    INNER JOIN "BlogsPart1" "b0" ON "b"."Id" = "b0"."Id"
) AS "s"
ON "b0"."Id" = "s"."Id"
WHEN MATCHED THEN UPDATE
SET "Rating" = CAST(length("s"."Title") AS integer),
    "Title" = CAST("s"."Rating" AS text)
""");
    }

    public override async Task Delete_entity_with_auto_include(bool async)
    {
        await base.Delete_entity_with_auto_include(async);

        AssertSql(
            """
DELETE FROM "Context30572_Principal" "c"
WHERE "c"."Id" IN (
    SELECT "c0"."Id"
    FROM "Context30572_Principal" "c0"
    LEFT JOIN "Context30572_Dependent" "c1" ON "c0"."DependentId" = "c1"."Id"
)
""");
    }

    public override async Task Update_with_alias_uniquification_in_setter_subquery(bool async)
    {
        await base.Update_with_alias_uniquification_in_setter_subquery(async);

                AssertSql(
            """
UPDATE "Orders" "o"
SET "Total" = (
    SELECT CAST(COALESCE(sum("o0"."Amount"), 0) AS integer)
    FROM "OrderProduct" "o0"
    WHERE "o"."Id" = "o0"."OrderId")
WHERE "o"."Id" = 1
""");
    }

    [ConditionalTheory] // #3001
    [MemberData(nameof(IsAsyncData))]
    public virtual async Task Update_with_primitive_collection_in_value_selector(bool async)
    {
        var contextFactory = await InitializeAsync<Context3001>(
            seed: async ctx =>
            {
                ctx.AddRange(new EntityWithPrimitiveCollection { Tags = ["tag1", "tag2"] });
                await ctx.SaveChangesAsync();
            });

        await AssertUpdate(
            async,
            contextFactory.CreateContext,
            ss => ss.EntitiesWithPrimitiveCollection,
            s => s.SetProperty(x => x.Tags, x => x.Tags.Append("another_tag")),
            rowsAffectedCount: 1);
    }

    protected class Context3001(DbContextOptions options) : DbContext(options)
    {
        public DbSet<EntityWithPrimitiveCollection> EntitiesWithPrimitiveCollection { get; set; }
    }

    protected class EntityWithPrimitiveCollection
    {
        public int Id { get; set; }
        public List<string> Tags { get; set; }
    }

    private void AssertSql(params string[] expected)
        => TestSqlLoggerFactory.AssertBaseline(expected);

    private void AssertExecuteUpdateSql(params string[] expected)
        => TestSqlLoggerFactory.AssertBaseline(expected, forUpdate: true);
}
