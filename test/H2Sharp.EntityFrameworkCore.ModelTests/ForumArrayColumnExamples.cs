using System.Linq.Expressions;
using H2Sharp.EntityFrameworkCore.TestUtilities;
using Microsoft.EntityFrameworkCore;

namespace H2Sharp.EntityFrameworkCore.ModelTests;

/// <summary>
///     Subscriptions live in array columns: membership, counts, positions and whole-array
///     comparisons are asked in the query and checked on H2 2.5.
/// </summary>
/// <remarks>
///     The engine of this port does not read the type ARRAY yet, so the database below is
///     made on the reference H2 instead: the provider builds the statement, and the reference
///     answers which rows it gives. No statement here is executed by the port.
/// </remarks>
public class ForumArrayColumnExamples
{
    private static readonly Shelf[] Shelves =
    [
        new() { Id = 1, Name = "ada", Forums = [1, 2, 3], Levels = [1, null, 2] },
        new() { Id = 2, Name = "grace", Forums = [2], Levels = [2] },
        new() { Id = 3, Name = "linus", Forums = [3], Levels = [] },
    ];

    [Fact]
    public void Subscribers_are_found_by_a_forum_in_their_array()
    {
        using var context = Context();
        Verify(context, s => s.Forums.Contains(2), [1, 2]);
        Verify(context, s => !s.Forums.Contains(2), [3]);
        Verify(context, s => s.Forums.Contains(s.Id), [1, 2, 3]);
        var forum = 3;
        Verify(context, s => s.Forums.Contains(forum), [1, 3]);
    }

    [Fact]
    public void Nullable_levels_tell_apart_missing_and_present_marks()
    {
        using var context = Context();
        Verify(context, s => s.Levels.Contains(null), [1]);
        Verify(context, s => !s.Levels.Contains(null), [2, 3]);
        int? level = null;
        Verify(context, s => s.Levels.Contains(level), [1]);
        level = 2;
        Verify(context, s => s.Levels.Contains(level), [1, 2]);
    }

    [Fact]
    public void Constant_lists_match_whole_rows()
    {
        using var context = Context();
        var wanted = new[] { 1, 3 };
        Verify(context, s => wanted.Contains(s.Id), [1, 3]);
        var names = new List<string> { "ada", "grace" };
        Verify(context, s => names.Contains(s.Name), [1, 2]);
    }

    [Fact]
    public void Inline_lists_match_whole_rows_on_reference_h2()
    {
        using var context = Context();

        // A list written in the query itself is expanded into the statement, the way
        // a parameter list is: H2 reads both IN lists and = ANY element checks.
        var byId = context.Shelves.Where(s => new[] { 1, 2 }.Contains(s.Id)).Select(s => s.Id);
        Assert.Equal(["1", "2"], ReferenceForum.Query(byId.OrderBy(id => id), Setup).Select(row => row[0]));

        var byName = context.Shelves.Where(s => new List<string> { "ada", "grace" }.Contains(s.Name)).Select(s => s.Name);
        Assert.Equal(["ada", "grace"], ReferenceForum.Query(byName.OrderBy(n => n), Setup).Select(row => row[0]));

        // A list built from variables is expanded with its placeholders: the reference
        // reads the array literal with parameters the same as with constants.
        var first = 1;
        var last = 2;
        var byVariables = context.Shelves.Where(s => new[] { first, last }.Contains(s.Id)).Select(s => s.Id);
        Assert.Equal(["1", "2"], ReferenceForum.Query(byVariables.OrderBy(id => id), Setup).Select(row => row[0]));
    }

    private const string Setup = """
        CREATE TABLE "Shelves" ("Id" INTEGER PRIMARY KEY, "Name" VARCHAR NOT NULL, "Forums" INTEGER ARRAY NOT NULL, "Levels" INTEGER ARRAY);
        INSERT INTO "Shelves" VALUES (1, 'ada', ARRAY[1,2,3], ARRAY[1,NULL,2]);
        INSERT INTO "Shelves" VALUES (2, 'grace', ARRAY[2], ARRAY[2]);
        INSERT INTO "Shelves" VALUES (3, 'linus', ARRAY[3], ARRAY[]);
        """;

