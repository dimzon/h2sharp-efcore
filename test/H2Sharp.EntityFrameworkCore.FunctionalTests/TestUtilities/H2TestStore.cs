using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using H2Sharp.Data;
using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.Storage;

namespace H2Sharp.EntityFrameworkCore.TestUtilities;

#nullable enable

public class H2TestStore : RelationalTestStore
{
    private readonly string? _scriptPath;
    private readonly string? _additionalSql;
    private readonly string? _connectionString;
    private readonly H2DataSource _dataSource;

    private const string Northwind = "Northwind";

    public const int CommandTimeout = 600;

    public static readonly string NorthwindConnectionString = CreateConnectionString(Northwind);

    public static async Task<H2TestStore> GetNorthwindStoreAsync()
        => (H2TestStore)await H2NorthwindTestStoreFactory.Instance
            .GetOrCreate(H2NorthwindTestStoreFactory.Name).InitializeAsync(null, (Func<DbContext>?)null);

    public static Task<H2TestStore> GetOrCreateInitializedAsync(string name)
        => new H2TestStore(name).InitializeH2Async(null, (Func<DbContext>?)null, null);

    public static H2TestStore GetOrCreate(
        string name,
        string? scriptPath = null,
        string? additionalSql = null,
        string? connectionStringOptions = null,
        bool useConnectionString = false)
        => new(name, scriptPath, additionalSql, connectionStringOptions, useConnectionString: useConnectionString);

    public static H2TestStore Create(string name, string? connectionStringOptions = null)
        => new(name, connectionStringOptions: connectionStringOptions, shared: false);

    public static Task<H2TestStore> CreateInitializedAsync(string name)
        => new H2TestStore(name, shared: false).InitializeH2Async(null, (Func<DbContext>?)null, null);

    public H2TestStore(
        string name,
        string? scriptPath = null,
        string? additionalSql = null,
        string? connectionStringOptions = null,
        bool shared = true,
        bool useConnectionString = false,
        Action<IH2Extensions>? configureExtensions = null)
        : this(
            name, scriptPath, additionalSql, shared, useConnectionString,
            CreateConnectionString(name, connectionStringOptions), configureExtensions)
    {
    }

    private H2TestStore(
        string name,
        string? scriptPath,
        string? additionalSql,
        bool shared,
        bool useConnectionString,
        string connectionString,
        Action<IH2Extensions>? configureExtensions)
        : base(
            name, shared,
            (H2Connection)H2DataSources.GetOrCreate(connectionString, configureExtensions).CreateConnection())
    {
        _dataSource = H2DataSources.GetOrCreate(connectionString, configureExtensions);

        if (useConnectionString)
        {
            _connectionString = connectionString;
        }

        Name = name;

        // The database of the store is empty when the store is made. A store of its own is a
        // database of its own, and the data source keeps the database alive for the whole run:
        // the objects of a store that came before are of no use to this one.
        Empty();

        if (scriptPath is not null)
        {
            // ReSharper disable once AssignNullToNotNullAttribute
            _scriptPath = Path.Combine(Path.GetDirectoryName(typeof(H2TestStore).GetTypeInfo().Assembly.Location)!, scriptPath);
        }

        _additionalSql = additionalSql;
    }

    /// <summary>
    ///     Takes the objects out of the database of the store.
    /// </summary>
    private void Empty()
    {
        using var connection = (H2Connection)_dataSource.CreateConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "DROP ALL OBJECTS";
        command.ExecuteNonQuery();
    }

    /// <summary>
    ///     The data source that owns the database of the store.
    /// </summary>
    /// <remarks>
    ///     A connection to that database comes from the data source: a connection made on its own
    ///     is a database of its own.
    /// </remarks>
    public H2DataSource DataSource
        => _dataSource;

    /// <summary>
    ///     The connection string for a test database.
    /// </summary>
    /// <remarks>
    ///     The database is in memory: the connection string names the key of the in-memory database
    ///     and says so, because a file database is what the engine asks for when nothing says
    ///     otherwise, and a file of the tests would outlive them.
    /// </remarks>
    public static string CreateConnectionString(string name, string? connectionStringOptions = null)
        => $"Data Source={name};Storage=Memory{(connectionStringOptions is null ? string.Empty : ";" + connectionStringOptions)}";

    private static DbCommand CreateCommand(DbConnection connection, string sql, IReadOnlyList<object>? parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;

        if (parameters is not null)
        {
            foreach (var parameter in parameters)
            {
                var p = command.CreateParameter();
                p.ParameterName = "p" + command.Parameters.Count;
                p.Value = parameter;
                command.Parameters.Add(p);
            }
        }

        return command;
    }

