# H2Sharp Entity Framework Core — NetTopologySuite

This plugin maps NetTopologySuite geometry types to H2 2.5 `GEOMETRY` columns.
H2 supports shape and dimension constraints, optional SRID constraints, and WKT/EWKT
literals, including `GEOMETRY 'SRID=4326;POINT (1 2)'`.

Enable the mappings when configuring your context:

```csharp
optionsBuilder.UseH2("Data Source=cities;Storage=Memory", h2 => h2.UseNetTopologySuite());
```

For a constrained point column:

```csharp
modelBuilder.Entity<City>()
    .Property(city => city.Center)
    .HasColumnType("geometry(point, 4326)");
```

`EnvelopeCombiner.CombineAsGeometry` over a group translates to H2's `ENVELOPE`
aggregate, which returns the minimum bounding box in the 2D coordinate plane.

H2 2.5 has no native PostGIS `ST_*` functions and no `GEOGRAPHY` type. The package
registers NetTopologySuite-backed functions under the familiar PostGIS names
(`ST_Area`, `ST_Buffer`, `ST_Contains`, `ST_Union`, `ST_Collect`, …) and translates the
NTS members and methods to them; geometries cross the function boundary as EWKT. Aggregate
envelopes use H2's native `ENVELOPE`. Geography/spheroid semantics and a KNN index operator
are not available; `DistanceKnn` answers the planar distance.

The provider targets H2 2.5. Port-specific implementation gaps are tracked in
[DIVERGENCES.md](https://github.com/dimzon/h2sharp-efcore/blob/h2-provider/docs/DIVERGENCES.md).

The [documentation site](https://dimzon.github.io/h2sharp-site/) covers the SQL reference, the
.NET API and the status. Related packages:
[H2Sharp](https://www.nuget.org/packages/H2Sharp) — the engine;
[H2Sharp.EntityFrameworkCore](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore) — the
provider this plugin extends;
[H2Sharp.EntityFrameworkCore.WindowFunctions](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.WindowFunctions)
and [H2Sharp.EntityFrameworkCore.BinaryFunctions](https://www.nuget.org/packages/H2Sharp.EntityFrameworkCore.BinaryFunctions) —
window and binary functions.
