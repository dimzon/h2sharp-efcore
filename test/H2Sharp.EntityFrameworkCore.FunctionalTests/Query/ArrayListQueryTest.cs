using H2Sharp.EntityFrameworkCore.TestModels.Array;

namespace H2Sharp.EntityFrameworkCore.Query;

// The engine reads ARRAY and the test-side span/List rewrite is in place, so the whole suite
// runs: all 100 tests are in the green gate.
public class ArrayListQueryTest : ArrayQueryTest<ArrayListQueryTest.ArrayListQueryFixture>
{
    public ArrayListQueryTest(ArrayListQueryFixture fixture, ITestOutputHelper testOutputHelper)
        : base(fixture, testOutputHelper)
    {
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    #region Indexers

    public override async Task Index_with_constant(bool async)
    {
        await base.Index_with_constant(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."IntList") >= 1 THEN "s"."IntList"[1]
END = 3
""");
    }

    public override async Task Index_with_parameter(bool async)
    {
        await base.Index_with_parameter(async);

        AssertSql(
            """
$__x_0='0'

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."IntList") >= $__x_0 + 1 THEN "s"."IntList"[$__x_0 + 1]
END = 3
""");
    }

    public override async Task Nullable_index_with_constant(bool async)
    {
        await base.Nullable_index_with_constant(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."NullableIntList") >= 1 THEN "s"."NullableIntList"[1]
END = 3
""");
    }

    public override async Task Nullable_value_array_index_compare_to_null(bool async)
    {
        await base.Nullable_value_array_index_compare_to_null(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."NullableIntList") >= 3 THEN "s"."NullableIntList"[3]
END IS NULL
""");
    }

    public override async Task Non_nullable_value_array_index_compare_to_null(bool async)
    {
        await base.Non_nullable_value_array_index_compare_to_null(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."IntList") >= 2 THEN "s"."IntList"[2]
END IS NULL
""");
    }

    public override async Task Nullable_reference_array_index_compare_to_null(bool async)
    {
        await base.Nullable_reference_array_index_compare_to_null(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."NullableStringList") >= 3 THEN "s"."NullableStringList"[3]
END IS NULL
""");
    }

    public override async Task Non_nullable_reference_array_index_compare_to_null(bool async)
    {
        await base.Non_nullable_reference_array_index_compare_to_null(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CASE
    WHEN CARDINALITY("s"."StringList") >= 2 THEN "s"."StringList"[2]
END IS NULL
""");
    }

    #endregion

    #region SequenceEqual

    public override async Task SequenceEqual_with_parameter(bool async)
    {
        await base.SequenceEqual_with_parameter(async);

        AssertSql("""
$__ToList_0={ '3', '4' } (DbType = Int32)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."IntList" = $__ToList_0
""");
    }

    public override async Task SequenceEqual_with_array_literal(bool async)
    {
        await base.SequenceEqual_with_array_literal(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IntArray", "s"."IntList", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArray", "s"."ValueConvertedList", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."IntList" = ARRAY[3,4]
""");
    }

    public override async Task SequenceEqual_over_nullable_with_parameter(bool async)
    {
        await base.SequenceEqual_over_nullable_with_parameter(async);

        AssertSql(
            """
$__ToList_0={ '3', '4', NULL } (DbType = Int32)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableIntList" IS NOT DISTINCT FROM $__ToList_0
""");
    }

    #endregion SequenceEqual

    #region Containment

    public override async Task Array_column_Any_equality_operator(bool async)
    {
        await base.Array_column_Any_equality_operator(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."StringList", '3')
""");
    }

    public override async Task Array_column_Any_Equals(bool async)
    {
        await base.Array_column_Any_Equals(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."StringList", '3')
""");
    }

    public override async Task Array_column_Contains_literal_item(bool async)
    {
        await base.Array_column_Contains_literal_item(async);

        AssertSql("""
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."IntList", 3)
""");
    }

    public override async Task Array_column_Contains_parameter_item(bool async)
    {
        await base.Array_column_Contains_parameter_item(async);

        AssertSql("""