    [Fact]
    public void Independent_array_is_unnested_into_rows_on_reference_h2()
    {
        using var context = Context();

        // A join against a list written in the query does not reference the outer row.
        var query = context.Shelves
            .Join(new[] { 1, 2 }, s => s.Id, x => x, (s, x) => s.Name)
            .OrderBy(n => n);
        Assert.Equal(
            ["ada", "grace"],
            ReferenceForum.Query(query, Setup).Select(row => row[0]));
    }

    [Fact]
    public void Independent_array_is_unnested_into_rows_on_the_port()
    {
        // A memory database dies with its last connection, so the connection stays open.
        using var connection = new H2Sharp.Data.H2Connection("Data Source=" + "shelves_live_" + Guid.NewGuid().ToString("N") + ";Storage=Memory");
        connection.Open();
        using var context = new ShelfContext(new DbContextOptionsBuilder<ShelfContext>().UseH2(connection).Options);
        Assert.True(context.Database.EnsureCreated());

        context.Shelves.AddRange(
            new Shelf { Id = 1, Name = "ada", Forums = [1, 2, 3], Levels = [1, null, 2] },
            new Shelf { Id = 2, Name = "grace", Forums = [2], Levels = [2] },
            new Shelf { Id = 3, Name = "linus", Forums = [3], Levels = [] });
        context.SaveChanges();

        // The engine reads UNNEST for a list written in the query (issue dimzon/h2sharp#23
        // closed): the join answers the rows of the list.
        var rows = context.Shelves
            .Join(new[] { 1, 2 }, s => s.Id, x => x, (s, x) => s.Name)
            .OrderBy(n => n)
            .ToList();

        Assert.Equal(["ada", "grace"], rows);
    }

    [Fact]
    public void Any_asks_about_a_single_value()
    {
        using var context = Context();
        Verify(context, s => s.Forums.Any(f => f == 2), [1, 2]);
    }

    [Fact]
    public void Quantified_checks_run_on_the_port_through_LATERAL_UNNEST()
    {
        using var connection = new H2Sharp.Data.H2Connection(
            "Data Source=" + "shelves_lateral_" + Guid.NewGuid().ToString("N") + ";Storage=Memory");
        connection.Open();
        using var context = new ShelfContext(
            new DbContextOptionsBuilder<ShelfContext>().UseH2(connection).Options);
        Assert.True(context.Database.EnsureCreated());
        context.Shelves.AddRange(
            new Shelf { Id = 1, Name = "ada", Forums = [1, 2, 3], Levels = [1, null, 2] },
            new Shelf { Id = 2, Name = "grace", Forums = [2], Levels = [2] },
            new Shelf { Id = 3, Name = "linus", Forums = [3], Levels = [] });
        context.SaveChanges();

        Assert.Equal([1, 2, 3],
            context.Shelves.Where(s => s.Forums.All(f => f > 0)).OrderBy(s => s.Id).Select(s => s.Id).ToList());
        Assert.Equal([1, 2, 3],
            context.Shelves.Where(s => s.Forums.Any(f => f > 1)).OrderBy(s => s.Id).Select(s => s.Id).ToList());
        Assert.Equal([2],
            context.Shelves.Where(s => s.Levels.FirstOrDefault() == 2).OrderBy(s => s.Id).Select(s => s.Id).ToList());
        var unequal = Assert.Throws<InvalidOperationException>(
            () => context.Shelves.Where(s => s.Forums.Any(f => f != 2)).ToList());
        Assert.Contains("could not be translated", unequal.Message, StringComparison.Ordinal);
        Assert.Equal([1, 2, 3],
            context.Shelves.Where(s => s.Forums.Concat(new[] { 9 }).Contains(9))
                .OrderBy(s => s.Id).Select(s => s.Id).ToList());
        Assert.Equal([1, 2, 2, 3], context.Shelves.SelectMany(s => s.Forums.Take(2)).OrderBy(f => f).ToList());
    }

