using System.Globalization;
using NetTopologySuite.IO;

namespace H2Sharp.EntityFrameworkCore.Storage.Internal;

/// <summary>
///     Converts a geometry to and from the EWKT string H2's JSON/WKT boundary uses. The
///     converter gives the base geometry mapping a provider CLR type (string), so the reader
///     asks <see cref="System.Data.Common.DbDataReader.GetString" /> and then parses WKT instead
///     of trying to cast a string to a geometry.
/// </summary>
public class H2GeometryEwktConverter<TGeometry> : ValueConverter<TGeometry, string>
    where TGeometry : Geometry
{
    /// <summary>
    ///     Creates the converter.
    /// </summary>
    public H2GeometryEwktConverter()
        : base(
            geometry => ToEwkt(geometry),
            text => (TGeometry)FromEwkt(text))
    {
    }

    internal static string ToEwkt(TGeometry geometry)
        => geometry.SRID > 0
            ? "SRID=" + geometry.SRID.ToString(CultureInfo.InvariantCulture) + ";" + geometry.AsText()
            : geometry.AsText();

    internal static Geometry FromEwkt(string text)
    {
        int srid = 0;
        if (text.StartsWith("SRID=", StringComparison.Ordinal))
        {
            int semicolon = text.IndexOf(';');
            if (semicolon > 5 && int.TryParse(text.AsSpan(5, semicolon - 5), out int parsed))
            {
                srid = parsed;
                text = text[(semicolon + 1)..];
            }
        }

        Geometry geometry = new WKTReader().Read(text);
        geometry.SRID = srid;
        return geometry;
    }
}