$__p_0='3'

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."IntList", $__p_0)
""");
    }

    public override async Task Array_column_Contains_column_item(bool async)
    {
        await base.Array_column_Contains_column_item(async);

        AssertSql("""
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."IntList", "s"."Id" + 2)
""");
    }

    public override async Task Array_column_Contains_null_constant(bool async)
    {
        await base.Array_column_Contains_null_constant(async);

        AssertSql("""
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."NullableStringList", NULL)
""");
    }

    public override void Array_column_Contains_null_parameter_does_not_work()
    {
        using var ctx = CreateContext();

        string p = null;

        // We incorrectly miss arrays containing non-constant nulls, because detecting those
        // would prevent index use.
        Assert.Equal(
            0,
            ctx.SomeEntities.Count(e => e.StringList.Contains(p)));

        AssertSql(
            """
SELECT CAST(count(*) AS integer)
FROM "SomeEntities" "s"
WHERE array_contains("s"."StringList", NULL)
""");
    }

    public override async Task Nullable_array_column_Contains_literal_item(bool async)
    {
        await base.Nullable_array_column_Contains_literal_item(async);

        AssertSql("""
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."NullableIntList", 3)
""");
    }

    public override async Task Array_constant_Contains_column(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => new[] { "foo", "xxx" }.Contains(e.NullableText)));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableText" IN ('foo', 'xxx')
""");
    }

    public override async Task Array_param_Contains_nullable_column(bool async)
    {
        var array = new List<string> { "foo", "xxx" };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => array.Contains(e.NullableText)));

        AssertSql(
            """
$__array_0={ 'foo', 'xxx' } (DbType = String)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableText" = ANY ($__array_0) OR ("s"."NullableText" IS NULL AND COALESCE(array_contains($__array_0, NULL), FALSE))
""");
    }

    public override async Task Array_param_Contains_non_nullable_column(bool async)
    {
        var array = new List<int> { 1 };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => array.Contains(e.Id)));

        AssertSql(
            """
$__array_0={ '1' } (DbType = Int32)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."Id" = ANY ($__array_0)
""");
    }

    public override void Array_param_with_null_Contains_non_nullable_not_found()
    {
        using var ctx = CreateContext();

        var array = new List<string>
        {
            "unknown1",
            "unknown2",
            null
        };

        Assert.Equal(0, ctx.SomeEntities.Count(e => array.Contains(e.NonNullableText)));

        AssertSql(
            """
$__array_0={ 'unknown1', 'unknown2', NULL } (DbType = String)

SELECT CAST(count(*) AS integer)
FROM "SomeEntities" "s"
WHERE "s"."NonNullableText" = ANY ($__array_0)
""");
    }

    public override void Array_param_with_null_Contains_non_nullable_not_found_negated()
    {
        using var ctx = CreateContext();

        var array = new List<string>
        {
            "unknown1",
            "unknown2",
            null
        };

        Assert.Equal(2, ctx.SomeEntities.Count(e => !array.Contains(e.NonNullableText)));

        AssertSql(
            """
$__array_0={ 'unknown1', 'unknown2', NULL } (DbType = String)

SELECT CAST(count(*) AS integer)
FROM "SomeEntities" "s"
WHERE NOT ("s"."NonNullableText" = ANY ($__array_0) AND "s"."NonNullableText" = ANY ($__array_0) IS NOT NULL)
""");
    }

    public override void Array_param_with_null_Contains_nullable_not_found()
    {
        using var ctx = CreateContext();

        var array = new List<string>
        {
            "unknown1",
            "unknown2",
            null
        };

        Assert.Equal(0, ctx.SomeEntities.Count(e => array.Contains(e.NullableText)));

        AssertSql(
            """
$__array_0={ 'unknown1', 'unknown2', NULL } (DbType = String)

SELECT CAST(count(*) AS integer)
FROM "SomeEntities" "s"
WHERE "s"."NullableText" = ANY ($__array_0) OR ("s"."NullableText" IS NULL AND COALESCE(array_contains($__array_0, NULL), FALSE))
""");
    }

    public override void Array_param_with_null_Contains_nullable_not_found_negated()
    {
        using var ctx = CreateContext();

        var array = new List<string>
        {
            "unknown1",
            "unknown2",
            null
        };

        Assert.Equal(2, ctx.SomeEntities.Count(e => !array.Contains(e.NullableText)));

        AssertSql(
            """
$__array_0={ 'unknown1', 'unknown2', NULL } (DbType = String)

SELECT CAST(count(*) AS integer)
FROM "SomeEntities" "s"
WHERE NOT ("s"."NullableText" = ANY ($__array_0) AND "s"."NullableText" = ANY ($__array_0) IS NOT NULL) AND ("s"."NullableText" IS NOT NULL OR NOT (COALESCE(array_contains($__array_0, NULL), FALSE)))
""");
    }

    public override async Task Array_param_Contains_column_with_ToString(bool async)
    {
        var values = new List<string> { "1", "999" };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => values.Contains(e.Id.ToString())));

        AssertSql(
            """
$__values_0={ '1', '999' } (DbType = String)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE CAST("s"."Id" AS text) = ANY ($__values_0)
""");
    }

    public override async Task Byte_array_parameter_contains_column(bool async)
    {
        var values = new List<byte> { 20 };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => values.Contains(e.Byte)));

        AssertSql(
            """
$__values_0='0x14' (DbType = Byte)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."Byte" = ANY ($__values_0)
""");
    }

    public override async Task Array_param_Contains_value_converted_column_enum_to_int(bool async)
    {
        var array = new List<SomeEnum> { SomeEnum.Two, SomeEnum.Three };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => array.Contains(e.EnumConvertedToInt)));

        AssertSql(
            """
$__array_0={ '-2', '-3' } (DbType = Int32)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."EnumConvertedToInt" = ANY ($__array_0)
""");
    }

    public override async Task Array_param_Contains_value_converted_column_enum_to_string(bool async)
    {
        var array = new List<SomeEnum> { SomeEnum.Two, SomeEnum.Three };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => array.Contains(e.EnumConvertedToString)));

        AssertSql(
            """
$__array_0={ 'Two', 'Three' } (DbType = String)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."EnumConvertedToString" = ANY ($__array_0)
""");
    }

    public override async Task Array_param_Contains_value_converted_column_nullable_enum_to_string(bool async)
    {
        var array = new List<SomeEnum?> { SomeEnum.Two, SomeEnum.Three };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => array.Contains(e.NullableEnumConvertedToString)));

        AssertSql(
            """
$__array_0={ 'Two', 'Three' } (DbType = String)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableEnumConvertedToString" = ANY ($__array_0) OR ("s"."NullableEnumConvertedToString" IS NULL AND COALESCE(array_contains($__array_0, NULL), FALSE))
""");
    }

    public override async Task Array_param_Contains_value_converted_column_nullable_enum_to_string_with_non_nullable_lambda(bool async)
    {
        var array = new List<SomeEnum?> { SomeEnum.Two, SomeEnum.Three };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => array.Contains(e.NullableEnumConvertedToStringWithNonNullableLambda)));

        AssertSql(
            """
$__array_0={ 'Two', 'Three' } (DbType = String)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableEnumConvertedToStringWithNonNullableLambda" = ANY ($__array_0) OR ("s"."NullableEnumConvertedToStringWithNonNullableLambda" IS NULL AND COALESCE(array_contains($__array_0, NULL), FALSE))
""");
    }

    public override async Task Array_column_Contains_value_converted_param(bool async)
    {
        var item = SomeEnum.Eight;

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => e.ValueConvertedListOfEnum.Contains(item)));

        AssertSql(
            """
$__item_0='Eight' (Nullable = false)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."ValueConvertedListOfEnum", $__item_0)
""");
    }

    public override async Task Array_column_Contains_value_converted_constant(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => e.ValueConvertedListOfEnum.Contains(SomeEnum.Eight)));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."ValueConvertedListOfEnum", 'Eight')
