<p align="center">
  <img src="assets/h2sharp-icon-512.png" alt="H2Sharp" width="120">
</p>

# H2Sharp.EntityFrameworkCore

Entity Framework Core provider for **H2Sharp** — the C# port of H2 Database 2.5.

> **Status: alpha, functional suite green.** On the current engine the provider passes
> **22 917** functional tests with **0** failures and **172** skips on `net9.0` and
> `net10.0`; the skips are upstream EF Core skips and H2 limitations, not failing tests.
> The suites still outside compilation are the ones that need PostgreSQL features H2 2.5
> does not have — geography and range types, the PostgreSQL extensions, and the
> PostGIS-shaped GearsOfWar model. What is missing and why is listed in
> [docs/DIVERGENCES.md](docs/DIVERGENCES.md).

The provider is built for **.NET 8** and **.NET 10**; the engine under it has both as well.
Released packages: `H2Sharp.EntityFrameworkCore` `9.0.12-alpha.14`, with
`H2Sharp.EntityFrameworkCore.NetTopologySuite` and `.NodaTime` of the same version.

## Documentation and packages

| | |
|---|---|
| **Documentation** | [dimzon.github.io/h2sharp-site](https://dimzon.github.io/h2sharp-site/) — the SQL reference pinned to the ported version, the .NET API and the status |
| **This provider** | [`H2Sharp.EntityFrameworkCore`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore) · [`.NetTopologySuite`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.NetTopologySuite) · [`.NodaTime`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.NodaTime) |
| **Engine** | [H2Sharp](https://github.com/dimzon/h2sharp) — [`H2Sharp`](https://www.nuget.org/packages/H2Sharp) |
| **linq2db provider** | [H2Sharp.Linq2Db](https://github.com/dimzon/h2sharp-linq2db) — [`H2Sharp.Linq2Db`](https://www.nuget.org/packages/H2Sharp.Linq2Db) |
| **Window and binary functions** | [H2Sharp.EntityFrameworkCore.Extensions](https://github.com/dimzon/h2sharp-efcore-extensions) — [`WindowFunctions`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.WindowFunctions) · [`BinaryFunctions`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.BinaryFunctions) |


## What it is

A fork of the **EFCore.PG** provider (Npgsql's provider for PostgreSQL), with PostgreSQL's
surface replaced by H2's: the type mappings, the migrations SQL generator, the connection and
the DDL are H2's. H2's equivalents are used where they exist: `jsonb` maps to H2 `json`,
`citext` to `VARCHAR_IGNORECASE`, and spatial functions are provided by the
`NetTopologySuite` package over H2 `GEOMETRY`. Features with no H2 equivalent — ranges,
network address types, PostgreSQL extensions and full-text search — are listed in
[docs/DIVERGENCES.md](docs/DIVERGENCES.md).

The point of the fork is to keep EF Core's own specification suite as the measure of the
provider: the tests are inherited from EF Core, not written for H2.

## Tests

The functional suite is green against the local engine checkout:

```sh
dotnet test test/H2Sharp.EntityFrameworkCore.FunctionalTests/H2Sharp.EntityFrameworkCore.FunctionalTests.csproj \
  -p:H2SharpProject=../h2sharp/src/H2Sharp/H2Sharp.csproj
```

The suites that remain outside compilation need kinds H2 2.5 does not have (geography,
ranges, PostgreSQL extensions, the PostGIS-shaped model); they are listed with the reason in
[docs/DIVERGENCES.md](docs/DIVERGENCES.md). The rules the work follows are in
[AGENTS.md](AGENTS.md).

## Using it

```csharp
await using var ctx = new BlogContext();
await ctx.Database.EnsureDeletedAsync();
await ctx.Database.EnsureCreatedAsync();

ctx.Blogs.Add(new() { Name = "FooBlog" });
await ctx.SaveChangesAsync();

var fBlogs = await ctx.Blogs.Where(b => b.Name.StartsWith("F")).ToListAsync();

public class BlogContext : DbContext
{
    public DbSet<Blog> Blogs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseH2("Data Source=mydatabase;Storage=Memory");
}
```

An H2 database belongs to a **data source**: the data source creates it, keeps it alive and
hands out the connections to it. The connection string names the database, and the provider
keeps **one data source per database** — every context with that connection string works with
the same one. An application that wants to own the database itself hands its own data source
over, and the provider takes the connections from it:

```csharp
using H2DataSource dataSource = new H2DataSourceBuilder("Data Source=mydatabase;Storage=Memory")
    .Build();

optionsBuilder.UseH2(dataSource);
```

The connection string is the classic `key=value` spelling the engine's ADO layer takes:
`Data Source` names the database, `Storage` says whether it is `Memory` or `File`, and the
other keys are the settings of the engine. A JDBC URL is not a connection string here.

**[docs/USAGE.md](docs/USAGE.md) is the guide**: connecting, the context, mapping, value
generation, migrations, scaffolding, the functions of H2, window functions, the catalogue, the
SQL the provider generates, and what does not work yet.

## H2's own functions

`EF.Functions` reaches the built-in functions of the database. The provider offers the ones
H2 has and the engine can run — the date and time ones, the string, binary, number and bit
ones — each checked against the engine:

```csharp
EF.Functions.DateAdd("DAY", 1, blog.Created)   // DATEADD('DAY', 1, ...)
EF.Functions.Locate(blog.Name, "foo")           // LOCATE(...) -- H2 takes the substring first
EF.Functions.Extract("YEAR", blog.Created)      // YEAR(...)
EF.Functions.LeftPad(blog.Name, 10, "0")        // LPAD(...)
```

The list of what is offered and what the engine does not run yet is in
[docs/DIVERGENCES.md](docs/DIVERGENCES.md).

## Related projects

* The engine this provider talks to: **[H2Sharp](https://github.com/dimzon/h2sharp)** —
  [`H2Sharp`](https://www.nuget.org/packages/H2Sharp) on NuGet.
* The sibling provider for linq2db: **[H2Sharp.Linq2Db](https://github.com/dimzon/h2sharp-linq2db)** —
  [`H2Sharp.Linq2Db`](https://www.nuget.org/packages/H2Sharp.Linq2Db) on NuGet.
* Window and binary functions for this provider:
  **[H2Sharp.EntityFrameworkCore.Extensions](https://github.com/dimzon/h2sharp-efcore-extensions)** —
  [`WindowFunctions`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.WindowFunctions)
  and [`BinaryFunctions`](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.BinaryFunctions).
* The documentation site: **[dimzon.github.io/h2sharp-site](https://dimzon.github.io/h2sharp-site/)**.
* The provider's own documentation: [docs/DIVERGENCES.md](docs/DIVERGENCES.md) for what
  differs from EF Core and from H2, [docs/DIALECT.md](docs/DIALECT.md) for the SQL it
  generates, and [docs/ROADMAP.md](docs/ROADMAP.md) for the plan.
* The provider's origin: [UPSTREAM.md](UPSTREAM.md) records the EFCore.PG commit this fork
  starts from.

## Licensing

The fork keeps the PostgreSQL License of EFCore.PG; see [LICENSE](LICENSE) and
[NOTICE](NOTICE). The engine it targets is dual-licensed under the MPL 2.0 and the EPL 1.0.
