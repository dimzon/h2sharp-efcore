using System.Globalization;
using System.Text;
using H2Sharp.EntityFrameworkCore.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.Metadata;
using H2Sharp.EntityFrameworkCore.Metadata.Internal;
using H2Sharp.EntityFrameworkCore.Migrations.Operations;
using H2Sharp.EntityFrameworkCore.Update.Internal;

namespace H2Sharp.EntityFrameworkCore.Migrations;

/// <summary>
///     H2-specific implementation of <see cref="MigrationsSqlGenerator" />.
/// </summary>
/// <remarks>
///     <para>
///         The service lifetime is <see cref="ServiceLifetime.Scoped" />. This means that each <see cref="DbContext" /> instance will use
///         its own instance of this service. The implementation may depend on other services registered with any lifetime. The
///         implementation does not need to be thread-safe.
///     </para>
///     <para>
///         See <see href="https://aka.ms/efcore-docs-migrations">Database migrations</see>.
///     </para>
/// </remarks>
public class H2MigrationsSqlGenerator : MigrationsSqlGenerator
{
    private IReadOnlyList<MigrationOperation> _operations = null!;
    private readonly RelationalTypeMapping _stringTypeMapping;

    /// <summary>
    ///     The backend version to target.
    /// </summary>

    /// <summary>
    ///     Creates a new <see cref="H2MigrationsSqlGenerator" /> instance.
    /// </summary>
    /// <param name="dependencies">Parameter object containing dependencies for this service.</param>
    /// <param name="npgsqlSingletonOptions">The singleton options to use.</param>
    public H2MigrationsSqlGenerator(
        MigrationsSqlGeneratorDependencies dependencies,
        IH2SingletonOptions npgsqlSingletonOptions)
        : base(dependencies)
    {
        _stringTypeMapping = dependencies.TypeMappingSource.GetMapping(typeof(string))
            ?? throw new InvalidOperationException("No string type mapping found");
    }

    /// <inheritdoc />
    public override IReadOnlyList<MigrationCommand> Generate(
        IReadOnlyList<MigrationOperation> operations,
        IModel? model = null,
        MigrationsSqlGenerationOptions options = MigrationsSqlGenerationOptions.Default)
    {
        IReadOnlyList<MigrationCommand> results;
        _operations = operations;

        try
        {
            results = base.Generate(operations, model, options);

            AddSequenceBumpingForSeeding();

            return results;
        }
        finally
        {
            _operations = null!;
        }

        void AddSequenceBumpingForSeeding()
        {
            // For all tables where we had data seeding insertions, find all columns mapped to properties with identity/serial value
            // generation strategy. We'll bump the sequences for those columns.
            var seededGeneratedColumns = operations
                .OfType<InsertDataOperation>()
                .Select(o => new { o.Schema, o.Table })
                .Distinct()
                .SelectMany(
                    t => model?.GetRelationalModel().FindTable(t.Table, t.Schema)?.Columns
                            .Where(
                                c => c.PropertyMappings.Any(
                                    p => p.Property.GetValueGenerationStrategy() is
                                        H2ValueGenerationStrategy.IdentityByDefaultColumn
                                        or H2ValueGenerationStrategy.IdentityAlwaysColumn
                                        or H2ValueGenerationStrategy.SerialColumn))
                        ?? [])
                .Distinct()
                .ToArray();

            if (!seededGeneratedColumns.Any())
            {
                return;
            }

            var builder = new MigrationCommandListBuilder(Dependencies);

            foreach (var c in seededGeneratedColumns)
            {
                var table = Dependencies.SqlGenerationHelper.DelimitIdentifier(c.Table.Name, c.Table.Schema);
                var column = Dependencies.SqlGenerationHelper.DelimitIdentifier(c.Name);
                var property = c.PropertyMappings.First(p => p.Property.GetValueGenerationStrategy() is
                    H2ValueGenerationStrategy.IdentityByDefaultColumn
                    or H2ValueGenerationStrategy.IdentityAlwaysColumn
                    or H2ValueGenerationStrategy.SerialColumn).Property;
                var descending = property.GetIdentityIncrementBy() is < 0;
                var bound = descending ? "MIN" : "MAX";
                var compare = descending ? "LEAST" : "GREATEST";
                var schemaLiteral = _stringTypeMapping.GenerateSqlLiteral(c.Table.Schema ?? "PUBLIC");
                var tableLiteral = _stringTypeMapping.GenerateSqlLiteral(c.Table.Name);
                var columnLiteral = _stringTypeMapping.GenerateSqlLiteral(c.Name);

                // H2 RESTART WITH accepts an expression. Its catalogue exposes the next identity
                // value and increment without consuming a value. Keep an already advanced identity
                // and handle descending sequences; never call PostgreSQL's setval/nextval helpers.
                builder
                    .AppendLine(
                        $"""
ALTER TABLE {table} ALTER COLUMN {column} RESTART WITH (
    SELECT {compare}(IDENTITY_BASE, COALESCE((SELECT {bound}({column}) FROM {table}) + IDENTITY_INCREMENT, IDENTITY_BASE))
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = {schemaLiteral} AND TABLE_NAME = {tableLiteral} AND COLUMN_NAME = {columnLiteral});
""");
            }

            builder.EndCommand();

            results = results.Concat(builder.GetCommandList()).ToArray();
        }
    }

    /// <inheritdoc />
    protected override void Generate(MigrationOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation is H2CreateDatabaseOperation createDatabaseOperation)
        {
            Generate(createDatabaseOperation, model, builder);
            return;
        }

        if (operation is H2DropDatabaseOperation dropDatabaseOperation)
        {
            Generate(dropDatabaseOperation, model, builder);
            return;
        }

