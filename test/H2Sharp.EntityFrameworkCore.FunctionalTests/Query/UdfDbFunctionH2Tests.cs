using H2Sharp.EntityFrameworkCore.TestUtilities;

namespace H2Sharp.EntityFrameworkCore.Query;

public class UdfDbFunctionH2Tests : UdfDbFunctionTestBase<UdfDbFunctionH2Tests.UdfH2Fixture>
{
    // ReSharper disable once UnusedParameter.Local
    public UdfDbFunctionH2Tests(UdfH2Fixture fixture, ITestOutputHelper testOutputHelper)
        : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    #region Static

    [Fact]
    public override void Scalar_Function_Extension_Method_Static()
    {
        base.Scalar_Function_Extension_Method_Static();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE "IsDate"("c"."FirstName") = FALSE
""");
    }

    [Fact]
    public override void Scalar_Function_With_Translator_Translates_Static()
    {
        base.Scalar_Function_With_Translator_Translates_Static();

        AssertSql(
            """
$__customerId_0='3'

SELECT length("c"."LastName")
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_ClientEval_Method_As_Translateable_Method_Parameter_Static()
        => base.Scalar_Function_ClientEval_Method_As_Translateable_Method_Parameter_Static();

    [Fact]
    public override void Scalar_Function_Constant_Parameter_Static()
    {
        base.Scalar_Function_Constant_Parameter_Static();

        AssertSql(
            """
$__customerId_0='1'

SELECT "CustomerOrderCount"($__customerId_0)
FROM "Customers" "c"
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Correlated_Static()
    {
        base.Scalar_Function_Anonymous_Type_Select_Correlated_Static();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"("c"."Id") AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Not_Correlated_Static()
    {
        base.Scalar_Function_Anonymous_Type_Select_Not_Correlated_Static();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"(1) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Parameter_Static()
    {
        base.Scalar_Function_Anonymous_Type_Select_Parameter_Static();

        AssertSql(
            """
$__customerId_0='1'

SELECT "c"."LastName", "CustomerOrderCount"($__customerId_0) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Nested_Static()
    {
        base.Scalar_Function_Anonymous_Type_Select_Nested_Static();

        AssertSql(
            """
$__starCount_1='3'
$__customerId_0='3'

SELECT "c"."LastName", "StarValue"($__starCount_1, "CustomerOrderCount"($__customerId_0)) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Where_Correlated_Static()
    {
        base.Scalar_Function_Where_Correlated_Static();

        AssertSql(
            """
SELECT lower(CAST("c"."Id" AS text))
FROM "Customers" "c"
WHERE "IsTopCustomer"("c"."Id")
""");
    }

    [Fact(Skip = "https://github.com/dotnet/efcore/issues/25980")]
    public override void Scalar_Function_Where_Not_Correlated_Static()
    {
        base.Scalar_Function_Where_Not_Correlated_Static();

        AssertSql(
            """
$__startDate_0='2000-04-01T00:00:00.0000000' (Nullable = true) (DbType = DateTime)

SELECT "c"."Id"
FROM "Customers" "c"
WHERE "GetCustomerWithMostOrdersAfterDate"($__startDate_0) = "c"."Id"
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Where_Parameter_Static()
    {
        base.Scalar_Function_Where_Parameter_Static();

        AssertSql(
            """
$__period_0='0'

SELECT "c"."Id"
FROM "Customers" "c"
WHERE "c"."Id" = "GetCustomerWithMostOrdersAfterDate"("GetReportingPeriodStartDate"($__period_0))
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Where_Nested_Static()
    {
        base.Scalar_Function_Where_Nested_Static();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
WHERE "c"."Id" = "GetCustomerWithMostOrdersAfterDate"("GetReportingPeriodStartDate"(0))
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Correlated_Static()
    {
        base.Scalar_Function_Let_Correlated_Static();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"("c"."Id") AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 2
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Not_Correlated_Static()
    {
        base.Scalar_Function_Let_Not_Correlated_Static();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"(2) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 2
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Not_Parameter_Static()
    {
        base.Scalar_Function_Let_Not_Parameter_Static();

        AssertSql(
            """
$__customerId_0='2'

SELECT "c"."LastName", "CustomerOrderCount"($__customerId_0) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Nested_Static()
    {
        base.Scalar_Function_Let_Nested_Static();

        AssertSql(
            """
$__starCount_1='3'
$__customerId_0='1'

SELECT "c"."LastName", "StarValue"($__starCount_1, "CustomerOrderCount"($__customerId_0)) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Nested_Function_Unwind_Client_Eval_Select_Static()
    {
        base.Scalar_Nested_Function_Unwind_Client_Eval_Select_Static();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
ORDER BY "c"."Id" NULLS FIRST
""");
    }

    [Fact]
    public override void Scalar_Nested_Function_BCL_UDF_Static()
    {
        base.Scalar_Nested_Function_BCL_UDF_Static();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
WHERE 3 = abs("CustomerOrderCount"("c"."Id"))
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Nested_Function_UDF_BCL_Static()
    {
        base.Scalar_Nested_Function_UDF_BCL_Static();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
WHERE 3 = "CustomerOrderCount"(abs("c"."Id"))
LIMIT 2
""");
    }

    [Fact]
    public override void Nullable_navigation_property_access_preserves_schema_for_sql_function()
    {
        base.Nullable_navigation_property_access_preserves_schema_for_sql_function();

        AssertSql(
            """
SELECT "IdentityString"("c"."FirstName")
FROM "Orders" "o"
INNER JOIN "Customers" "c" ON "o"."CustomerId" = "c"."Id"
ORDER BY "o"."Id" NULLS FIRST
LIMIT 1
""");
    }

    #endregion

    #region Instance

    [Fact]
    public override void Scalar_Function_Non_Static()
    {
        base.Scalar_Function_Non_Static();

        AssertSql(
            """
SELECT "StarValue"(4, "c"."Id") AS "Id", "DollarValue"(2, "c"."LastName") AS "LastName"
FROM "Customers" "c"
WHERE "c"."Id" = 1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Extension_Method_Instance()
    {
        base.Scalar_Function_Extension_Method_Instance();

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "Customers" "c"
WHERE "IsDate"("c"."FirstName") = FALSE
""");
    }

    [Fact]
    public override void Scalar_Function_With_Translator_Translates_Instance()
    {
        base.Scalar_Function_With_Translator_Translates_Instance();

        AssertSql(
            """
$__customerId_0='3'

SELECT length("c"."LastName")
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Constant_Parameter_Instance()
    {
        base.Scalar_Function_Constant_Parameter_Instance();

        AssertSql(
            """
$__customerId_1='1'

SELECT "CustomerOrderCount"($__customerId_1)
FROM "Customers" "c"
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Correlated_Instance()
    {
        base.Scalar_Function_Anonymous_Type_Select_Correlated_Instance();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"("c"."Id") AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Not_Correlated_Instance()
    {
        base.Scalar_Function_Anonymous_Type_Select_Not_Correlated_Instance();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"(1) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Parameter_Instance()
    {
        base.Scalar_Function_Anonymous_Type_Select_Parameter_Instance();

        AssertSql(
            """
$__customerId_0='1'

SELECT "c"."LastName", "CustomerOrderCount"($__customerId_0) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Anonymous_Type_Select_Nested_Instance()
    {
        base.Scalar_Function_Anonymous_Type_Select_Nested_Instance();

        AssertSql(
            """
$__starCount_2='3'
$__customerId_0='3'

SELECT "c"."LastName", "StarValue"($__starCount_2, "CustomerOrderCount"($__customerId_0)) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_0
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Where_Correlated_Instance()
    {
        base.Scalar_Function_Where_Correlated_Instance();

        AssertSql(
            """
SELECT lower(CAST("c"."Id" AS text))
FROM "Customers" "c"
WHERE "IsTopCustomer"("c"."Id")
""");
    }

    [Fact(Skip = "https://github.com/dotnet/efcore/issues/25980")]
    public override void Scalar_Function_Where_Not_Correlated_Instance()
    {
        base.Scalar_Function_Where_Not_Correlated_Instance();

        AssertSql(
            """
$__startDate_1='2000-04-01T00:00:00.0000000' (Nullable = true) (DbType = DateTime)

SELECT "c"."Id"
FROM "Customers" "c"
WHERE "GetCustomerWithMostOrdersAfterDate"($__startDate_1) = "c"."Id"
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Where_Parameter_Instance()
    {
        base.Scalar_Function_Where_Parameter_Instance();

        AssertSql(
            """
$__period_1='0'

SELECT "c"."Id"
FROM "Customers" "c"
WHERE "c"."Id" = "GetCustomerWithMostOrdersAfterDate"("GetReportingPeriodStartDate"($__period_1))
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Where_Nested_Instance()
    {
        base.Scalar_Function_Where_Nested_Instance();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
WHERE "c"."Id" = "GetCustomerWithMostOrdersAfterDate"("GetReportingPeriodStartDate"(0))
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Correlated_Instance()
    {
        base.Scalar_Function_Let_Correlated_Instance();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"("c"."Id") AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 2
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Not_Correlated_Instance()
    {
        base.Scalar_Function_Let_Not_Correlated_Instance();

        AssertSql(
            """
SELECT "c"."LastName", "CustomerOrderCount"(2) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = 2
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Not_Parameter_Instance()
    {
        base.Scalar_Function_Let_Not_Parameter_Instance();

        AssertSql(
            """
$__customerId_1='2'

SELECT "c"."LastName", "CustomerOrderCount"($__customerId_1) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Function_Let_Nested_Instance()
    {
        base.Scalar_Function_Let_Nested_Instance();

        AssertSql(
            """
$__starCount_2='3'
$__customerId_1='1'

SELECT "c"."LastName", "StarValue"($__starCount_2, "CustomerOrderCount"($__customerId_1)) AS "OrderCount"
FROM "Customers" "c"
WHERE "c"."Id" = $__customerId_1
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Nested_Function_Unwind_Client_Eval_Select_Instance()
    {
        base.Scalar_Nested_Function_Unwind_Client_Eval_Select_Instance();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
ORDER BY "c"."Id" NULLS FIRST
""");
    }

    [Fact]
    public override void Scalar_Nested_Function_BCL_UDF_Instance()
    {
        base.Scalar_Nested_Function_BCL_UDF_Instance();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
WHERE 3 = abs("CustomerOrderCount"("c"."Id"))
LIMIT 2
""");
    }

    [Fact]
    public override void Scalar_Nested_Function_UDF_BCL_Instance()
    {
        base.Scalar_Nested_Function_UDF_BCL_Instance();

        AssertSql(
            """
SELECT "c"."Id"
FROM "Customers" "c"
WHERE 3 = "CustomerOrderCount"(abs("c"."Id"))
LIMIT 2
""");
    }

    #endregion

#if RELEASE
    [ConditionalFact(Skip = "https://github.com/dotnet/efcore/pull/30388")]
    public override void Scalar_Function_with_nullable_value_return_type_throws() {}
#endif

    protected class H2UDFSqlContext(DbContextOptions options) : UDFSqlContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // IsDate is a built-in SQL Server function, that in the base class is mapped as built-in, which means we
            // don't get any quotes. We remap it as non-built-in by including a (null) schema.
            var isDateMethodInfo = typeof(UDFSqlContext).GetMethod(nameof(IsDateStatic));
            modelBuilder.HasDbFunction(isDateMethodInfo)
                .HasTranslation(
                    args => new SqlFunctionExpression(
                        schema: null,
                        "IsDate",
                        args,
                        nullable: true,
                        argumentsPropagateNullability: args.Select(_ => true).ToList(),
                        isDateMethodInfo.ReturnType,
                        typeMapping: null));

            var isDateMethodInfo2 = typeof(UDFSqlContext).GetMethod(nameof(IsDateInstance));
            modelBuilder.HasDbFunction(isDateMethodInfo2)
                .HasTranslation(
                    args => new SqlFunctionExpression(
                        schema: null,
                        "IsDate",
                        args,
                        nullable: true,
                        argumentsPropagateNullability: args.Select(_ => true).ToList(),
                        isDateMethodInfo2.ReturnType,
                        typeMapping: null));

            // Base class maps to len(), but in PostgreSQL it's called length()
            var methodInfo = typeof(UDFSqlContext).GetMethod(nameof(MyCustomLengthStatic));
            modelBuilder.HasDbFunction(methodInfo)
                .HasTranslation(
                    args => new SqlFunctionExpression(
                        "length",
                        args,
                        nullable: true,
                        argumentsPropagateNullability: args.Select(_ => true).ToList(),
                        methodInfo.ReturnType,
                        typeMapping: null));

            var methodInfo2 = typeof(UDFSqlContext).GetMethod(nameof(MyCustomLengthInstance));
            modelBuilder.HasDbFunction(methodInfo2)
                .HasTranslation(
                    args => new SqlFunctionExpression(
                        "length",
                        args,
                        nullable: true,
                        argumentsPropagateNullability: args.Select(_ => true).ToList(),
                        methodInfo2.ReturnType,
                        typeMapping: null));

            // The model attributes this function to the dbo schema. Registered .NET functions are
            // session-scoped and have no schema, so the translation drops it; H2's parser would
            // otherwise look for a schema object the engine does not create.
            var identityMethodInfo = typeof(UDFSqlContext).GetMethod(
                nameof(UDFSqlContext.IdentityString), [typeof(string)]);
            modelBuilder.HasDbFunction(identityMethodInfo)
                .HasTranslation(
                    args => new SqlFunctionExpression(
                        schema: null,
                        "IdentityString",
                        args,
                        nullable: true,
                        argumentsPropagateNullability: args.Select(_ => true).ToList(),
                        identityMethodInfo.ReturnType,
                        typeMapping: null));
        }
    }

    public class UdfH2Fixture : UdfFixtureBase
    {
        protected override string StoreName { get; } = "UDFDbFunctionH2Tests";

        protected override ITestStoreFactory TestStoreFactory
            => new H2TestStoreFactory(configureExtensions: UdfSqlFunctions.Register);

        protected override Type ContextType { get; } = typeof(H2UDFSqlContext);

        protected override void OnModelCreating(ModelBuilder modelBuilder, DbContext context)
        {
            base.OnModelCreating(modelBuilder, context);

            // We default to mapping DateTime to 'timestamp with time zone', but the seeding data has Unspecified DateTimes which aren't
            // supported. H2 spells the without-time-zone type just "timestamp".
            modelBuilder.Entity<Order>().Property(o => o.OrderDate).HasColumnType("timestamp");

            // The following should make us send a plain timestamp for these functions, but it doesn't:
            // https://github.com/dotnet/efcore/issues/25980
            var typeMappingSource = context.GetService<IRelationalTypeMappingSource>();
            modelBuilder.HasDbFunction(typeof(UDFSqlContext).GetMethod(nameof(UDFSqlContext.GetCustomerWithMostOrdersAfterDateStatic)))
                .HasParameter("startDate").Metadata.TypeMapping = typeMappingSource.GetMapping("timestamp");
            modelBuilder.HasDbFunction(typeof(UDFSqlContext).GetMethod(nameof(UDFSqlContext.GetCustomerWithMostOrdersAfterDateInstance)))
                .HasParameter("startDate").Metadata.TypeMapping = typeMappingSource.GetMapping("timestamp");
        }

        protected override async Task SeedAsync(DbContext context)
        {
            await base.SeedAsync(context);

            await context.SaveChangesAsync();
        }
    }

    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);
}