    private void ExecuteScript(string path)
    {
        var sql = File.ReadAllText(path);

        Execute(Connection, command => command.ExecuteNonQuery(), sql, false, null);
    }
    // ReSharper disable once MemberCanBePrivate.Global
    public async Task<H2TestStore> InitializeH2Async(
        IServiceProvider? serviceProvider,
        Func<DbContext>? createContext,
        Func<DbContext, Task>? seed)
        => (H2TestStore)await InitializeAsync(serviceProvider, createContext, seed);

    // ReSharper disable once UnusedMember.Global
    public async Task<H2TestStore> InitializeH2Async(
        IServiceProvider serviceProvider,
        Func<H2TestStore, DbContext> createContext,
        Func<DbContext, Task> seed)
        => await InitializeH2Async(serviceProvider, () => createContext(this), seed);

    protected override async Task InitializeAsync(Func<DbContext> createContext, Func<DbContext, Task>? seed, Func<DbContext, Task>? clean)
    {
        {
            if (_scriptPath is not null)
            {
                ExecuteScript(_scriptPath);

                if (_additionalSql is not null)
                {
                    Execute(Connection, command => command.ExecuteNonQuery(), _additionalSql);
                }
            }
            else
            {
                await using var context = createContext();
                await context.Database.EnsureCreatedResilientlyAsync();

                if (_additionalSql is not null)
                {
                    Execute(Connection, command => command.ExecuteNonQuery(), _additionalSql);
                }

                if (seed is not null)
                {
                    await seed(context);
                }
            }
        }
    }

    public override DbContextOptionsBuilder AddProviderOptions(DbContextOptionsBuilder builder)
    {
        Action<H2DbContextOptionsBuilder> npgsqlOptionsBuilder = b => b.ApplyConfiguration()
            .CommandTimeout(CommandTimeout)
            // The tests are written with the assumption that NULLs are sorted first (SQL Server and .NET behavior), but PostgreSQL
            // sorts NULLs last by default. This configures the provider to emit NULLS FIRST.
            .ReverseNullOrdering();

        // A store created in connection-string mode gives every context its own connection from
        // the data source. A store created in connection mode hands out the store's connection:
        // its fixtures must be serialized, because H2Connection.Close() cancels the session just
        // as the JDBC reference does, and another fixture would see 57014 or a closed connection.
        return _connectionString is null
            ? builder.UseH2(Connection, npgsqlOptionsBuilder)
            : builder.UseH2(_connectionString, npgsqlOptionsBuilder);
    }


    // The spec bases write PG-style '@name' placeholders in raw SQL. The H2 dialect writes
    // '$name', so normalize only those markers; '@' inside a literal or identifier stays put.
    public override string NormalizeDelimitersInRawString(string sql)
        => RewriteAtParameters(base.NormalizeDelimitersInRawString(sql));

    private static string RewriteAtParameters(string sql)
    {
        var builder = new System.Text.StringBuilder(sql.Length);
        char quote = '\0';
        for (int i = 0; i < sql.Length; i++)
        {
            char c = sql[i];
            if (quote != '\0')
            {
                _ = builder.Append(c);
                if (c == quote)
                {
                    quote = i + 1 < sql.Length && sql[i + 1] == quote ? sql[++i] : '\0';
                    if (quote == c)
                    {
                        _ = builder.Append(c);
                    }
                }

                continue;
            }

            if (c is '\'' or '"')
            {
                quote = c;
                _ = builder.Append(c);
                continue;
            }

            if (c == '@' && i + 1 < sql.Length && char.IsLetter(sql[i + 1]))
            {
                _ = builder.Append('$');
                continue;
            }

            _ = builder.Append(c);
        }

        return builder.ToString();
    }

    public override void OpenConnection()
        => Connection.Open();

    public override Task OpenConnectionAsync()
        => Connection.OpenAsync();

    // ReSharper disable once UnusedMember.Global
    public T ExecuteScalar<T>(string sql, params object[] parameters)
        => ExecuteScalar<T>(Connection, sql, parameters);

    private static T ExecuteScalar<T>(DbConnection connection, string sql, params object[] parameters)
        => Execute(connection, command => (T)command.ExecuteScalar()!, sql, false, parameters);

    // ReSharper disable once UnusedMember.Global
    public Task<T> ExecuteScalarAsync<T>(string sql, params object[] parameters)
        => ExecuteScalarAsync<T>(Connection, sql, parameters);

    private static Task<T> ExecuteScalarAsync<T>(DbConnection connection, string sql, object[]? parameters = null)
        => ExecuteAsync(connection, async command => (T)(await command.ExecuteScalarAsync())!, sql, false, parameters);

    // ReSharper disable once UnusedMethodReturnValue.Global
    public int ExecuteNonQuery(string sql, params object[] parameters)
        => ExecuteNonQuery(Connection, sql, parameters);