""");
    }

    public override async Task IList_column_contains_constant(bool async)
    {
        await base.IList_column_contains_constant(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_contains("s"."IList", 10)
""");
    }

    public override async Task Array_column_Contains_in_scalar_subquery(bool async)
    {
        await base.Array_column_Contains_in_scalar_subquery(async);

        AssertSql("""
SELECT "s"."Id"
FROM "SomeEntityContainers" "s"
WHERE 3 = ANY (CAST((
    SELECT "s0"."NullableIntList"
    FROM "SomeEntities" "s0"
    WHERE "s"."Id" = "s0"."ArrayContainerEntityId"
    ORDER BY "s0"."Id" NULLS FIRST
    LIMIT 1) AS integer ARRAY))
""");
    }

    #endregion Containment

    #region Length/Count

    public override async Task Array_Length(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => e.IntList.Count == 2));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE cardinality("s"."IntList") = 2
""");
    }

    public override async Task Nullable_array_Length(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => e.NullableIntList.Count == 3));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE cardinality("s"."NullableIntList") = 3
""");
    }

    public override async Task Array_Length_on_EF_Property(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>().Where(e => EF.Property<List<int>>(e, nameof(ArrayEntity.IntList)).Count == 2));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE cardinality("s"."IntList") = 2
""");
    }

    #endregion Length/Count

    #region Any/All

    public override async Task Any_no_predicate(bool async)
    {
        await base.Any_no_predicate(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE cardinality("s"."IntList") > 0
""");
    }

    public override async Task Any_like(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => new[] { "a%", "b%", "c%" }.Any(p => EF.Functions.Like(e.NullableText, p))),
            ss => ss.Set<ArrayEntity>()
                .Where(e => new[] { "a", "b", "c" }.Any(p => e.NullableText.StartsWith(p, StringComparison.Ordinal))));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableText" LIKE 'a%' OR "s"."NullableText" LIKE 'b%' OR "s"."NullableText" LIKE 'c%'