        base.Generate(operation, model, builder);
    }

    #region Standard migrations

    /// <inheritdoc />
    protected override void Generate(
        CreateTableOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
    {
        if (!terminate && operation.Comment is not null)
        {
            throw new ArgumentException(
                $"When generating migrations SQL for {nameof(CreateTableOperation)}, can't produce unterminated SQL with comments");
        }

        builder.Append("CREATE ");

        builder
            .Append("TABLE ")
            .Append(DelimitIdentifier(operation.Name, operation.Schema))
            .AppendLine(" (");

        using (builder.Indent())
        {
            CreateTableColumns(operation, model, builder);
            CreateTableConstraints(operation, model, builder);
            builder.AppendLine();
        }

        builder.Append(")");


        // Comment on the table
        if (operation.Comment is not null)
        {
            builder.AppendLine(";");

            builder
                .Append("COMMENT ON TABLE ")
                .Append(DelimitIdentifier(operation.Name, operation.Schema))
                .Append(" IS ")
                .Append(_stringTypeMapping.GenerateSqlLiteral(operation.Comment));
        }

        // Comments on the columns
        foreach (var columnOp in operation.Columns.Where(c => c.Comment is not null))
        {
            var columnComment = columnOp.Comment;
            builder.AppendLine(";");

            builder
                .Append("COMMENT ON COLUMN ")
                .Append(DelimitIdentifier(operation.Name, operation.Schema))
                .Append(".")
                .Append(DelimitIdentifier(columnOp.Name))
                .Append(" IS ")
                .Append(_stringTypeMapping.GenerateSqlLiteral(columnComment));
        }

        if (terminate)
        {
            builder.AppendLine(";");
            EndStatement(builder);
        }
    }

    /// <inheritdoc />
    protected override void Generate(AlterTableOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        var alterTableBaseSql = $"ALTER TABLE {DelimitIdentifier(operation.Name, operation.Schema)}";
        var madeChanges = false;

        // Storage parameters
        // Comment
        if (operation.Comment != operation.OldTable.Comment)
        {
            builder
                .Append("COMMENT ON TABLE ")
                .Append(DelimitIdentifier(operation.Name, operation.Schema))
                .Append(" IS ")
                .Append(_stringTypeMapping.GenerateSqlLiteral(operation.Comment));

            builder.AppendLine(";");
            madeChanges = true;
        }

        if (madeChanges)
        {
            EndStatement(builder);
        }
    }

    /// <inheritdoc />
    protected override void Generate(
        DropColumnOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
        => base.Generate(operation, model, builder, terminate);

    /// <inheritdoc />
    protected override void Generate(
        AddColumnOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
    {
        if (!terminate && operation.Comment is not null)
        {
            throw new ArgumentException(
                $"When generating migrations SQL for {nameof(AddColumnOperation)}, can't produce unterminated SQL with comments");
        }

        if (operation[H2AnnotationNames.ValueGenerationStrategy] is H2ValueGenerationStrategy strategy)
        {
            switch (strategy)
            {
                case H2ValueGenerationStrategy.SerialColumn:
                case H2ValueGenerationStrategy.IdentityAlwaysColumn:
                case H2ValueGenerationStrategy.IdentityByDefaultColumn:
                    // NB: This gets added to all added non-nullable columns by MigrationsModelDiffer. We need to suppress
                    // it, here because PG can't have both IDENTITY/SERIAL and a DEFAULT constraint on the same column.
                    operation.DefaultValue = null;
                    break;
            }
        }

        base.Generate(operation, model, builder, terminate: false);

        if (operation.Comment is not null)
        {
            builder.AppendLine(";");

            builder
                .Append("COMMENT ON COLUMN ")
                .Append(DelimitIdentifier(operation.Table, operation.Schema))
                .Append(".")
                .Append(DelimitIdentifier(operation.Name))
                .Append(" IS ")
                .Append(_stringTypeMapping.GenerateSqlLiteral(operation.Comment));
        }

        if (terminate)
        {
            builder.AppendLine(";");
            EndStatement(builder);
        }
    }

    /// <inheritdoc />
    protected override void Generate(AlterColumnOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        var column = model?.GetRelationalModel().FindTable(operation.Table, operation.Schema)
            ?.Columns.FirstOrDefault(c => c.Name == operation.Name);


        // Note: OldColumn doesn't have Schema, Table or Name populated (https://github.com/dotnet/efcore/issues/28041), so we take these
        // from the new column (they're identical in any case).

        if (operation.ComputedColumnSql != operation.OldColumn.ComputedColumnSql
            || operation.IsStored != operation.OldColumn.IsStored)
        {
            // TODO: The following will fail if the column being altered is part of an index.
            // H2 recreates the column: rebuild the whole path when the engine grows a proper ALTER TABLE ALTER COLUMN
            // that allows us to do this cleanly.
            var dropColumnOperation = new DropColumnOperation
            {
                Schema = operation.Schema,
                Table = operation.Table,
                Name = operation.Name
            };

            if (column is not null)
            {
                dropColumnOperation.AddAnnotations(column.GetAnnotations());
            }

            Generate(dropColumnOperation, model, builder);

            var addColumnOperation = new AddColumnOperation
            {
                Schema = operation.Schema,
                Table = operation.Table,
                Name = operation.Name,
                ClrType = operation.ClrType,
                ColumnType = operation.ColumnType,
                IsUnicode = operation.IsUnicode,
                IsFixedLength = operation.IsFixedLength,
                MaxLength = operation.MaxLength,
                Precision = operation.Precision,
                Scale = operation.Scale,
                IsRowVersion = operation.IsRowVersion,
                IsNullable = operation.IsNullable,
                DefaultValue = operation.DefaultValue,
                DefaultValueSql = operation.DefaultValueSql,
                ComputedColumnSql = operation.ComputedColumnSql,
                IsStored = operation.IsStored,
                Comment = operation.Comment,
                Collation = operation.Collation
            };
            addColumnOperation.AddAnnotations(operation.GetAnnotations());
            Generate(addColumnOperation, model, builder);
            RecreateIndexes(column, operation, builder);
            builder.EndCommand();

            return;
        }

        var alterBase = $"ALTER TABLE {DelimitIdentifier(operation.Table, operation.Schema)} "
            + $"ALTER COLUMN {DelimitIdentifier(operation.Name)} ";

        // TYPE + COLLATION
        var type = NormalizeArrayStoreType(operation.ColumnType ?? GetColumnType(operation.Schema, operation.Table, operation.Name, operation, model)!)!;
        var oldType = IsOldColumnSupported(model)
            ? NormalizeArrayStoreType(operation.OldColumn.ColumnType ?? GetColumnType(operation.Schema, operation.Table, operation.Name, operation.OldColumn, model))
            : null;

        // H2 2.5 has no collation of a column: the reference reads "COLLATE" only in the
        // compatibility mode, and the catalogue of H2 2.5 has no collation of a column.
        if (operation.Collation is not null)
        {
            throw new NotSupportedException(
                "H2 2.5 has no collation of a column, so the collation of the column "
                + $"'{operation.Name}' cannot be written as SQL.");
        }

        if (type != oldType)
        {
            builder
                .Append(alterBase)
                .Append("TYPE ")
                .Append(type)
                .AppendLine(";");
        }

        if (operation is { IsNullable: true, OldColumn.IsNullable: false })
        {
            builder
                .Append(alterBase)
                .Append("DROP NOT NULL")
                .AppendLine(";");
        }
        else if (operation is { IsNullable: false, OldColumn.IsNullable: true })
        {
            // The column is being made non-nullable. Generate an update statement before doing that, to convert any existing null values to
            // the default value (otherwise the engine rejects the constraint).
            if (operation.DefaultValueSql is not null || operation.DefaultValue is not null)
            {
                string defaultValueSql;
                if (operation.DefaultValueSql is not null)
                {
                    defaultValueSql = operation.DefaultValueSql;
                }
                else
                {
                    Check.DebugAssert(operation.DefaultValue is not null, "operation.DefaultValue is not null");

                    var typeMapping = (type != null
                            ? Dependencies.TypeMappingSource.FindMapping(operation.DefaultValue.GetType(), type)
                            : null)
                        ?? Dependencies.TypeMappingSource.GetMappingForValue(operation.DefaultValue);

                    defaultValueSql = typeMapping.GenerateSqlLiteral(operation.DefaultValue);
                }

                builder
                    .Append("UPDATE ")
                    .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Table, operation.Schema))
                    .Append(" SET ")
                    .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name))
                    .Append(" = ")
                    .Append(defaultValueSql)
                    .Append(" WHERE ")
                    .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name))
                    .Append(" IS NULL")
                    .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
            }

            builder
                .Append(alterBase)
                .Append("SET NOT NULL")
                .AppendLine(";");
        }

        CheckForOldValueGenerationAnnotation(operation);

        var oldStrategy = operation.OldColumn[H2AnnotationNames.ValueGenerationStrategy] as H2ValueGenerationStrategy?;
        var newStrategy = operation[H2AnnotationNames.ValueGenerationStrategy] as H2ValueGenerationStrategy?;

        // SerialColumn is a legacy annotation, not an H2 sequence-owning column. Its H2
        // representation is BY DEFAULT identity, both when created and when altered.
        if (oldStrategy == H2ValueGenerationStrategy.SerialColumn)
        {
            oldStrategy = H2ValueGenerationStrategy.IdentityByDefaultColumn;
        }
        if (newStrategy == H2ValueGenerationStrategy.SerialColumn)
        {
            newStrategy = H2ValueGenerationStrategy.IdentityByDefaultColumn;
            operation[H2AnnotationNames.ValueGenerationStrategy] = newStrategy;
        }

        if (oldStrategy != newStrategy)
        {
            // We have a value generation strategy change

            if (oldStrategy.IsIdentity())
            {
                switch (newStrategy)
                {
                    case null:
                        // Drop the identity, converting the column to a regular int
                        builder.Append(alterBase).AppendLine("DROP IDENTITY;");
                        break;
                    case H2ValueGenerationStrategy.IdentityAlwaysColumn:
                        builder.Append(alterBase).AppendLine("SET GENERATED ALWAYS;");
                        break;
                    case H2ValueGenerationStrategy.IdentityByDefaultColumn:
                        builder.Append(alterBase).AppendLine("SET GENERATED BY DEFAULT;");
                        break;
                    default:
                        throw new NotSupportedException($"Don't know how to migrate identity column to {newStrategy}");
                }
            }
            else if (oldStrategy is null)
            {
                switch (newStrategy)
                {
                    case H2ValueGenerationStrategy.IdentityAlwaysColumn:
                    case H2ValueGenerationStrategy.IdentityByDefaultColumn:
                        var identityOptions = IdentitySequenceOptionsData.Get(operation);
                        var startWith = identityOptions.StartValue is long startValue
                            ? " START WITH " + startValue.ToString(CultureInfo.InvariantCulture)
                            : null;

                        builder.Append(alterBase).AppendLine("DROP DEFAULT;");
                        builder.Append(alterBase).Append(
                            newStrategy == H2ValueGenerationStrategy.IdentityAlwaysColumn
                                ? "SET GENERATED ALWAYS"
                                : "SET GENERATED BY DEFAULT")
                            .AppendLine(startWith + ";");
                        break;
                    default:
                        throw new NotSupportedException($"Don't know how to apply value generation strategy {newStrategy}");
                }
            }
        }

        // Identity sequence options may have changed
        if (newStrategy.IsIdentity())
        {
            var newSequenceOptions = IdentitySequenceOptionsData.Get(operation);
            var oldSequenceOptions = oldStrategy.IsIdentity()
                ? IdentitySequenceOptionsData.Get(operation.OldColumn)
                : IdentitySequenceOptionsData.Empty;

            if (newSequenceOptions.StartValue != oldSequenceOptions.StartValue)
            {
                var startValue = newSequenceOptions.StartValue ?? 1;

                builder
                    .Append(alterBase)
                    .Append("RESTART WITH ")
                    .Append(startValue.ToString(CultureInfo.InvariantCulture))
                    .AppendLine(";");
            }

            if (newSequenceOptions.IncrementBy != oldSequenceOptions.IncrementBy)
            {
                builder
                    .Append(alterBase)
                    .Append("SET INCREMENT BY ")
                    .Append(newSequenceOptions.IncrementBy.ToString(CultureInfo.InvariantCulture))
                    .AppendLine(";");
            }

            if (newSequenceOptions.MinValue != oldSequenceOptions.MinValue)
            {
                builder
                    .Append(alterBase)
                    .Append(
                        newSequenceOptions.MinValue is null
                            ? "SET NO MINVALUE"
                            : "SET MINVALUE " + newSequenceOptions.MinValue)
                    .AppendLine(";");
            }

            if (newSequenceOptions.MaxValue != oldSequenceOptions.MaxValue)
            {
                builder
                    .Append(alterBase)
                    .Append(
                        newSequenceOptions.MaxValue is null
                            ? "SET NO MAXVALUE"
                            : "SET MAXVALUE " + newSequenceOptions.MaxValue)
                    .AppendLine(";");
            }

            if (newSequenceOptions.IsCyclic != oldSequenceOptions.IsCyclic)
            {
                builder
                    .Append(alterBase)
                    .Append(
                        newSequenceOptions.IsCyclic
                            ? "SET CYCLE"
                            : "SET NO CYCLE")
                    .AppendLine(";");
            }

            if (newSequenceOptions.NumbersToCache != oldSequenceOptions.NumbersToCache)
            {
                builder
                    .Append(alterBase)
                    .Append("SET CACHE ")
                    .Append(newSequenceOptions.NumbersToCache.ToString(CultureInfo.InvariantCulture))
                    .AppendLine(";");
            }
        }

        // DEFAULT.
        // Note that defaults values for value-generated columns (identity, serial) are managed above. This is
        // only for regular columns with user-specified default settings.
        if (newStrategy is null
            && (operation.DefaultValueSql != operation.OldColumn.DefaultValueSql
                || !Equals(operation.DefaultValue, operation.OldColumn.DefaultValue)))
        {
            builder.Append(alterBase);
            if (operation.DefaultValue is not null || operation.DefaultValueSql is not null)
            {
                builder.Append("SET");
                DefaultValue(operation.DefaultValue, operation.DefaultValueSql, type, builder);
            }
            else
            {
                builder.Append("DROP DEFAULT");
            }

            builder.AppendLine(";");
        }

        // Comment
        if (operation.Comment != operation.OldColumn.Comment)
        {
            builder
                .Append("COMMENT ON COLUMN ")
                .Append(DelimitIdentifier(operation.Table, operation.Schema))
                .Append(".")
                .Append(DelimitIdentifier(operation.Name))
                .Append(" IS ")
                .Append(_stringTypeMapping.GenerateSqlLiteral(operation.Comment))
                .AppendLine(";");
        }

        EndStatement(builder);
    }

    /// <inheritdoc />
    protected override void Generate(RenameIndexOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation.NewName is not null && operation.NewName != operation.Name)
        {
            Rename(operation.Schema, operation.Name, operation.NewName, "INDEX", builder);
        }

        // N.B. indexes are always stored in the same schema as the table.
        EndStatement(builder);
    }

    /// <inheritdoc />
    protected override void Generate(RenameSequenceOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation.NewName is not null && operation.NewName != operation.Name)
        {
            // Verified against the pinned h2.jar: ALTER SEQUENCE has no RENAME TO clause.
            throw new NotSupportedException(
                "H2 2.5 cannot rename a sequence; CREATE the new sequence and DROP the old one instead.");
        }

        if (operation.NewSchema is not null && operation.NewSchema != operation.Schema)
        {
            throw new NotSupportedException(
                "H2 2.5 cannot move a sequence to another schema; ALTER SEQUENCE SET SCHEMA is not supported.");
        }

        EndStatement(builder);
    }

    /// <inheritdoc />
    protected override void SequenceOptions(
        string? schema,
        string name,
        SequenceOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool forAlter)
    {
        var intTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(int));
        var longTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(long));

        builder
            .Append(" INCREMENT BY ")
            .Append(intTypeMapping.GenerateSqlLiteral(operation.IncrementBy));

        if (operation.MinValue != null)
        {
            builder
                .Append(" MINVALUE ")
                .Append(longTypeMapping.GenerateSqlLiteral(operation.MinValue));
        }
        else if (forAlter)
        {
            builder
                .Append(" NO MINVALUE");
        }

        if (operation.MaxValue != null)
        {
            builder
                .Append(" MAXVALUE ")
                .Append(longTypeMapping.GenerateSqlLiteral(operation.MaxValue));
        }
        else if (forAlter)
        {
            builder
                .Append(" NO MAXVALUE");
        }

        builder.Append(operation.IsCyclic ? " CYCLE" : " NO CYCLE");
    }

    /// <inheritdoc />
    protected override void Generate(RestartSequenceOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        // PostgreSQL has ALTER SEQUENCE ... RESTART WITH x, which resets the current sequence value but does not change its start value
        // in the schema (so a subsequence RESTART without an argument resets it back to its original start value, not to x).
        // It also has ALTER SEQUENCE ... STARTS WITH x, which resets the schema start value but not the current value.
        // So we use both statements to reset both the current value and the schema value.
        if (operation.StartValue.HasValue)
        {
            var longTypeMapping = Dependencies.TypeMappingSource.GetMapping(typeof(long));

            builder
                .Append("ALTER SEQUENCE ")
                .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name, operation.Schema))
                .Append(" START WITH ")
                .Append(longTypeMapping.GenerateSqlLiteral(operation.StartValue.Value))
                .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

            builder
                .Append("ALTER SEQUENCE ")
                .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name, operation.Schema))
                .Append(" RESTART")
                .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        }
        else
        {
            builder
                .Append("ALTER SEQUENCE ")
                .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name, operation.Schema))
                .Append(" RESTART")
                .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        }

        EndStatement(builder);
    }

    /// <inheritdoc />
    protected override void Generate(RenameTableOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        var name = operation.Name;
        if (operation.NewName is not null && operation.NewName != operation.Name)
        {
            Rename(operation.Schema, operation.Name, operation.NewName, "TABLE", builder);

            name = operation.NewName;
        }

        if (operation.NewSchema is not null && operation.NewSchema != operation.Schema)
        {
            // Verified against the pinned h2.jar: ALTER TABLE has no SET SCHEMA clause.
            throw new NotSupportedException(
                "H2 2.5 cannot move a table to another schema; ALTER TABLE SET SCHEMA is not supported.");
        }

        EndStatement(builder);
    }

    /// <inheritdoc />
    protected override void Generate(
        CreateIndexOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        // H2 2.5 knows the default index and the spatial index. Its hash index is read only in the
        // compatibility mode, and the index methods of PostgreSQL are not in H2 2.5 at all.
        var method = operation[H2AnnotationNames.IndexMethod] as string;
        if (method is not null && method is not "btree" and not "spatial")
        {
            throw new NotSupportedException(
                $"H2 2.5 has no index of the kind '{method}': the kinds of the index of H2 2.5 are the "
                + "default index (btree) and the spatial index.");
        }

        builder.Append("CREATE ");

        if (operation.IsUnique)
        {
            builder.Append("UNIQUE ");
        }

        if (method is "spatial")
        {
            builder.Append("SPATIAL ");
        }

        builder.Append("INDEX ");

        builder
            .Append(DelimitIdentifier(operation.Name))
            .Append(" ON ")
            .Append(DelimitIdentifier(operation.Table, operation.Schema));

        var indexColumns = GetIndexColumns(operation);

        builder
            .Append(" (")
            .Append(IndexColumnList(indexColumns, method))
            .Append(")");

        IndexOptions(operation, model, builder);

        if (terminate)
        {
            builder.AppendLine(";");
            // Concurrent indexes cannot be created within a transaction
            EndStatement(builder);
        }
    }

    /// <inheritdoc />
    protected override void IndexOptions(MigrationOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        // H2 2.5 has no partial index: the reference reads the columns of the index and nothing
        // else, and a WHERE clause after them is a syntax error.
        if (operation is CreateIndexOperation { Filter: not null })
        {
            throw new NotSupportedException(
                "H2 2.5 has no partial index, so the filter of an index cannot be written as SQL.");
        }

        if (operation[H2AnnotationNames.IndexInclude] is string[] { Length: > 0 } includeColumns)
        {
            // H2 2.5 reads the clause INCLUDE only for a unique index: the reference reads it in the
            // branch of the unique index, and a non-unique index with INCLUDE is a syntax error.
            if (operation is not CreateIndexOperation { IsUnique: true })
            {
                throw new NotSupportedException(
                    "H2 2.5 reads the clause INCLUDE only for a unique index, so the included columns "
                    + "of a non-unique index cannot be written as SQL.");
            }

            builder
                .Append(" INCLUDE (")
                .Append(ColumnList(includeColumns))
                .Append(")");
        }

        if (operation[H2AnnotationNames.NullsDistinct] is false)
        {
            builder.Append(" NULLS NOT DISTINCT");
        }


        base.IndexOptions(operation, model, builder);
    }

    /// <inheritdoc />
    protected override void Generate(EnsureSchemaOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation.Name == "public")
        {
            return;
        }

        // H2 2.5 has CREATE SCHEMA IF NOT EXISTS, and the reference takes it -- twice over,
        // the second time as a no-op. PostgreSQL has the clause too, but it asks for CREATE
        // privileges on the database, and the provider wrapped the DDL in a DO block to get
        // around that. H2 has no DO block at all, and its catalogue is INFORMATION_SCHEMA,
        // not pg_namespace.
        builder
            .Append("CREATE SCHEMA IF NOT EXISTS ")
            .Append(DelimitIdentifier(operation.Name))
            .AppendLine(";");

        EndStatement(builder);
    }

    /// <inheritdoc />
    protected virtual void Generate(H2CreateDatabaseOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        builder
            .Append("CREATE DATABASE ")
            .Append(DelimitIdentifier(operation.Name));

        if (!string.IsNullOrEmpty(operation.Template))
        {
            builder
                .AppendLine()
                .Append("TEMPLATE ")
                .Append(DelimitIdentifier(operation.Template));
        }

        if (!string.IsNullOrEmpty(operation.Collation))
        {
            throw new NotSupportedException(
                "H2 2.5 has no LC_COLLATE of a database: the collation of the database is set "
                + "with SET COLLATION, and only with the names H2 2.5 has.");
        }

        builder.AppendLine(";");

        EndStatement(builder, suppressTransaction: true);
    }

    /// <inheritdoc />
    public virtual void Generate(H2DropDatabaseOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        var dbName = DelimitIdentifier(operation.Name);

        if (true)
        {
            builder.AppendLine($"DROP DATABASE {dbName} WITH (FORCE);");
        }
        EndStatement(builder, suppressTransaction: true);
    }

    /// <inheritdoc />
    protected override void Generate(
        AlterDatabaseOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation.Collation != operation.OldDatabase.Collation)
        {
            throw new NotSupportedException(
                "H2 2.5 does not support altering the collation of an existing database.");
        }

        GenerateEnumStatements(operation, model, builder);

        builder.EndCommand();
    }

    #region Enum management

    /// <inheritdoc />
    protected virtual void GenerateEnumStatements(AlterDatabaseOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        foreach (var enumTypeToCreate in operation.GetH2Enums()
                     .Where(ne => operation.GetOldH2Enums().All(oe => oe.Name != ne.Name || oe.Schema != ne.Schema)))
        {
            GenerateCreateEnum(enumTypeToCreate, model, builder);
        }

        foreach (var enumTypeToDrop in operation.GetOldH2Enums()
                     .Where(oe => operation.GetH2Enums().All(ne => ne.Name != oe.Name || oe.Schema != ne.Schema)))
        {
            GenerateDropEnum(enumTypeToDrop, model, builder);
        }

        foreach (var (newEnum, oldEnum) in operation.GetH2Enums().OrderBy(e => e.Schema).ThenBy(e => e.Name)
                     .Join(
                         operation.GetOldH2Enums().OrderBy(e => e.Schema).ThenBy(e => e.Name),
                         e => new { e.Name, e.Schema },
                         e => new { e.Name, e.Schema },
                         (ne, oe) => (New: ne, Old: oe)))
        {
            var (oldLabels, newLabels) = (oldEnum.Labels, newEnum.Labels);

            // H2 2.5 can only append a label: "ALTER TYPE ... ADD VALUE 'x'" is the whole of what
            // it accepts. There is no DROP VALUE, no RENAME VALUE, no RENAME TO and no BEFORE or
            // AFTER -- the reference answers "expected \"., ADD\"" to every one of them -- so a
            // removal and a rename are refused, and a label added in the middle is appended at
            // the end. The order a type keeps is therefore the database's, not the model's; see
            // docs/DIVERGENCES.md.
            if (oldLabels.Except(newLabels).FirstOrDefault() is { } removedLabel)
            {
                var typeName = newEnum.Schema is null ? newEnum.Name : $"{newEnum.Schema}.{newEnum.Name}";

                throw new NotSupportedException(
                    $"Can't remove enum label '{removedLabel}' from enum type '{typeName}'. "
                    + "H2 2.5 has no DROP VALUE and no RENAME VALUE, so the labels of an enum cannot be removed.");
            }

            foreach (var addedLabel in newLabels.Except(oldLabels))
            {
                builder
                    .Append("ALTER TYPE ")
                    .Append(DelimitIdentifier(newEnum.Name, newEnum.Schema ?? model?.GetDefaultSchema()))
                    .Append(" ADD VALUE ")
                    .Append(_stringTypeMapping.GenerateSqlLiteral(addedLabel))
                    .AppendLine(";");
            }
        }
    }

    /// <inheritdoc />
    protected virtual void GenerateCreateEnum(H2Enum enumType, IModel? model, MigrationCommandListBuilder builder)
    {
        var schema = enumType.Schema ?? model?.GetDefaultSchema();

        // Schemas are normally created (or rather ensured) by the model differ, which scans all tables, sequences
        // and other database objects. However, it isn't aware of enums, so we always ensure schema on enum creation.
        if (schema is not null)
        {
            Generate(new EnsureSchemaOperation { Name = schema }, model, builder);
        }

        builder
            .Append("CREATE TYPE ")
            .Append(DelimitIdentifier(enumType.Name, schema))
            .Append(" AS ENUM (");

        var labels = enumType.Labels;
        for (var i = 0; i < labels.Count; i++)
        {
            builder.Append(_stringTypeMapping.GenerateSqlLiteral(labels[i]));
            if (i < labels.Count - 1)
            {
                builder.Append(", ");
            }
        }

        builder.AppendLine(");");
    }

    /// <inheritdoc />
    protected virtual void GenerateDropEnum(H2Enum enumType, IModel? model, MigrationCommandListBuilder builder)
    {
        var schema = enumType.Schema ?? model?.GetDefaultSchema();

        builder
            .Append("DROP TYPE ")
            .Append(DelimitIdentifier(enumType.Name, schema))
            .AppendLine(";");
    }

    #endregion Enum management

    // Range management: PostgreSQL has user-defined range types and EF can create and drop them as part
    // of a migration. H2 has no range types at all, so there is nothing to generate here.

    /// <inheritdoc />
    protected override void Generate(
        DropIndexOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        builder
            .Append("DROP INDEX ")
            .Append(DelimitIdentifier(operation.Name, operation.Schema));

        if (terminate)
        {
            builder.AppendLine(";");
            EndStatement(builder);
        }
    }

    /// <inheritdoc />
    protected override void Generate(RenameColumnOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        builder.Append("ALTER TABLE ")
            .Append(DelimitIdentifier(operation.Table, operation.Schema))
            .Append(" RENAME COLUMN ")
            .Append(DelimitIdentifier(operation.Name))
            .Append(" TO ")
            .Append(DelimitIdentifier(operation.NewName))
            .AppendLine(";");

        EndStatement(builder);
    }

    /// <summary>
    ///     Builds commands for the given <see cref="InsertDataOperation" /> by making calls on the given
    ///     <see cref="MigrationCommandListBuilder" />, and then terminates the final command.
    /// </summary>
    /// <param name="operation"> The operation. </param>
    /// <param name="model"> The target model which may be <c>null</c> if the operations exist without a model. </param>
    /// <param name="builder"> The command builder to use to build the commands. </param>
    /// <param name="terminate"> Indicates whether or not to terminate the command after generating SQL for the operation. </param>
    protected override void Generate(
        InsertDataOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
    {
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        var sqlBuilder = new StringBuilder();
        foreach (var modificationCommand in GenerateModificationCommands(operation, model))
        {
            var overridingSystemValue = modificationCommand.ColumnModifications.Any(
                m =>
                    m.Property?.GetValueGenerationStrategy() == H2ValueGenerationStrategy.IdentityAlwaysColumn);
            ((H2UpdateSqlGenerator)Dependencies.UpdateSqlGenerator).AppendInsertOperation(
                sqlBuilder,
                modificationCommand,
                0,
                overridingSystemValue,
                out _);
        }

        builder.Append(sqlBuilder.ToString());

        if (terminate)
        {
            builder.EndCommand();
        }
    }

    /// <inheritdoc />
    protected override void Generate(CreateSequenceOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        Check.NotNull(operation, nameof(operation));

        // Upstream this fell back to generating the sequence without an AS clause on PostgreSQL 9.x,
        // because "CREATE SEQUENCE name AS type" is a 10-and-later form. H2's CREATE SEQUENCE has no
        // AS type clause at all, so the base generator's output is what applies here unchanged.
        base.Generate(operation, model, builder);
    }

    #endregion Standard migrations

    #region Utilities

    /// <inheritdoc />
    protected override void ColumnDefinition(
        string? schema,
        string table,
        string name,
        ColumnOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder)
    {
        Check.NotEmpty(name, nameof(name));
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation.ColumnType is null)
        {
            operation.ColumnType = GetColumnType(schema, table, name, operation, model);
        }

        operation.ColumnType = NormalizeArrayStoreType(operation.ColumnType);

        CheckForOldValueGenerationAnnotation(operation);
        var valueGenerationStrategy = operation[H2AnnotationNames.ValueGenerationStrategy] as H2ValueGenerationStrategy?;
        if (valueGenerationStrategy == H2ValueGenerationStrategy.SerialColumn)
        {
            valueGenerationStrategy = H2ValueGenerationStrategy.IdentityByDefaultColumn;
            operation[H2AnnotationNames.ValueGenerationStrategy] = valueGenerationStrategy;
            if (operation.IsNullable)
            {
                throw new NotSupportedException("Identity columns can't be nullable");
            }

            // H2 has no serial, bigserial or smallserial. An auto-generated integer column is declared as
            // GENERATED { ALWAYS | BY DEFAULT } AS IDENTITY, and the integer type is spelled the H2 way.
            switch (operation.ColumnType)
            {
                case "int":
                case "int4":
                case "integer":
                    operation.ColumnType = "integer";
                    break;
                case "bigint":
                case "int8":
                    operation.ColumnType = "bigint";
                    break;
                case "smallint":
                case "int2":
                    operation.ColumnType = "smallint";
                    break;
            }
        }


        if (operation.ComputedColumnSql is not null)
        {
            ComputedColumnDefinition(schema, table, name, operation, model, builder);

            return;
        }

        var columnType = operation.ColumnType ?? GetColumnType(schema, table, name, operation, model)!;
        builder
            .Append(DelimitIdentifier(name))
            .Append(" ")
            .Append(columnType);

        // H2 2.5 has no collation of a column: the reference reads "COLLATE" only in the
        // compatibility mode, and the catalogue of H2 2.5 has no collation of a column.
        if (operation.Collation is not null)
        {
            throw new NotSupportedException(
                "H2 2.5 has no collation of a column, so the collation of the column "
                + $"'{operation.Name}' cannot be written as SQL.");
        }

        if (valueGenerationStrategy.IsIdentity())
        {
            IdentityDefinition(operation, builder);
        }
        else
        {
            if (operation.IsRowVersion)
            {
                // H2 has no xid system column. What it does have is ON UPDATE: SetClauseList
                // evaluates it when a row changes and the column was not named in SET, which is
                // exactly how EF writes a concurrency token (it goes in WHERE, not SET). The
                // DEFAULT gives the row a value on insert. Both are parsed into the column by
                // the reference Parser.Columns, so the order here is DEFAULT, ON UPDATE, NOT NULL.
                var expression = RowVersionExpression(columnType);
                if (operation.DefaultValue is null && operation.DefaultValueSql is null)
                {
                    builder.Append(" DEFAULT ").Append(expression);
                }

                builder.Append(" ON UPDATE ").Append(expression);
            }

            if (!operation.IsNullable)
            {
                builder.Append(" NOT NULL");
            }

            DefaultValue(operation.DefaultValue, operation.DefaultValueSql, columnType, builder);
        }
    }

    private static string RowVersionExpression(string columnType)
    {
        var type = columnType.Split('(')[0].Trim().ToLowerInvariant();
        return type switch
        {
            "uuid" => "RANDOM_UUID()",
            // EF's F1 fixtures read these columns as uint (directly or through a byte[] -> uint
            // converter), so the generated value must fit 32 bits even when H2 stores it in a
            // BIGINT or a longer binary column.
            "blob" or "binary" or "varbinary" or "bytea" => "SECURE_RAND(4)",
            "integer" or "int" or "int4" or "smallint" or "int2" => "CAST(RANDOM() * 2147483647 AS INTEGER)",
            "bigint" or "int8" => "CAST(RANDOM() * 2147483647 AS BIGINT)",
            "timestamp" or "datetime" or "datetime2" => "CURRENT_TIMESTAMP",
            _ => throw new NotSupportedException(
                $"H2 cannot generate a row-version value for store type '{columnType}'.")
        };
    }

    /// <inheritdoc />
    protected override void DefaultValue(
        object? defaultValue,
        string? defaultValueSql,
        string? columnType,
        MigrationCommandListBuilder builder)
    {
        // This is a hacky workaround for https://github.com/dotnet/efcore/issues/32353 - the EF MigrationsModelDiffer generates an empty
        // string as the default value for JSON columns, but that's not valid as a JSON document and rejected by PG's jsonb type. So we
        // replace the empty string with an empty JSON document {}.
        // Note that even after the EF-side issue is fixed, removing this hack is a breaking change as migrations have already been
        // scaffolded with an empty string.
        if (columnType is "json" && defaultValue is "")
        {
            defaultValue = "{}";
        }

        base.DefaultValue(defaultValue, defaultValueSql, columnType, builder);
    }

    // Note: this definition is only used for creating new identity columns, not for alterations.
    /// <inheritdoc />
    protected virtual void IdentityDefinition(
        ColumnOperation operation,
        MigrationCommandListBuilder builder)
    {
        if (operation[H2AnnotationNames.ValueGenerationStrategy] is not H2ValueGenerationStrategy strategy
            || !strategy.IsIdentity())
        {
            return;
        }

        builder.Append(
            strategy == H2ValueGenerationStrategy.IdentityAlwaysColumn
                ? " GENERATED ALWAYS AS IDENTITY"
                : " GENERATED BY DEFAULT AS IDENTITY");

        // Handle sequence options for the identity column
        if (operation[H2AnnotationNames.IdentityOptions] is string identitySequenceOptions)
        {
            // TODO: Potential for refactoring with regular sequences (i.e. calling SequenceOptions),
            // but some complexity to be worked out around creating/altering/restarting

            var sequenceData = IdentitySequenceOptionsData.Deserialize(identitySequenceOptions);

            var optionsWritten = false;

            var incrementBy = sequenceData.IncrementBy;

            var defaultMinValue = incrementBy > 0 ? 1 : Min(operation.ClrType);
            var defaultMaxValue = incrementBy > 0 ? Max(operation.ClrType) : -1;

            var minValue = sequenceData.MinValue ?? defaultMinValue;
            var maxValue = sequenceData.MaxValue ?? defaultMaxValue;

            var defaultStartValue = incrementBy > 0 ? minValue : maxValue;
            if (sequenceData.StartValue.HasValue && sequenceData.StartValue != defaultStartValue)
            {
                Append("START WITH " + sequenceData.StartValue);
            }

            if (incrementBy != 1)
            {
                Append("INCREMENT BY " + incrementBy);
            }

            if (minValue != defaultMinValue)
            {
                Append("MINVALUE " + minValue);
            }

            if (maxValue != defaultMaxValue)
            {
                Append("MAXVALUE " + maxValue);
            }

            if (sequenceData.IsCyclic)
            {
                Append("CYCLE");
            }

            if (sequenceData.NumbersToCache != 1)
            {
                Append("CACHE " + sequenceData.NumbersToCache);
            }

            if (optionsWritten)
            {
                builder.Append(")");
            }

            void Append(string s)
            {
                builder
                    .Append(optionsWritten ? " " : " (")
                    .Append(s);
                optionsWritten = true;
            }

            // Note: in older versions of PostgreSQL there's a slight variation, see H2DatabaseModelFactory.
            // This is currently only used by identity, which is only supported on PG 10 anyway.
            long Min(Type type)
            {
                if (type == typeof(int))
                {
                    return int.MinValue;
                }

                if (type == typeof(long))
                {
                    return long.MinValue;
                }

                if (type == typeof(short))
                {
                    return short.MinValue;
                }

                throw new ArgumentOutOfRangeException();
            }

            long Max(Type type)
            {
                if (type == typeof(int))
                {
                    return int.MaxValue;
                }

                if (type == typeof(long))
                {
                    return long.MaxValue;
                }

                if (type == typeof(short))
                {
                    return short.MaxValue;
                }

                throw new ArgumentOutOfRangeException();
            }
        }
    }

    /// <summary>
    ///     Generates a SQL fragment for a computed column definition for the given column metadata.
    /// </summary>
    /// <param name="schema"> The schema that contains the table, or <c>null</c> to use the default schema. </param>
    /// <param name="table"> The table that contains the column. </param>
    /// <param name="name"> The column name. </param>
    /// <param name="operation"> The column metadata. </param>
    /// <param name="model"> The target model which may be <c>null</c> if the operations exist without a model. </param>
    /// <param name="builder"> The command builder to use to add the SQL fragment. </param>
    protected override void ComputedColumnDefinition(
        string? schema,
        string table,
        string name,
        ColumnOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder)
    {
        Check.NotEmpty(name, nameof(name));
        Check.NotNull(operation, nameof(operation));
        Check.NotNull(builder, nameof(builder));

        if (operation.IsStored != true)
        {
            throw new NotSupportedException(
                "Generated columns currently must be stored, specify 'stored: true' in "
                + $"'{nameof(RelationalPropertyBuilderExtensions.HasComputedColumnSql)}' in your context's OnModelCreating.");
        }

        builder
            .Append(DelimitIdentifier(name))
            .Append(" ")
            .Append(operation.ColumnType ?? GetColumnType(schema, table, name, operation, model)!);

        // H2 2.5 has no collation of a column: the reference reads "COLLATE" only in the
        // compatibility mode, and the catalogue of H2 2.5 has no collation of a column.
        if (operation.Collation is not null)
        {
            throw new NotSupportedException(
                "H2 2.5 has no collation of a column, so the collation of the column "
                + $"'{name}' cannot be written as SQL.");
        }

        // H2 2.5 reads GENERATED ALWAYS AS (expr); the STORED suffix of PostgreSQL/MySQL is a
        // syntax error in the reference engine (verified against h2-2.5.259-SNAPSHOT.jar).
        builder
            .Append(" GENERATED ALWAYS AS (")
            .Append(operation.ComputedColumnSql!)
            .Append(")");

        if (!operation.IsNullable)
        {
            builder.Append(" NOT NULL");
        }
    }