    private static int ExecuteNonQuery(DbConnection connection, string sql, object[]? parameters = null)
        => Execute(connection, command => command.ExecuteNonQuery(), sql, false, parameters);

    // ReSharper disable once UnusedMember.Global
    public Task<int> ExecuteNonQueryAsync(string sql, params object[] parameters)
        => ExecuteNonQueryAsync(Connection, sql, parameters);

    private static Task<int> ExecuteNonQueryAsync(DbConnection connection, string sql, object[]? parameters = null)
        => ExecuteAsync(connection, command => command.ExecuteNonQueryAsync(), sql, false, parameters);

    // ReSharper disable once UnusedMember.Global
    public IEnumerable<T> Query<T>(string sql, params object[] parameters)
        => Query<T>(Connection, sql, parameters);

    private static IEnumerable<T> Query<T>(DbConnection connection, string sql, object[]? parameters = null)
        => Execute(
            connection, command =>
            {
                using var dataReader = command.ExecuteReader();

                var results = Enumerable.Empty<T>();
                while (dataReader.Read())
                {
                    results = results.Concat([dataReader.GetFieldValue<T>(0)]);
                }

                return results;
            }, sql, false, parameters);

    // ReSharper disable once UnusedMember.Global
    public Task<IEnumerable<T>> QueryAsync<T>(string sql, params object[] parameters)
        => QueryAsync<T>(Connection, sql, parameters);

    private static Task<IEnumerable<T>> QueryAsync<T>(DbConnection connection, string sql, object[]? parameters = null)
        => ExecuteAsync(
            connection, async command =>
            {
                await using var dataReader = await command.ExecuteReaderAsync();

                var results = Enumerable.Empty<T>();
                while (await dataReader.ReadAsync())
                {
                    results = results.Concat([await dataReader.GetFieldValueAsync<T>(0)]);
                }

                return results;
            }, sql, false, parameters);

    private static T Execute<T>(
        DbConnection connection,
        Func<DbCommand, T> execute,
        string sql,
        bool useTransaction = false,
        object[]? parameters = null)
        => ExecuteCommand(connection, execute, sql, useTransaction, parameters);

    private static T ExecuteCommand<T>(
        DbConnection connection,
        Func<DbCommand, T> execute,
        string sql,
        bool useTransaction,
        object[]? parameters)
    {
        // The connection is not closed when the command is done: the store keeps it open for the
        // whole life of the store, and the data source keeps the database itself alive.
        if (connection.State == ConnectionState.Closed)
        {
            connection.Open();
        }

        using var transaction = useTransaction ? connection.BeginTransaction() : null;

        T result;
        using (var command = CreateCommand(connection, sql, parameters))
        {
            command.Transaction = transaction;
            result = execute(command);
        }

        transaction?.Commit();

        return result;
    }

    private static Task<T> ExecuteAsync<T>(
        DbConnection connection,
        Func<DbCommand, Task<T>> executeAsync,
        string sql,
        bool useTransaction = false,
        IReadOnlyList<object>? parameters = null)
        => ExecuteCommandAsync(connection, executeAsync, sql, useTransaction, parameters);

    private static async Task<T> ExecuteCommandAsync<T>(
        DbConnection connection,
        Func<DbCommand, Task<T>> executeAsync,
        string sql,
        bool useTransaction,
        IReadOnlyList<object>? parameters)
    {
        // The connection is not closed when the command is done: the store keeps it open for the
        // whole life of the store, and the data source keeps the database itself alive.
        if (connection.State == ConnectionState.Closed)
        {
            await connection.OpenAsync();
        }

        await using var transaction = useTransaction ? await connection.BeginTransactionAsync() : null;

        T result;
        await using (var command = CreateCommand(connection, sql, parameters))
        {
            result = await executeAsync(command);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        return result;
    }




    public override Task CleanAsync(DbContext context)
    {
        // The store keeps the database between tests, and each test may map a different model.
        // H2's own "DROP ALL OBJECTS" empties the database: the main schema and the catalogue
        // schema stay, and the tables, the sequences and the other schemas go with it. The
        // engine's parser reads that statement, so there is no need to know the names of the
        // tables and no need for a catalogue either.
        var wasOpen = Connection.State == ConnectionState.Open;
        if (!wasOpen)
        {
            Connection.Open();
        }

        try
        {
            using var command = Connection.CreateCommand();
            command.CommandText = "DROP ALL OBJECTS";
            command.ExecuteNonQuery();
        }
        finally
        {
            if (!wasOpen)
            {
                Connection.Close();
            }
        }

        // The schema comes back: ReseedAsync cleans and seeds in one breath, and the seed expects
        // the tables the fixture created once to be there again.
        return context.Database.EnsureCreatedAsync();
    }
}