""");
    }

    public override async Task Any_ilike(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => new[] { "a%", "b%", "c%" }.Any(p => EF.Functions.ILike(e.NullableText, p))),
            ss => ss.Set<ArrayEntity>()
                .Where(e => new[] { "a", "b", "c" }.Any(p => e.NullableText.StartsWith(p, StringComparison.OrdinalIgnoreCase))));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableText" ILIKE 'a%' OR "s"."NullableText" ILIKE 'b%' OR "s"."NullableText" ILIKE 'c%'
""");
    }

    public override async Task Any_like_anonymous(bool async)
    {
        await using var ctx = CreateContext();

        var patternsActual = new List<string>
        {
            "a%",
            "b%",
            "c%"
        };
        var patternsExpected = new List<string>
        {
            "a",
            "b",
            "c"
        };

        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => patternsActual.Any(p => EF.Functions.Like(e.NullableText, p))),
            ss => ss.Set<ArrayEntity>()
                .Where(e => patternsExpected.Any(p => e.NullableText.StartsWith(p, StringComparison.Ordinal))));

        AssertSql(
            """
$__patternsActual_1={ 'a%', 'b%', 'c%' } (DbType = String)

SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE EXISTS (
    SELECT 1
    FROM UNNEST($__patternsActual_1) "p"("value")
    WHERE "s"."NullableText" LIKE "p"."value" ESCAPE '')
""");
    }

    public override async Task All_like(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => new List<string> { "b%", "ba%" }.All(p => EF.Functions.Like(e.NullableText, p))),
            ss => ss.Set<ArrayEntity>()
                .Where(e => new List<string> { "b", "ba" }.All(p => e.NullableText.StartsWith(p, StringComparison.Ordinal))));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableText" LIKE 'b%' AND "s"."NullableText" LIKE 'ba%'