    [Fact]
    public void Counts_lengths_and_first_positions_come_from_the_array()
    {
        using var context = Context();
        Verify(context, s => s.Forums.Length == 3, [1]);
        Verify(context, s => s.Forums.Count() == 1, [2, 3]);
        Verify(context, s => s.Forums.Any(), [1, 2, 3]);
        Verify(context, s => s.Levels.Length == s.Forums.Length, [1, 2]);
        Verify(context, s => s.Forums[0] == 2, [2]);
        var index = 1;
        Verify(context, s => s.Forums.Length > index && s.Forums[index] == 2, [1]);
        Verify(context, s => s.Forums.First() == 2, [2]);
        Verify(context, s => s.Forums.Skip(1).Contains(2), [1]);
    }

    [Fact]
    public void Whole_arrays_are_compared()
    {
        using var context = Context();
        var subscribed = new[] { 2 };
        Verify(context, s => s.Forums.SequenceEqual(subscribed), [2]);
        var literal = new[] { 1, 2, 3 };
        Verify(context, s => s.Forums.SequenceEqual(literal), [1]);
        var extra = new[] { 9 };
        Verify(context, s => s.Forums.Concat(extra).Contains(9), [1, 2, 3]);
    }

    [Fact]
    public void Lists_are_stored_as_arrays_on_reference_h2()
    {
        using var context = ListContext();
        VerifyList(context, s => s.Tags.Contains(2), [1, 2]);
        VerifyList(context, s => !s.Tags.Contains(2), [3]);
        VerifyList(context, s => s.Tags.Count == 1, [2, 3]);
        VerifyList(context, s => s.Tags[0] == 2, [2]);
        var wanted = new List<int> { 2 };
        VerifyList(context, s => s.Tags.SequenceEqual(wanted), [2]);
    }

    private const string ListSetup = """
        CREATE TABLE "ListShelves" ("Id" INTEGER PRIMARY KEY, "Name" VARCHAR NOT NULL, "Tags" INTEGER ARRAY NOT NULL);
        INSERT INTO "ListShelves" VALUES (1, 'ada', ARRAY[1,2,3]);
        INSERT INTO "ListShelves" VALUES (2, 'grace', ARRAY[2]);
        INSERT INTO "ListShelves" VALUES (3, 'linus', ARRAY[3]);
        """;

    private static ListShelfContext ListContext()
        => new(new DbContextOptionsBuilder<ListShelfContext>().UseH2("Data Source=" + "listshelves_" + Guid.NewGuid().ToString("N") + ";Storage=Memory").Options);

    private static void VerifyList(ListShelfContext context, Expression<Func<ListShelf, bool>> predicate, int[] expected)
    {
        var query = context.Shelves.Where(predicate).OrderBy(s => s.Id).Select(s => s.Id);
        using var command = query.CreateDbCommand();
        var rows = H2ReferenceOracle.Query(ListSetup, ReferenceForum.Sql(command));
        Assert.Equal(expected.Select(i => i.ToString()), rows.Select(row => row[0]));
    }

    private sealed class ListShelf
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public List<int> Tags { get; set; } = [];
    }

    private sealed class ListShelfContext(DbContextOptions<ListShelfContext> options) : DbContext(options)
    {
        public DbSet<ListShelf> Shelves => Set<ListShelf>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ListShelf>().ToTable("ListShelves");
            modelBuilder.Entity<ListShelf>().Property(s => s.Id).ValueGeneratedNever();
        }
    }

    private static ShelfContext Context()
        => new(new DbContextOptionsBuilder<ShelfContext>().UseH2("Data Source=" + "shelves_" + Guid.NewGuid().ToString("N") + ";Storage=Memory").Options);

    private static void Verify(ShelfContext context, Expression<Func<Shelf, bool>> predicate, int[] expected)
    {
        var query = context.Shelves.Where(predicate).OrderBy(s => s.Id).Select(s => s.Id);
        using var command = query.CreateDbCommand();
        var rows = H2ReferenceOracle.Query(Setup, ReferenceForum.Sql(command));
        Assert.Equal(expected.Select(i => i.ToString()), rows.Select(row => row[0]));
    }

    private sealed class Shelf
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int[] Forums { get; set; } = [];
        public int?[] Levels { get; set; } = [];
    }

    private sealed class ShelfContext(DbContextOptions<ShelfContext> options) : DbContext(options)
    {
        public DbSet<Shelf> Shelves => Set<Shelf>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Shelf>().ToTable("Shelves");
            modelBuilder.Entity<Shelf>().Property(s => s.Id).ValueGeneratedNever();
        }
    }
}
