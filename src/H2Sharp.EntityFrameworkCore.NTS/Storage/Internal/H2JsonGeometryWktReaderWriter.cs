using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.Json;
using NetTopologySuite.IO;

// ReSharper disable once CheckNamespace
namespace H2Sharp.EntityFrameworkCore.Storage.Internal;

/// <summary>
///     Reads and writes JSON using the well-known-text format for <see cref="Geometry" /> values.
/// </summary>
public sealed class H2JsonGeometryWktReaderWriter : JsonValueReaderWriter<Geometry>
{
    private static readonly PropertyInfo InstanceProperty = typeof(H2JsonGeometryWktReaderWriter).GetProperty(nameof(Instance))!;

    private static readonly WKTReader WktReader = new();

    /// <summary>
    ///     The singleton instance of this stateless reader/writer.
    /// </summary>
    public static H2JsonGeometryWktReaderWriter Instance { get; } = new();

    private H2JsonGeometryWktReaderWriter()
    {
    }

    /// <inheritdoc />
    public override Geometry FromJsonTyped(ref Utf8JsonReaderManager manager, object? existingObject = null)
    {
        string text = manager.CurrentReader.GetString()!;

        // The writer prefixes the WKT with the PostgreSQL-style SRID marker. NetTopologySuite's
        // WKTReader does not consume it, so strip it here and apply it to the geometry instead
        // of letting it corrupt the first coordinate.
        int srid = 0;
        bool hasSrid = text.StartsWith("SRID=", StringComparison.Ordinal);
        if (hasSrid)
        {
            int semicolon = text.IndexOf(';');
            if (semicolon > "SRID=".Length
                && int.TryParse(
                    text.AsSpan("SRID=".Length, semicolon - "SRID=".Length),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int parsed))
            {
                srid = parsed;
                text = text[(semicolon + 1)..];
            }
            else
            {
                hasSrid = false;
            }
        }

        Geometry geometry = WktReader.Read(text);
        if (hasSrid)
        {
            geometry.SRID = srid;
        }

        return geometry;
    }

    /// <inheritdoc />
    public override void ToJsonTyped(Utf8JsonWriter writer, Geometry value)
    {
        var wkt = value.ToText();

        // If the SRID is defined, prefix the WKT with it (SRID=4326;POINT(-44.3 60.1))
        // Although this is a PostgreSQL extension, NetTopologySuite supports it (see #3236)
        if (value.SRID > 0)
        {
            wkt = $"SRID={value.SRID};{wkt}";
        }

        writer.WriteStringValue(wkt);
    }

    /// <inheritdoc />
    public override Expression ConstructorExpression => Expression.Property(null, InstanceProperty);
}