""");
    }

    public override async Task All_ilike(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => new List<string> { "B%", "ba%" }.All(p => EF.Functions.ILike(e.NullableText, p))),
            ss => ss.Set<ArrayEntity>()
                .Where(e => new List<string> { "B", "ba" }.All(p => e.NullableText.StartsWith(p, StringComparison.OrdinalIgnoreCase))));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE "s"."NullableText" ILIKE 'B%' AND "s"."NullableText" ILIKE 'ba%'
""");
    }

    #endregion Any/All

    #region Other translations

    public override async Task Append(bool async)
        // TODO: https://github.com/dotnet/efcore/issues/30669
        => await AssertTranslationFailed(() => base.Append(async));

    //         await base.Append(async);
    //
    //         AssertSql(
    // """
    // SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IntArray", "s"."IntList", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArray", "s"."ValueConvertedList", "s"."Varchar10", "s"."Varchar15"
    // FROM "SomeEntities" "s"
    // WHERE array_append("s"."IntList", 5) = ARRAY[3,4,5]
    // """);
    public override async Task Concat(bool async)
    {
        await base.Concat(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IntArray", "s"."IntList", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArray", "s"."ValueConvertedList", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE array_cat("s"."IntList", ARRAY[5,6]) = ARRAY[3,4,5,6]
""");
    }

    // Note: see NorthwindFunctionsQueryH2Test.String_Join_non_aggregate for regular use without an array column/parameter
    public override async Task String_Join_with_array_of_int_column(bool async)
    {
        await base.String_Join_with_array_of_int_column(async);

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE (SELECT COALESCE(LISTAGG(COALESCE(CAST("value" AS VARCHAR), ''), COALESCE(', ', '')) WITHIN GROUP (ORDER BY "ordinality"), '') FROM LATERAL UNNEST("s"."IntList") WITH ORDINALITY "____ef_array"("value", "ordinality")) = '3, 4'
""");
    }

    public override async Task String_Join_with_array_of_string_column(bool async)
    {
        await AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => string.Join(", ", e.StringList) == "3, 4"));

        AssertSql(
            """
SELECT "s"."Id", "s"."ArrayContainerEntityId", "s"."ArrayOfStringConvertedToDelimitedString", "s"."Byte", "s"."ByteArray", "s"."Bytea", "s"."EnumConvertedToInt", "s"."EnumConvertedToString", "s"."IList", "s"."IntArray", "s"."IntList", "s"."ListOfStringConvertedToDelimitedString", "s"."NonNullableText", "s"."NullableEnumConvertedToString", "s"."NullableEnumConvertedToStringWithNonNullableLambda", "s"."NullableIntArray", "s"."NullableIntList", "s"."NullableStringArray", "s"."NullableStringList", "s"."NullableText", "s"."StringArray", "s"."StringList", "s"."ValueConvertedArrayOfEnum", "s"."ValueConvertedListOfEnum", "s"."Varchar10", "s"."Varchar15"
FROM "SomeEntities" "s"
WHERE (SELECT COALESCE(LISTAGG(COALESCE(CAST("value" AS VARCHAR), ''), COALESCE(', ', '')) WITHIN GROUP (ORDER BY "ordinality"), '') FROM LATERAL UNNEST("s"."StringList") WITH ORDINALITY "____ef_array"("value", "ordinality")) = '3, 4'
""");
    }

    [ConditionalTheory]
    [MemberData(nameof(IsAsyncData))]
    public override async Task String_Join_disallow_non_array_type_mapped_parameter(bool async)
    {
        // This is not in ArrayQueryTest because string.Join uses another overload for string[] than for List<string> and thus
        // ArrayToListReplacingExpressionVisitor won't work.
        await AssertTranslationFailed(() => AssertQuery(
            async,
            ss => ss.Set<ArrayEntity>()
                .Where(e => string.Join(", ", e.ListOfStringConvertedToDelimitedString) == "3, 4")));
    }

    #endregion Other translations

    public class ArrayListQueryFixture : ArrayQueryFixture
    {
        protected override string StoreName
            => "ArrayListTest";
    }

    protected override Expression RewriteServerQueryExpression(Expression serverQueryExpression)
        => new ArrayToListReplacingExpressionVisitor().Visit(serverQueryExpression);

    private class ArrayToListReplacingExpressionVisitor : ExpressionVisitor
    {
        private static readonly PropertyInfo IntArray
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.IntArray));

        private static readonly PropertyInfo NullableIntArray
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.NullableIntArray));

        private static readonly PropertyInfo IntList
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.IntList));

        private static readonly PropertyInfo NullableIntList
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.NullableIntList));

        private static readonly PropertyInfo StringArray
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.StringArray));

        private static readonly PropertyInfo NullableStringArray
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.NullableStringArray));

        private static readonly PropertyInfo StringList
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.StringList));

        private static readonly PropertyInfo NullableStringList
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.NullableStringList));

        private static readonly PropertyInfo ValueConvertedArrayOfEnum
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.ValueConvertedArrayOfEnum));

        private static readonly PropertyInfo ValueConvertedListOfEnum
            = typeof(ArrayEntity).GetProperty(nameof(ArrayEntity.ValueConvertedListOfEnum));

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member == IntArray)
            {
                return Expression.MakeMemberAccess(node.Expression, IntList);
            }

            if (node.Member == NullableIntArray)
            {
                return Expression.MakeMemberAccess(node.Expression, NullableIntList);
            }

            if (node.Member == StringArray)
            {
                return Expression.MakeMemberAccess(node.Expression, StringList);
            }

            if (node.Member == NullableStringArray)
            {
                return Expression.MakeMemberAccess(node.Expression, NullableStringList);
            }

            if (node.Member == ValueConvertedArrayOfEnum)
            {
                return Expression.MakeMemberAccess(node.Expression, ValueConvertedListOfEnum);
            }

            return node;
        }

        private static Expression AsEnumerable(Expression expression)
        {
            var type = expression.Type;
            if (type.IsArray)
            {
                var toList = typeof(Enumerable)
                    .GetMethods()
                    .Single(m => m.Name == nameof(Enumerable.ToList)
                        && m.GetParameters().Length == 1
                        && m.GetParameters()[0].ParameterType.IsGenericType)
                    .MakeGenericMethod(type.GetElementType()!);
                return Expression.Call(toList, expression);
            }

            if (type.IsGenericList() || !type.IsGenericType)
            {
                return expression;
            }

            var definition = type.GetGenericTypeDefinition();
            if (definition != typeof(ReadOnlySpan<>) && definition != typeof(Span<>))
            {
                return expression;
            }

            var toArray = type.GetMethod(nameof(ReadOnlySpan<int>.ToArray), Type.EmptyTypes)
                ?? throw new InvalidOperationException($"No ToArray on {type}");
            return Expression.Call(expression, toArray);
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            var operand = Visit(node.Operand);
            if ((node.NodeType == ExpressionType.Convert || node.NodeType == ExpressionType.ConvertChecked)
                && node.Type.IsArray
                && operand.Type.IsGenericList())
            {
                return operand;
            }

            return node.Update(operand);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            // The test query is written against arrays, so C# binds Contains/SequenceEqual to
            // the span overloads. Rebuilding such a call with a List argument would throw
            // before a post-visit hook runs, so rebind before visiting the arguments.
            // The span overload is reached through an implicit array-to-span conversion; once
            // the array becomes a List that conversion no longer exists, so drop it.
            if (node.Method.Name == "op_Implicit" && node.Arguments.Count == 1)
            {
                var argument = Visit(node.Arguments[0]);
                if (argument.Type.IsGenericList() || argument.Type.IsArray)
                {
                    return argument;
                }
            }

            if (node.Object is null && node.Arguments.Count >= 2
                && (node.Method.Name == nameof(Enumerable.Contains)
                    || node.Method.Name == nameof(Enumerable.SequenceEqual)))
            {
                var first = AsEnumerable(Visit(node.Arguments[0]));
                if (first.Type.IsGenericList())
                {
                    var elementType = first.Type.GetGenericArguments()[0];
                    var second = AsEnumerable(Visit(node.Arguments[1]));
                    var method = typeof(Enumerable)
                        .GetMethods()
                        .Single(m => m.Name == node.Method.Name && m.GetParameters().Length == 2)
                        .MakeGenericMethod(elementType);
                    return Expression.Call(method, first, second);
                }
            }

            return base.VisitMethodCall(node);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            if (node.NodeType == ExpressionType.ArrayIndex)
            {
                var listExpression = Visit(node.Left);
                if (listExpression.Type.IsGenericList())
                {
                    var getItemMethod = listExpression.Type.GetMethod("get_Item", [typeof(int)])!;
                    return Expression.Call(listExpression, getItemMethod, node.Right);
                }
            }

            return base.VisitBinary(node);
        }
    }
}
