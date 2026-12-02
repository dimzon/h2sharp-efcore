using System.Data.Common;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.Json;

namespace H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping;

/// <summary>
///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
///     the same compatibility standards as public APIs. It may be changed or removed without notice in
///     any release. You should only use it directly in your code with extreme caution and knowing that
///     doing so can result in application failures when updating to a new Entity Framework Core release.
/// </summary>
public class H2EnumTypeMapping : RelationalTypeMapping
{
    /// <summary>
    ///     Maps the CLR member values to the H2 value labels.
    /// </summary>
    /// <remarks>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </remarks>
    public virtual IReadOnlyDictionary<object, string> Labels { get; }

    /// <summary>
    ///     The unquoted store type, used when generating DDL.
    /// </summary>
    /// <remarks>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </remarks>
    public virtual string UnquotedStoreType { get; }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public static H2EnumTypeMapping Default { get; } = new();

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public H2EnumTypeMapping(
        string quotedStoreType,
        string unquotedStoreType,
        Type enumType,
        IReadOnlyDictionary<object, string> labels)
        : this(CreateParameters(quotedStoreType, enumType, labels), unquotedStoreType, labels)
    {
    }

    private static RelationalTypeMappingParameters CreateParameters(
        string quotedStoreType,
        Type enumType,
        IReadOnlyDictionary<object, string> labels)
    {
        if (!enumType.IsEnum || !enumType.IsValueType)
        {
            throw new ArgumentException($"Enum type mappings require a CLR enum. {enumType.FullName} is not an enum.");
        }

        var converter = (ValueConverter)Activator.CreateInstance(
            typeof(EnumToLabelConverter<>).MakeGenericType(enumType), labels)!;
        var jsonReaderWriter = (JsonValueReaderWriter?)Activator.CreateInstance(
            typeof(JsonPgEnumReaderWriter<>).MakeGenericType(enumType));

        return new RelationalTypeMappingParameters(
            new CoreTypeMappingParameters(
                enumType,
                converter,
                jsonValueReaderWriter: jsonReaderWriter),
            quotedStoreType);
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected H2EnumTypeMapping(
        RelationalTypeMappingParameters parameters,
        string unquotedStoreType,
        IReadOnlyDictionary<object, string> labels)
        : base(parameters)
    {
        UnquotedStoreType = unquotedStoreType;
        Labels = labels;
    }

    // This constructor exists only to support the static Default property above, which is necessary to allow code generation for compiled
    // models. The constructor creates a completely blank type mapping, which will get cloned with all the correct details.
    private H2EnumTypeMapping()
        : base("some_enum", typeof(int))
    {
        UnquotedStoreType = "some_enum";
        Labels = new Dictionary<object, string>();
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        => new H2EnumTypeMapping(parameters, UnquotedStoreType, Labels);

    /// <summary>
    ///     This method exists only to support the compiled model.
    /// </summary>
    /// <remarks>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </remarks>
    public virtual H2EnumTypeMapping Clone(string unquotedStoreType, IReadOnlyDictionary<object, string> labels)
        => new(Parameters, unquotedStoreType, labels);

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    protected override void ConfigureParameter(DbParameter parameter)
    {
        if (parameter is not H2Parameter npgsqlParameter)
        {
            throw new InvalidOperationException(
                $"H2-specific type mapping {GetType().Name} being used with non-H2 parameter type {parameter.GetType().Name}");
        }

    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    /// <remarks>
    ///     The cast is written the way H2 writes it. The short form "x::y" is PostgreSQL's and is
    ///     not in the grammar of H2 2.5 at all: the reference refuses "'a'::my_enum" with a syntax
    ///     error, and takes "CAST('a' AS my_enum)".
    /// </remarks>
    protected override string GenerateNonNullSqlLiteral(object value)
        // GenerateSqlLiteral runs the converter first, so value is normally the H2 label;
        // the dictionary lookup keeps the mapping usable when a caller passes the CLR enum.
        => Dialect.AppendEnum(
            new StringBuilder(), value is string label ? label : Labels[value], StoreType).ToString();

    // This is public for the compiled model
    /// <summary>
    ///     Maps a CLR enum member to its H2 enum label and back.
    /// </summary>
    /// <remarks>
    ///     The reference provider leaves this to the Npgsql driver, which carries the PostgreSQL enum
    ///     metadata on the wire. H2's ADO layer has no per-type metadata, so the mapping converts the
    ///     value before it reaches the parameter and after it leaves the reader; arrays use the same
    ///     converter through their element mapping.
    /// </remarks>
    private sealed class EnumToLabelConverter<T> : ValueConverter<T, string>
        where T : struct, Enum
    {
        public EnumToLabelConverter(IReadOnlyDictionary<object, string> labels)
            : base(
                value => labels[value],
                ByLabel(labels))
        {
        }

        // The label is not necessarily the CLR member name: a [Column] attribute on a member
        // renames it, so the reverse conversion goes through the same dictionary the forward
        // one uses instead of Enum.Parse.
        private static Expression<Func<string, T>> ByLabel(
            IReadOnlyDictionary<object, string> labels)
        {
            var byLabel = labels.ToDictionary(pair => pair.Value, pair => (T)pair.Key);
            return label => byLabel[label];
        }
    }

    /// <summary>
    ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
    ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
    ///     any release. You should only use it directly in your code with extreme caution and knowing that
    ///     doing so can result in application failures when updating to a new Entity Framework Core release.
    /// </summary>
    public sealed class JsonPgEnumReaderWriter<T> : JsonValueReaderWriter<T>
        where T : struct, Enum
    {
        private static readonly PropertyInfo InstanceProperty =
            ExpressionMemberHelper.Property(() => JsonPgEnumReaderWriter<T>.Instance);

        /// <summary>
        ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
        ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
        ///     any release. You should only use it directly in your code with extreme caution and knowing that
        ///     doing so can result in application failures when updating to a new Entity Framework Core release.
        /// </summary>
        public static JsonPgEnumReaderWriter<T> Instance { get; } = new();

        /// <summary>
        ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
        ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
        ///     any release. You should only use it directly in your code with extreme caution and knowing that
        ///     doing so can result in application failures when updating to a new Entity Framework Core release.
        /// </summary>
        public override T FromJsonTyped(ref Utf8JsonReaderManager manager, object? existingObject = null)
            => Enum.Parse<T>(manager.CurrentReader.GetString()!);

        /// <summary>
        ///     This is an internal API that supports the Entity Framework Core infrastructure and not subject to
        ///     the same compatibility standards as public APIs. It may be changed or removed without notice in
        ///     any release. You should only use it directly in your code with extreme caution and knowing that
        ///     doing so can result in application failures when updating to a new Entity Framework Core release.
        /// </summary>
        public override void ToJsonTyped(Utf8JsonWriter writer, T value)
            => writer.WriteStringValue(value.ToString());

        /// <inheritdoc />
        public override Expression ConstructorExpression => Expression.Property(null, InstanceProperty);
    }
}
