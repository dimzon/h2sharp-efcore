using Microsoft.EntityFrameworkCore.TestModels.Operators;
using H2Sharp.EntityFrameworkCore.TestUtilities;

using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class OperatorsQueryH2Test : OperatorsQueryTestBase
{
    protected override ITestStoreFactory TestStoreFactory
        => H2TestStoreFactory.Instance;

    protected void AssertSql(params string[] expected)
        => TestSqlLoggerFactory.AssertBaseline(expected);

    public override async Task Bitwise_and_on_expression_with_like_and_null_check_being_compared_to_false()
    {
        await base.Bitwise_and_on_expression_with_like_and_null_check_being_compared_to_false();

        AssertSql(
            """
SELECT "o"."Value" AS "Value1", "o0"."Value" AS "Value2", "o1"."Value" AS "Value3"
FROM "OperatorEntityString" "o"
CROSS JOIN "OperatorEntityString" "o0"
CROSS JOIN "OperatorEntityBool" "o1"
WHERE (("o0"."Value" LIKE 'B' AND "o0"."Value" IS NOT NULL) OR "o1"."Value") AND "o"."Value" IS NOT NULL
ORDER BY "o"."Id" NULLS FIRST, "o0"."Id" NULLS FIRST, "o1"."Id" NULLS FIRST
""");
    }

    // H2 writes bitwise operators as BITAND/BITNOT functions, not PG's infix syntax.
    [Trait("Category", "BlockedByPort")]
    public override async Task Complex_predicate_with_bitwise_and_modulo_and_negation()
    {
        await base.Complex_predicate_with_bitwise_and_modulo_and_negation();

                AssertSql(
            """
SELECT "o"."Value" AS "Value0", "o0"."Value" AS "Value1", "o1"."Value" AS "Value2", "o2"."Value" AS "Value3"
FROM "OperatorEntityLong" "o"
CROSS JOIN "OperatorEntityLong" "o0"
CROSS JOIN "OperatorEntityLong" "o1"
CROSS JOIN "OperatorEntityLong" "o2"
WHERE BITAND(("o0"."Value" % 2) / "o"."Value", ((BITOR("o2"."Value", "o1"."Value")) - "o"."Value") - "o1"."Value" * "o1"."Value") >= (("o0"."Value" / BITNOT("o2"."Value")) % 2) % (BITNOT("o"."Value") + 1)
ORDER BY "o"."Id" NULLS FIRST, "o0"."Id" NULLS FIRST, "o1"."Id" NULLS FIRST, "o2"."Id" NULLS FIRST
""");
    }

    [Trait("Category", "BlockedByPort")]
    public override async Task Complex_predicate_with_bitwise_and_arithmetic_operations()
    {
        await base.Complex_predicate_with_bitwise_and_arithmetic_operations();

                AssertSql(
            """
SELECT "o"."Value" AS "Value0", "o0"."Value" AS "Value1", "o1"."Value" AS "Value2"
FROM "OperatorEntityInt" "o"
CROSS JOIN "OperatorEntityInt" "o0"
CROSS JOIN "OperatorEntityBool" "o1"
WHERE (BITAND(BITAND("o0"."Value", "o"."Value" + "o"."Value"), "o"."Value")) / 1 > BITAND("o0"."Value", 10) AND "o1"."Value"
ORDER BY "o"."Id" NULLS FIRST, "o0"."Id" NULLS FIRST, "o1"."Id" NULLS FIRST
""");
    }

    public override async Task Or_on_two_nested_binaries_and_another_simple_comparison()
    {
        await base.Or_on_two_nested_binaries_and_another_simple_comparison();

        AssertSql(
            """
SELECT "o"."Id" AS "Id1", "o0"."Id" AS "Id2", "o1"."Id" AS "Id3", "o2"."Id" AS "Id4", "o3"."Id" AS "Id5"
FROM "OperatorEntityString" "o"
CROSS JOIN "OperatorEntityString" "o0"
CROSS JOIN "OperatorEntityString" "o1"
CROSS JOIN "OperatorEntityString" "o2"
CROSS JOIN "OperatorEntityInt" "o3"
WHERE (("o"."Value" = 'A' AND "o0"."Value" = 'A') OR ("o1"."Value" = 'B' AND "o2"."Value" = 'B')) AND "o3"."Value" = 2
ORDER BY "o"."Id" NULLS FIRST, "o0"."Id" NULLS FIRST, "o1"."Id" NULLS FIRST, "o2"."Id" NULLS FIRST, "o3"."Id" NULLS FIRST
""");
    }

    [Trait("Category", "BlockedByPort")]
    public override async Task Projection_with_not_and_negation_on_integer()
    {
        await base.Projection_with_not_and_negation_on_integer();

                AssertSql(
            """
SELECT BITNOT(-(-("o1"."Value" + "o"."Value" + 2))) % (-("o0"."Value" + "o0"."Value") - "o"."Value")
FROM "OperatorEntityLong" "o"
CROSS JOIN "OperatorEntityLong" "o0"
CROSS JOIN "OperatorEntityLong" "o1"
ORDER BY "o"."Id" NULLS FIRST, "o0"."Id" NULLS FIRST, "o1"."Id" NULLS FIRST
""");
    }

    public override async Task Negate_on_column(bool async)
    {
        await base.Negate_on_column(async);

        AssertSql(
            """
SELECT "o"."Id"
FROM "OperatorEntityInt" "o"
WHERE "o"."Id" = -"o"."Value"
""");
    }

    public override async Task Double_negate_on_column()
    {
        await base.Double_negate_on_column();

        AssertSql(
            """
SELECT "o"."Id"
FROM "OperatorEntityInt" "o"
WHERE -(-"o"."Value") = "o"."Value"
""");
    }

    public override async Task Negate_on_binary_expression(bool async)
    {
        await base.Negate_on_binary_expression(async);

        AssertSql(
            """
SELECT "o"."Id" AS "Id1", "o0"."Id" AS "Id2"
FROM "OperatorEntityInt" "o"
CROSS JOIN "OperatorEntityInt" "o0"
WHERE -"o"."Value" = -("o"."Id" + "o0"."Value")
""");
    }

    public override async Task Negate_on_like_expression(bool async)
    {
        await base.Negate_on_like_expression(async);

        AssertSql(
            """
SELECT "o"."Id"
FROM "OperatorEntityString" "o"
WHERE "o"."Value" NOT LIKE 'A%' OR "o"."Value" IS NULL
""");
    }

    // The JSON scalar needs a MemoryStream coercion the provider does not have yet.
    [Trait("Category", "BlockedByPort")]
    public override async Task Concat_and_json_scalar(bool async)
    {
        await base.Concat_and_json_scalar(async);

                AssertSql(
            """
SELECT "o"."Id", "o"."Owned"
FROM "Owner" "o"
WHERE CONCAT('Foo', ____ef_json_extract("o"."Owned", 'SomeProperty')) = 'FooBar'
LIMIT 2
""");
    }

    [ConditionalFact]
    public virtual async Task AtTimeZone_and_addition()
    {
        var contextFactory = await InitializeAsync<OperatorsContext>(
            seed: async context =>
            {
                context.Set<OperatorEntityDateTime>().AddRange(
                    new OperatorEntityDateTime { Id = 1, Value = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                    new OperatorEntityDateTime { Id = 2, Value = new DateTime(2020, 2, 1, 0, 0, 0, DateTimeKind.Utc) });
                await context.SaveChangesAsync();
            },
            onModelCreating: modelBuilder => modelBuilder.Entity<OperatorEntityDateTime>().Property(x => x.Id).ValueGeneratedNever());

        await using var context = contextFactory.CreateContext();

        var result = await context.Set<OperatorEntityDateTime>()
            .Where(b => new DateOnly(2020, 1, 15) > DateOnly.FromDateTime(b.Value.AddDays(1)))
            .SingleAsync();

        Assert.Equal(1, result.Id);

        AssertSql(
            """
SELECT "o"."Id", "o"."Value"
FROM "OperatorEntityDateTime" "o"
WHERE DATE '2020-01-15' > CAST(TIMESTAMPADD('DAY', CAST(1.0 AS DOUBLE PRECISION), "o"."Value") AS date)
LIMIT 2
""");
    }

    public class OperatorEntityDateTime : OperatorEntityBase
    {
        public DateTime Value { get; set; }
    }

    protected override async Task Seed(OperatorsContext ctx)
    {
        ctx.Set<OperatorEntityString>().AddRange(ExpectedData.OperatorEntitiesString);
        ctx.Set<OperatorEntityInt>().AddRange(ExpectedData.OperatorEntitiesInt);
        ctx.Set<OperatorEntityNullableInt>().AddRange(ExpectedData.OperatorEntitiesNullableInt);
        ctx.Set<OperatorEntityLong>().AddRange(ExpectedData.OperatorEntitiesLong);
        ctx.Set<OperatorEntityBool>().AddRange(ExpectedData.OperatorEntitiesBool);
        ctx.Set<OperatorEntityNullableBool>().AddRange(ExpectedData.OperatorEntitiesNullableBool);
        // ctx.Set<OperatorEntityDateTimeOffset>().AddRange(ExpectedData.OperatorEntitiesDateTimeOffset);

        await ctx.SaveChangesAsync();
    }
}
