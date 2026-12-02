using Microsoft.EntityFrameworkCore.TestModels.JsonQuery;
using H2Sharp.EntityFrameworkCore.TestUtilities;
using Xunit.Sdk;

using Xunit;

namespace H2Sharp.EntityFrameworkCore.Update;

public class JsonUpdateH2Test : JsonUpdateTestBase<JsonUpdateH2Test.JsonUpdateH2Fixture>
{
    public JsonUpdateH2Test(JsonUpdateH2Fixture fixture)
        : base(fixture)
    {
        ClearLog();
    }

    public override Task Add_and_update_top_level_optional_owned_collection_to_JSON(bool? value)
        // The base test reads the column with unquoted SQL; H2 folds unquoted names to upper
        // case, while the provider creates the table quoted. Use the H2 spelling here.
        => TestHelpers.ExecuteWithStrategyInTransactionAsync(
            CreateContext,
            UseTransaction,
            async context =>
            {
                var newEntity = new JsonEntityBasic
                {
                    Id = 2,
                    Name = "NewEntity",
                    OwnedCollectionRoot =
                        value.HasValue
                            ? value.Value
                                ? [new JsonOwnedRoot()]
                                : []
                            : null
                };

                context.Add(newEntity);
                ClearLog();
                await context.SaveChangesAsync();
            },
            async context =>
            {
                var newEntity = await context.JsonEntitiesBasic.SingleAsync(e => e.Id == 2);

                if (value.HasValue)
                {
                    if (value.Value)
                    {
                        Assert.Single(newEntity.OwnedCollectionRoot!);
                        newEntity.OwnedCollectionRoot = null;
                    }
                    else
                    {
                        Assert.Empty(newEntity.OwnedCollectionRoot!);
                        newEntity.OwnedCollectionRoot.Add(new JsonOwnedRoot());
                    }
                }
                else
                {
                    Assert.Null(newEntity.OwnedCollectionRoot);
                    newEntity.OwnedCollectionRoot = [];

                    // Because just setting the navigation to an empty collection currently doesn't mark it as modified.
                    context.Entry(newEntity).State = EntityState.Modified;
                }

                await context.SaveChangesAsync();

                _ = context.Database
                    .SqlQueryRaw<string>(
                        "select \"OwnedCollectionRoot\" from \"JsonEntitiesBasic\" where \"Id\" = 2")
                    .ToList();
            },
            async context =>
            {
                var newEntity = await context.JsonEntitiesBasic.SingleAsync(e => e.Id == 2);

                if (value.HasValue)
                {
                    if (value.Value)
                    {
                        Assert.Null(newEntity.OwnedCollectionRoot);
                    }
                    else
                    {
                        Assert.Single(newEntity.OwnedCollectionRoot!);
                    }
                }
                else
                {
                    Assert.Empty(newEntity.OwnedCollectionRoot);
                }
            });