#pragma warning disable 618
    // Version 1.0 had a bad strategy for expressing serial columns, which depended on a
    // ValueGeneratedOnAdd annotation. Detect that and throw.
    private static void CheckForOldValueGenerationAnnotation(IAnnotatable annotatable)
    {
        if (annotatable.FindAnnotation(H2AnnotationNames.ValueGeneratedOnAdd) is not null)
        {
            throw new NotSupportedException(
                "The H2:ValueGeneratedOnAdd annotation has been found in your migrations, but is no longer supported. Please replace it with '.Annotation(\"H2:ValueGenerationStrategy\", H2ValueGenerationStrategy.SerialColumn)' where you want H2 identity (autoincrement) columns, and remove it in all other cases.");
        }
    }
#pragma warning restore 618

    /// <summary>
    ///     Renames a database object such as a table, index, or sequence.
    /// </summary>
    /// <param name="schema">The current schema of the object to rename.</param>
    /// <param name="name">The current name of the object to rename.</param>
    /// <param name="newName">The new name.</param>
    /// <param name="type">The type of the object (e.g. TABLE, INDEX, SEQUENCE).</param>
    /// <param name="builder">The builder to which operations are appended.</param>
    public virtual void Rename(
        string? schema,
        string name,
        string newName,
        string type,
        MigrationCommandListBuilder builder)
    {
        Check.NotEmpty(name, nameof(name));
        Check.NotEmpty(newName, nameof(newName));
        Check.NotEmpty(type, nameof(type));
        Check.NotNull(builder, nameof(builder));

        builder
            .Append("ALTER ")
            .Append(type)
            .Append(" ")
            .Append(DelimitIdentifier(name, schema))
            .Append(" RENAME TO ")
            .Append(DelimitIdentifier(newName))
            .AppendLine(";");
    }

    /// <summary>
    ///     Transfers a database object such as a table, index, or sequence between schemas.
    /// </summary>
    /// <param name="newSchema">The new schema.</param>
    /// <param name="schema">The current schema.</param>
    /// <param name="name">The name of the object to transfer.</param>
    /// <param name="type">The type of the object (e.g. TABLE, INDEX, SEQUENCE).</param>
    /// <param name="builder">The builder to which operations are appended.</param>
    public virtual void Transfer(
        string newSchema,
        string? schema,
        string name,
        string type,
        MigrationCommandListBuilder builder)
    {
        Check.NotEmpty(newSchema, nameof(newSchema));
        Check.NotEmpty(name, nameof(name));
        Check.NotNull(type, nameof(type));
        Check.NotNull(builder, nameof(builder));

        builder
            .Append("ALTER ")
            .Append(type)
            .Append(" ")
            .Append(DelimitIdentifier(name, schema))
            .Append(" SET SCHEMA ")
            .Append(DelimitIdentifier(newSchema))
            .AppendLine(";");
    }

    /// <inheritdoc />
    protected virtual void RecreateIndexes(IColumn? column, MigrationOperation currentOperation, MigrationCommandListBuilder builder)
    {
        foreach (var index in GetIndexesToRebuild())
        {
            Generate(CreateIndexOperation.CreateFrom(index), index.Table.Model.Model, builder, terminate: false);
            builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        }

        IEnumerable<ITableIndex> GetIndexesToRebuild()
        {
            if (column == null)
            {
                yield break;
            }

            var table = column.Table;
            var createIndexOperations = _operations.SkipWhile(o => o != currentOperation).Skip(1)
                .OfType<CreateIndexOperation>().Where(o => o.Table == table.Name && o.Schema == table.Schema).ToList();
            foreach (var index in table.Indexes)
            {
                var indexName = index.Name;
                if (createIndexOperations.Any(o => o.Name == indexName))
                {
                    continue;
                }

                if (index.Columns.Any(c => c == column))
                {
                    yield return index;
                }
                else if (index[H2AnnotationNames.IndexInclude] is IReadOnlyList<string> includeColumns
                         && includeColumns.Contains(column.Name))
                {
                    yield return index;
                }
            }
        }
    }

    #endregion Utilities

    #region Helpers

    /// <summary>
    ///     H2 writes an array as the type of its elements and the word ARRAY after it.
    ///     A column type written with the brackets of PostgreSQL ("integer[]") from the
    ///     model is rewritten in the form H2 takes.
    /// </summary>
    private static string? NormalizeArrayStoreType(string? storeType)
        => storeType switch
        {
            null => null,
            var s when s.EndsWith("[]", StringComparison.Ordinal) => s[..^2] + " ARRAY",
            // H2 2.5 has no MONEY: the PG-flavoured models ask for it, decimal keeps the range.
            var s when string.Equals(s, "money", StringComparison.OrdinalIgnoreCase)
                => "numeric(19,4)",
            // H2 has one JSON type; PostgreSQL's jsonb spelling means the same document here.
            var s when string.Equals(s, "jsonb", StringComparison.OrdinalIgnoreCase)
                => "json",
            // PostgreSQL's citext is an H2 VARCHAR_IGNORECASE.
            var s when string.Equals(s, "citext", StringComparison.OrdinalIgnoreCase)
                => "varchar_ignorecase",
            _ => storeType,
        };

    private string DelimitIdentifier(string identifier)
        => Dependencies.SqlGenerationHelper.DelimitIdentifier(identifier);

    private string DelimitIdentifier(string name, string? schema)
        => Dependencies.SqlGenerationHelper.DelimitIdentifier(name, schema);

    private string IndexColumnList(IndexColumn[] columns, string? method)
    {
        var builder = new StringBuilder();

        for (var i = 0; i < columns.Length; i++)
        {
            var column = columns[i];

            if (i > 0)
            {
                builder.Append(", ");
            }

            builder.Append(DelimitIdentifier(column.Name));

            // Of the built-in access methods, only btree (the default) supports
            // sorting, thus we only want to emit sort options for btree indexes.
            if (method is null or "btree")
            {
                if (column.IsDescending)
                {
                    builder.Append(" DESC");
                }

                if (column.NullSortOrder != NullSortOrder.Unspecified)
                {
                    builder.Append(" NULLS ");

                    switch (column.NullSortOrder)
                    {
                        case NullSortOrder.NullsFirst:
                            builder.Append("FIRST");
                            break;
                        case NullSortOrder.NullsLast:
                            builder.Append("LAST");
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
            }
        }

        return builder.ToString();
    }

    private static bool TryParseSchema(string identifier, out string name, out string? schema)
    {
        var index = identifier.IndexOf('.');

        if (index >= 0)
        {
            schema = identifier.Substring(0, index);
            name = identifier.Substring(index + 1);
            return true;
        }

        name = identifier;
        schema = default;
        return false;
    }

    private static IndexColumn[] GetIndexColumns(CreateIndexOperation operation)
    {
        // We used to have our own annotation-based descending index mechanism, this got replaced with IsDescending in EF Core 7.0.
        var isDescendingValues = operation.IsDescending;
        var legacySortOrders = operation[H2AnnotationNames.IndexSortOrder] as SortOrder[];

        var nullSortOrders = operation[H2AnnotationNames.IndexNullSortOrder] as NullSortOrder[];

        var columns = new IndexColumn[operation.Columns.Length];

        for (var i = 0; i < columns.Length; i++)
        {
            var name = operation.Columns[i];
            var isColumnDescending = isDescendingValues is not null
                ? isDescendingValues.Length == 0 || isDescendingValues[i]
                : i < legacySortOrders?.Length && legacySortOrders[i] == SortOrder.Descending;
            var nullSortOrder = i < nullSortOrders?.Length ? nullSortOrders[i] : NullSortOrder.Unspecified;

            columns[i] = new IndexColumn(name, isColumnDescending, nullSortOrder);
        }

        return columns;
    }

    private readonly struct IndexColumn(string name, bool isDescending, NullSortOrder nullSortOrder)
    {
        public string Name { get; } = name;
        public bool IsDescending { get; } = isDescending;
        public NullSortOrder NullSortOrder { get; } = nullSortOrder;
    }


    #endregion
}