    public override async Task Add_element_to_json_collection_branch()
    {
        await base.Add_element_to_json_collection_branch();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedCollectionBranch', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Add_element_to_json_collection_leaf()
    {
        await base.Add_element_to_json_collection_leaf();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedReferenceBranch.OwnedCollectionLeaf', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Add_element_to_json_collection_on_derived()
    {
        await base.Add_element_to_json_collection_on_derived();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='2'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesInheritance" SET "CollectionOnDerived" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Discriminator", "j"."Name", "j"."Fraction", "j"."CollectionOnBase", "j"."ReferenceOnBase", "j"."CollectionOnDerived", "j"."ReferenceOnDerived"
FROM "JsonEntitiesInheritance" "j"
WHERE "j"."Discriminator" = 'JsonEntityInheritanceDerived'
LIMIT 2
""");
    }

    public override async Task Add_element_to_json_collection_root()
    {
        await base.Add_element_to_json_collection_root();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Add_element_to_json_collection_root_null_navigations()
    {
        await base.Add_element_to_json_collection_root_null_navigations();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Add_entity_with_json()
    {
        await base.Add_entity_with_json();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='2'
$p3=NULL (DbType = Int32)
$p4='NewEntity'

INSERT INTO "JsonEntitiesBasic" ("OwnedReferenceRoot", "OwnedCollectionRoot", "Id", "EntityBasicId", "Name")
VALUES ($p0, $p1, $p2, $p3, $p4);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
""");
    }

    public override async Task Add_entity_with_json_null_navigations()
    {
        await base.Add_entity_with_json_null_navigations();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='2'
$p2=NULL (DbType = Int32)
$p3='NewEntity'

INSERT INTO "JsonEntitiesBasic" ("OwnedReferenceRoot", "Id", "EntityBasicId", "Name")
VALUES ($p0, $p1, $p2, $p3);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
""");
    }

    public override async Task Add_json_reference_leaf()
    {
        await base.Add_json_reference_leaf();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedCollectionBranch[0].OwnedReferenceLeaf', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Add_json_reference_root()
    {
        await base.Add_json_reference_root();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Delete_entity_with_json()
    {
        await base.Delete_entity_with_json();

                AssertSql(
            """
$p0='1'

SELECT COUNT(*) FROM OLD TABLE (DELETE FROM "JsonEntitiesBasic"
WHERE "Id" = $p0);
"""
,
            //
            """
SELECT CAST(count(*) AS integer)
FROM "JsonEntitiesBasic" "j"
""");
    }

    public override async Task Delete_json_collection_branch()
    {
        await base.Delete_json_collection_branch();

                AssertSql(
            """
$p0=NULL (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedCollectionBranch', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Delete_json_collection_root()
    {
        await base.Delete_json_collection_root();

                AssertSql(
            """
$p0=NULL (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Delete_json_reference_leaf()
    {
        await base.Delete_json_reference_leaf();

                AssertSql(
            """
$p0=NULL (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedReferenceBranch.OwnedReferenceLeaf', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Delete_json_reference_root()
    {
        await base.Delete_json_reference_root();

                AssertSql(
            """
$p0=NULL (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_element_in_json_collection_branch()
    {
        await base.Edit_element_in_json_collection_branch();

                AssertSql(
            """
$p0='2111-11-11T00:00:00' (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[0].OwnedCollectionBranch[0].Date', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_element_in_json_collection_root1()
    {
        await base.Edit_element_in_json_collection_root1();

                AssertSql(
            """
$p0='Modified' (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[0].Name', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_element_in_json_collection_root2()
    {
        await base.Edit_element_in_json_collection_root2();

                AssertSql(
            """
$p0='Modified' (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[1].Name', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_element_in_json_multiple_levels_partial_update()
    {
        await base.Edit_element_in_json_multiple_levels_partial_update();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[0].OwnedCollectionBranch', $p0, 2), "OwnedReferenceRoot" = $p1
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_element_in_json_branch_collection_and_add_element_to_the_same_collection()
    {
        await base.Edit_element_in_json_branch_collection_and_add_element_to_the_same_collection();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedCollectionBranch', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_two_elements_in_the_same_json_collection()
    {
        await base.Edit_two_elements_in_the_same_json_collection();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedCollectionBranch[0].OwnedCollectionLeaf', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_two_elements_in_the_same_json_collection_at_the_root()
    {
        await base.Edit_two_elements_in_the_same_json_collection_at_the_root();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = $p0
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_collection_element_and_reference_at_once()
    {
        await base.Edit_collection_element_and_reference_at_once();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedCollectionBranch[1]', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_single_enum_property()
    {
        await base.Edit_single_enum_property();

                AssertSql(
            """
$p0='2'
$p1='2'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[1].OwnedCollectionBranch[1].Enum', JSON_ARRAY($p0 NULL ON NULL), 0), "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedReferenceBranch.Enum', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_single_numeric_property()
    {
        await base.Edit_single_numeric_property();

                AssertSql(
            """
$p0='1024'
$p1='999'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[1].Number', JSON_ARRAY($p0 NULL ON NULL), 0), "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.Number', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_single_property_bool()
    {
        await base.Edit_single_property_bool();

                AssertSql(
            """
$p0='True'
$p1='False'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestBoolean', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestBoolean', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_byte()
    {
        await base.Edit_single_property_byte();

                AssertSql(
            """
$p0='14'
$p1='25'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestByte', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestByte', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_char()
    {
        await base.Edit_single_property_char();

                AssertSql(
            """
$p0='t' (DbType = StringFixedLength)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Reference" = ____ef_json_set("Reference", '$.TestCharacter', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_datetime()
    {
        await base.Edit_single_property_datetime();

                AssertSql(
            """
$p0='3000-01-01T12:34:56' (Nullable = false)
$p1='3000-01-01T12:34:56' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDateTime', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestDateTime', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_datetimeoffset()
    {
        await base.Edit_single_property_datetimeoffset();

                AssertSql(
            """
$p0='3000-01-01T12:34:56-04:00' (Nullable = false)
$p1='3000-01-01T12:34:56-04:00' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDateTimeOffset', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestDateTimeOffset', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_decimal()
    {
        await base.Edit_single_property_decimal();

                AssertSql(
            """
$p0='-13579.01' (DbType = String)
$p1='-13579.01' (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDecimal', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestDecimal', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_double()
    {
        await base.Edit_single_property_double();

                AssertSql(
            """
$p0='-1.23579'
$p1='-1.23579'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDouble', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestDouble', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_guid()
    {
        await base.Edit_single_property_guid();

                AssertSql(
            """
$p0='12345678-1234-4321-5555-987654321000' (Nullable = false)
$p1='12345678-1234-4321-5555-987654321000' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestGuid', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestGuid', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_int16()
    {
        await base.Edit_single_property_int16();

                AssertSql(
            """
$p0='-3234'
$p1='-3234'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestInt16', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestInt16', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_int32()
    {
        await base.Edit_single_property_int32();

                AssertSql(
            """
$p0='-3234'
$p1='-3234'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestInt32', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestInt32', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_int64()
    {
        await base.Edit_single_property_int64();

                AssertSql(
            """
$p0='-3234'
$p1='-3234'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestInt64', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestInt64', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_signed_byte()
    {
        await base.Edit_single_property_signed_byte();

                AssertSql(
            """
$p0='-108'
$p1='-108'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestSignedByte', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestSignedByte', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_single()
    {
        await base.Edit_single_property_single();

                AssertSql(
            """
$p0='-7.234'
$p1='-7.234'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestSingle', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestSingle', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_timespan()
    {
        await base.Edit_single_property_timespan();

                AssertSql(
            """
$p0='0 10:01:01.007' (Nullable = false)
$p1='0 10:01:01.007' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestTimeSpan', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestTimeSpan', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_uint16()
    {
        await base.Edit_single_property_uint16();

                AssertSql(
            """
$p0='1534'
$p1='1534'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestUnsignedInt16', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestUnsignedInt16', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_uint32()
    {
        await base.Edit_single_property_uint32();

                AssertSql(
            """
$p0='1237775789'
$p1='1237775789'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestUnsignedInt32', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestUnsignedInt32', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_uint64()
    {
        await base.Edit_single_property_uint64();

                AssertSql(
            """
$p0='1234555555123456789' (DbType = String)
$p1='1234555555123456789' (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestUnsignedInt64', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestUnsignedInt64', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_int32()
    {
        await base.Edit_single_property_nullable_int32();

                AssertSql(
            """
$p0='122354'
$p1='64528'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableInt32', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableInt32', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_int32_set_to_null()
    {
        await base.Edit_single_property_nullable_int32_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableInt32', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableInt32', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_enum()
    {
        await base.Edit_single_property_enum();

                AssertSql(
            """
$p0='-3'
$p1='-3'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestEnum', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestEnum', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_enum_with_int_converter()
    {
        await base.Edit_single_property_enum_with_int_converter();

                AssertSql(
            """
$p0='-3'
$p1='-3'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestEnumWithIntConverter', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestEnumWithIntConverter', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_enum()
    {
        await base.Edit_single_property_nullable_enum();

                AssertSql(
            """
$p0='-3'
$p1='-3'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestEnum', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestEnum', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_enum_set_to_null()
    {
        await base.Edit_single_property_nullable_enum_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnum', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnum', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_enum_with_int_converter()
    {
        await base.Edit_single_property_nullable_enum_with_int_converter();

                AssertSql(
            """
$p0='-1'
$p1='-3'
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithIntConverter', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithIntConverter', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_enum_with_int_converter_set_to_null()
    {
        await base.Edit_single_property_nullable_enum_with_int_converter_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithIntConverter', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithIntConverter', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_enum_with_converter_that_handles_nulls()
    {
        await base.Edit_single_property_nullable_enum_with_converter_that_handles_nulls();

                AssertSql(
            """
$p0='Three' (Nullable = false)
$p1='One' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithConverterThatHandlesNulls', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithConverterThatHandlesNulls', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_nullable_enum_with_converter_that_handles_nulls_set_to_null()
    {
        await base.Edit_single_property_nullable_enum_with_converter_that_handles_nulls_set_to_null();

                AssertSql(
            """
$p0='Null' (Nullable = false)
$p1='Null' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithConverterThatHandlesNulls', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithConverterThatHandlesNulls', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_two_properties_on_same_entity_updates_the_entire_entity()
    {
        await base.Edit_two_properties_on_same_entity_updates_the_entire_entity();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0]', $p0, 2), "Reference" = $p1
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_a_scalar_property_and_reference_navigation_on_the_same_entity()
    {
        await base.Edit_a_scalar_property_and_reference_navigation_on_the_same_entity();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedReferenceBranch', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_a_scalar_property_and_collection_navigation_on_the_same_entity()
    {
        await base.Edit_a_scalar_property_and_collection_navigation_on_the_same_entity();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedReferenceBranch', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_a_scalar_property_and_another_property_behind_reference_navigation_on_the_same_entity()
    {
        await base.Edit_a_scalar_property_and_another_property_behind_reference_navigation_on_the_same_entity();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.OwnedReferenceBranch', $p0, 2)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_single_property_with_converter_bool_to_int_zero_one()
    {
        await base.Edit_single_property_with_converter_bool_to_int_zero_one();

                AssertSql(
            """
$p0='0'
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesConverters" SET "Reference" = ____ef_json_set("Reference", '$.BoolConvertedToIntZeroOne', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Reference"
FROM "JsonEntitiesConverters" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_with_converter_bool_to_string_True_False()
    {
        await base.Edit_single_property_with_converter_bool_to_string_True_False();

                AssertSql(
            """
$p0='True' (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesConverters" SET "Reference" = ____ef_json_set("Reference", '$.BoolConvertedToStringTrueFalse', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Reference"
FROM "JsonEntitiesConverters" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_with_converter_bool_to_string_Y_N()
    {
        await base.Edit_single_property_with_converter_bool_to_string_Y_N();

                AssertSql(
            """
$p0='N' (Nullable = false)
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesConverters" SET "Reference" = ____ef_json_set("Reference", '$.BoolConvertedToStringYN', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Reference"
FROM "JsonEntitiesConverters" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_with_converter_int_zero_one_to_bool()
    {
        await base.Edit_single_property_with_converter_int_zero_one_to_bool();

                AssertSql(
            """
$p0='True'
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesConverters" SET "Reference" = ____ef_json_set("Reference", '$.IntZeroOneConvertedToBool', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Reference"
FROM "JsonEntitiesConverters" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    [ConditionalFact]
    public override async Task Edit_single_property_with_converter_string_True_False_to_bool()
    {
        await base.Edit_single_property_with_converter_string_True_False_to_bool();

                AssertSql(
            """
$p0='False'
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesConverters" SET "Reference" = ____ef_json_set("Reference", '$.StringTrueFalseConvertedToBool', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Reference"
FROM "JsonEntitiesConverters" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    [ConditionalFact]
    public override async Task Edit_single_property_with_converter_string_Y_N_to_bool()
    {
        await base.Edit_single_property_with_converter_string_Y_N_to_bool();

                AssertSql(
            """
$p0='True'
$p1='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesConverters" SET "Reference" = ____ef_json_set("Reference", '$.StringYNConvertedToBool', JSON_ARRAY($p0 NULL ON NULL), 0)
WHERE "Id" = $p1);
"""
,
            //
            """
SELECT "j"."Id", "j"."Reference"
FROM "JsonEntitiesConverters" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_numeric()
    {
        await base.Edit_single_property_collection_of_numeric();

                AssertSql(
            """
$p0='1024,2048' (Nullable = false)
$p1='999,997' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesBasic" SET "OwnedCollectionRoot" = ____ef_json_set("OwnedCollectionRoot", '$[1].Numbers', $p0, 1), "OwnedReferenceRoot" = ____ef_json_set("OwnedReferenceRoot", '$.Numbers', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."EntityBasicId", "j"."Name", "j"."OwnedCollectionRoot", "j"."OwnedReferenceRoot"
FROM "JsonEntitiesBasic" "j"
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_bool()
    {
        await base.Edit_single_property_collection_of_bool();

                AssertSql(
            """
$p0='true,true,true,false' (Nullable = false)
$p1='true,true,false' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestBooleanCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestBooleanCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_byte()
    {
        await base.Edit_single_property_collection_of_byte();

                AssertSql(
            """
$p0='Dg==' (Nullable = false)
$p1='GRo=' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestByteCollection', JSON_ARRAY($p0 NULL ON NULL), 0), "Reference" = ____ef_json_set("Reference", '$.TestByteCollection', JSON_ARRAY($p1 NULL ON NULL), 0)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }


    public override async Task Edit_single_property_collection_of_datetime()
    {
        await base.Edit_single_property_collection_of_datetime();

                AssertSql(
            """
$p0='"2000-01-01T12:34:56","3000-01-01T12:34:56","3000-01-01T12:34:56"' (Nullable = false)
$p1='"2000-01-01T12:34:56","3000-01-01T12:34:56","3000-01-01T12:34:56"' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDateTimeCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestDateTimeCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_datetimeoffset()
    {
        await base.Edit_single_property_collection_of_datetimeoffset();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDateTimeOffsetCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestDateTimeOffsetCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_decimal()
    {
        await base.Edit_single_property_collection_of_decimal();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDecimalCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestDecimalCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_double()
    {
        await base.Edit_single_property_collection_of_double();

                AssertSql(
            """
$p0='-1.23456789,1.23456789,0,-1.23579' (Nullable = false)
$p1='-1.23456789,1.23456789,0,-1.23579' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDoubleCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestDoubleCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_guid()
    {
        await base.Edit_single_property_collection_of_guid();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestGuidCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestGuidCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_int16()
    {
        await base.Edit_single_property_collection_of_int16();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestInt16Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestInt16Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_int32()
    {
        await base.Edit_single_property_collection_of_int32();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestInt32Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestInt32Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_int64()
    {
        await base.Edit_single_property_collection_of_int64();

                AssertSql(
            """
$p0='' (Nullable = false)
$p1='' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestInt64Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestInt64Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_signed_byte()
    {
        await base.Edit_single_property_collection_of_signed_byte();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestSignedByteCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestSignedByteCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_single()
    {
        await base.Edit_single_property_collection_of_single();

                AssertSql(
            """
$p0='-1.234,-1.234' (Nullable = false)
$p1='0,-1.234' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestSingleCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestSingleCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_timespan()
    {
        await base.Edit_single_property_collection_of_timespan();

                AssertSql(
            """
$p0='"0 10:09:08.007","0 10:01:01.007"' (Nullable = false)
$p1='"0 10:01:01.007","-0 09:50:51.993"' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestTimeSpanCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestTimeSpanCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_dateonly()
    {
        await base.Edit_single_property_collection_of_dateonly();

                AssertSql(
            """
$p0='"3234-01-23","0001-01-07"' (Nullable = false)
$p1='"0001-01-07","4321-01-21"' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestDateOnlyCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestDateOnlyCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_timeonly()
    {
        await base.Edit_single_property_collection_of_timeonly();

                AssertSql(
            """
$p0='"13:42:23.0000000","01:01:07.0000000"' (Nullable = false)
$p1='"01:01:07.0000000","07:17:27.0000000"' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestTimeOnlyCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestTimeOnlyCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_uint16()
    {
        await base.Edit_single_property_collection_of_uint16();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestUnsignedInt16Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestUnsignedInt16Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_uint32()
    {
        await base.Edit_single_property_collection_of_uint32();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestUnsignedInt32Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestUnsignedInt32Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_uint64()
    {
        await base.Edit_single_property_collection_of_uint64();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestUnsignedInt64Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestUnsignedInt64Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_int32()
    {
        await base.Edit_single_property_collection_of_nullable_int32();

                AssertSql(
            """
$p0='null,77' (Nullable = false)
$p1='null,-2147483648,0,null,2147483647,null,77,null' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableInt32Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestNullableInt32Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_int32_set_to_null()
    {
        await base.Edit_single_property_collection_of_nullable_int32_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableInt32Collection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestNullableInt32Collection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_enum()
    {
        await base.Edit_single_property_collection_of_enum();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestEnumCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestEnumCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_enum_with_int_converter()
    {
        await base.Edit_single_property_collection_of_enum_with_int_converter();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestEnumWithIntConverterCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestEnumWithIntConverterCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_enum()
    {
        await base.Edit_single_property_collection_of_nullable_enum();

                AssertSql(
            """
$p0='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p1='H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping.H2OwnedJsonTypeMapping+JsonTextParameterValue' (Nullable = false) (DbType = String)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestEnumCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestEnumCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_enum_set_to_null()
    {
        await base.Edit_single_property_collection_of_nullable_enum_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_enum_with_int_converter()
    {
        await base.Edit_single_property_collection_of_nullable_enum_with_int_converter();

                AssertSql(
            """
$p0='-1,null,-7,2' (Nullable = false)
$p1='-1,-3,-7,2' (Nullable = false)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithIntConverterCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithIntConverterCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_enum_with_int_converter_set_to_null()
    {
        await base.Edit_single_property_collection_of_nullable_enum_with_int_converter_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithIntConverterCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithIntConverterCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    public override async Task Edit_single_property_collection_of_nullable_enum_with_converter_that_handles_nulls_set_to_null()
    {
        await base.Edit_single_property_collection_of_nullable_enum_with_converter_that_handles_nulls_set_to_null();

                AssertSql(
            """
$p0=NULL (Nullable = false) (DbType = Int32)
$p1=NULL (Nullable = false) (DbType = Int32)
$p2='1'

SELECT COUNT(*) FROM FINAL TABLE (UPDATE "JsonEntitiesAllTypes" SET "Collection" = ____ef_json_set("Collection", '$[0].TestNullableEnumWithConverterThatHandlesNullsCollection', $p0, 1), "Reference" = ____ef_json_set("Reference", '$.TestNullableEnumWithConverterThatHandlesNullsCollection', $p1, 1)
WHERE "Id" = $p2);
"""
,
            //
            """
SELECT "j"."Id", "j"."TestBooleanCollection", "j"."TestByteCollection", "j"."TestCharacterCollection", "j"."TestDateTimeCollection", "j"."TestDateTimeOffsetCollection", "j"."TestDecimalCollection", "j"."TestDefaultStringCollection", "j"."TestDoubleCollection", "j"."TestEnumCollection", "j"."TestEnumWithIntConverterCollection", "j"."TestGuidCollection", "j"."TestInt16Collection", "j"."TestInt32Collection", "j"."TestInt64Collection", "j"."TestMaxLengthStringCollection", "j"."TestNullableEnumCollection", "j"."TestNullableEnumWithConverterThatHandlesNullsCollection", "j"."TestNullableEnumWithIntConverterCollection", "j"."TestNullableInt32Collection", "j"."TestSignedByteCollection", "j"."TestSingleCollection", "j"."TestTimeSpanCollection", "j"."TestUnsignedInt16Collection", "j"."TestUnsignedInt32Collection", "j"."TestUnsignedInt64Collection", "j"."Collection", "j"."Reference"
FROM "JsonEntitiesAllTypes" "j"
WHERE "j"."Id" = 1
LIMIT 2
""");
    }

    // https://github.com/dotnet/efcore/pull/31831/files#r1393411950


    #region Relational collections outside of JSON

    public override Task Edit_single_property_relational_collection_of_bool()
        => base.Edit_single_property_relational_collection_of_bool();

    public override Task Edit_single_property_relational_collection_of_byte()
        => base.Edit_single_property_relational_collection_of_byte();

    public override Task Edit_single_property_relational_collection_of_char()
        => base.Edit_single_property_relational_collection_of_char();

    public override Task Edit_single_property_relational_collection_of_datetimeoffset()
        => base.Edit_single_property_relational_collection_of_datetimeoffset();

    public override Task Edit_single_property_relational_collection_of_double()
        => base.Edit_single_property_relational_collection_of_double();

    public override Task Edit_single_property_relational_collection_of_enum()
        => base.Edit_single_property_relational_collection_of_enum();

    public override Task Edit_single_property_relational_collection_of_int16()
        => base.Edit_single_property_relational_collection_of_int16();

    public override Task Edit_single_property_relational_collection_of_int64()
        => base.Edit_single_property_relational_collection_of_int64();

    public override Task Edit_single_property_relational_collection_of_guid()
        => base.Edit_single_property_relational_collection_of_guid();

    public override Task Edit_single_property_relational_collection_of_nullable_enum()
        => base.Edit_single_property_relational_collection_of_nullable_enum();

    public override Task Edit_single_property_relational_collection_of_nullable_enum_set_to_null()
        => base.Edit_single_property_relational_collection_of_nullable_enum_set_to_null();

    public override Task Edit_single_property_relational_collection_of_nullable_enum_with_int_converter()
        => base.Edit_single_property_relational_collection_of_nullable_enum_with_int_converter();

    public override Task Edit_single_property_relational_collection_of_nullable_enum_with_int_converter_set_to_null()
        => base.Edit_single_property_relational_collection_of_nullable_enum_with_int_converter_set_to_null();

    public override Task Edit_single_property_relational_collection_of_nullable_int32()
        => base.Edit_single_property_relational_collection_of_nullable_int32();

    public override Task Edit_single_property_relational_collection_of_nullable_int32_set_to_null()
        => base.Edit_single_property_relational_collection_of_nullable_int32_set_to_null();

    public override Task Edit_single_property_relational_collection_of_uint16()
        => base.Edit_single_property_relational_collection_of_uint16();

    public override Task Edit_single_property_relational_collection_of_uint64()
        => base.Edit_single_property_relational_collection_of_uint64();

    public override Task Edit_single_property_collection_of_nullable_enum_with_converter_that_handles_nulls()
        => base.Edit_single_property_collection_of_nullable_enum_with_converter_that_handles_nulls();

    public override Task Edit_single_property_relational_collection_of_nullable_enum_with_converter_that_handles_nulls()
        => base.Edit_single_property_relational_collection_of_nullable_enum_with_converter_that_handles_nulls();

    #endregion

    #region Skipped tests because of nested collections outside of JSON (nested arrays not supported in PG)

    public override Task Edit_single_property_collection_of_collection_of_bool()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_char()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_double()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_int16()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_int32()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_int64()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_single()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_nullable_int32()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_nullable_int32_set_to_null()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_nullable_enum_set_to_null()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    public override Task Edit_single_property_collection_of_collection_of_nullable_enum_with_int_converter()
        => Assert.ThrowsAsync<NotEqualException>(() => base.Edit_single_property_collection_of_collection_of_bool());

    #endregion Skipped tests because of nested collections outside of JSON (nested arrays not supported in PG)

    protected override void ClearLog()
        => Fixture.TestSqlLoggerFactory.Clear();

    private void AssertSql(params string[] expected)
        => Fixture.TestSqlLoggerFactory.AssertBaseline(expected);

    public class JsonUpdateH2Fixture : JsonUpdateFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory
            => H2TestStoreFactory.Instance;

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            base.ConfigureConventions(configurationBuilder);

            // The tests seed Unspecified DateTimes, but our default mapping for DateTime is timestamptz, which requires UTC.
            // Map these properties to "timestamp without time zone".
            configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp without time zone");
            configurationBuilder.Properties<List<DateTime>>().HaveColumnType("timestamp without time zone[]");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder, DbContext context)
        {
            base.OnModelCreating(modelBuilder, context);

            // Ignore nested collections - these aren't supported on PostgreSQL (no arrays of arrays).
            // TODO: Remove these after syncing to 9.0.0-rc.1, and extending from the relational test base and fixture
            modelBuilder.Entity<JsonEntityAllTypes>(
                b =>
                {
                    b.Ignore(j => j.TestDefaultStringCollectionCollection);
                    b.Ignore(j => j.TestMaxLengthStringCollectionCollection);

                    b.Ignore(j => j.TestInt16CollectionCollection);
                    b.Ignore(j => j.TestInt32CollectionCollection);
                    b.Ignore(j => j.TestInt64CollectionCollection);
                    b.Ignore(j => j.TestDoubleCollectionCollection);
                    b.Ignore(j => j.TestSingleCollectionCollection);
                    b.Ignore(j => j.TestCharacterCollectionCollection);
                    b.Ignore(j => j.TestBooleanCollectionCollection);

                    b.Ignore(j => j.TestNullableInt32CollectionCollection);
                    b.Ignore(j => j.TestNullableEnumCollectionCollection);
                    b.Ignore(j => j.TestNullableEnumWithIntConverterCollectionCollection);
                });

            modelBuilder.Entity<JsonEntityAllTypes>().OwnsOne(
                x => x.Reference, b =>
                {
                    b.Ignore(j => j.TestDefaultStringCollectionCollection);
                    b.Ignore(j => j.TestMaxLengthStringCollectionCollection);

                    b.Ignore(j => j.TestInt16CollectionCollection);
                    b.Ignore(j => j.TestInt32CollectionCollection);
                    b.Ignore(j => j.TestInt64CollectionCollection);
                    b.Ignore(j => j.TestDoubleCollectionCollection);
                    b.Ignore(j => j.TestSingleCollectionCollection);
                    b.Ignore(j => j.TestBooleanCollectionCollection);
                    b.Ignore(j => j.TestCharacterCollectionCollection);

                    b.Ignore(j => j.TestNullableInt32CollectionCollection);
                    b.Ignore(j => j.TestNullableEnumCollectionCollection);
                    b.Ignore(j => j.TestNullableEnumWithIntConverterCollectionCollection);
                });

            modelBuilder.Entity<JsonEntityAllTypes>().OwnsMany(
                x => x.Collection, b =>
                {
                    b.Ignore(j => j.TestDefaultStringCollectionCollection);
                    b.Ignore(j => j.TestMaxLengthStringCollectionCollection);

                    b.Ignore(j => j.TestInt16CollectionCollection);
                    b.Ignore(j => j.TestInt32CollectionCollection);
                    b.Ignore(j => j.TestInt64CollectionCollection);
                    b.Ignore(j => j.TestDoubleCollectionCollection);
                    b.Ignore(j => j.TestSingleCollectionCollection);
                    b.Ignore(j => j.TestBooleanCollectionCollection);
                    b.Ignore(j => j.TestBooleanCollectionCollection);
                    b.Ignore(j => j.TestCharacterCollectionCollection);

                    b.Ignore(j => j.TestNullableInt32CollectionCollection);
                    b.Ignore(j => j.TestNullableEnumCollectionCollection);
                    b.Ignore(j => j.TestNullableEnumWithIntConverterCollectionCollection);
                });
        }
    }
}
