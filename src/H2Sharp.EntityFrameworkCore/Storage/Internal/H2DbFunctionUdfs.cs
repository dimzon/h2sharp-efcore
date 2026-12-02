using System.Globalization;
using System.Text;
using H2Sharp.Data;
using H2Sharp.Data.Extensions;

namespace H2Sharp.EntityFrameworkCore.Storage.Internal;

/// <summary>
///     The provider-owned functions behind <see cref="H2DbFunctionsExtensions" />. H2 2.5 has no
///     <c>reverse</c>, <c>string_to_array</c>, <c>to_date</c> or <c>to_timestamp</c>, and no
///     timestamp distance operator; the registered .NET functions answer them (ADR-001).
/// </summary>
internal static class H2DbFunctionUdfs
{
    internal const string ReverseName = "____ef_reverse";
    internal const string ReplaceIgnoreCaseName = "____ef_replace_ignore_case";
    internal const string StringToArrayName = "____ef_string_to_array";
    internal const string StringToArrayNullName = "____ef_string_to_array_null";
    internal const string DistanceName = "____ef_distance";
    internal const string DistanceDateName = "____ef_distance_date";
    internal const string ToDateName = "____ef_to_date";
    internal const string ToTimestampName = "____ef_to_timestamp";

    internal static void Register(IH2Extensions extensions)
    {
        extensions.RegisterUdf<string?, string?>(
            ReverseName, Reverse, deterministic: true);
        extensions.RegisterUdf<string?, string?, string?, string?>(
            ReplaceIgnoreCaseName, ReplaceIgnoreCase, deterministic: true);
        extensions.RegisterUdf<string?, string?, string?[]?>(
            StringToArrayName, (value, delimiter) => StringToArray(value, delimiter, null), deterministic: true);
        extensions.RegisterUdf<string?, string?, string?, string?[]?>(
            StringToArrayNullName, StringToArray, deterministic: true);
        extensions.RegisterUdf<DateTime?, DateTime?, TimeSpan?>(
            DistanceName, Distance, deterministic: true);
        extensions.RegisterUdf<DateOnly?, DateOnly?, int?>(
            DistanceDateName, DistanceDate, deterministic: true);
        extensions.RegisterUdf<string?, string?, DateOnly?>(
            ToDateName, ToDate, deterministic: true);
        extensions.RegisterUdf<string?, string?, DateTimeOffset?>(
            ToTimestampName, ToTimestamp, deterministic: true);
    }

    private static string? ReplaceIgnoreCase(string? value, string? oldValue, string? newValue)
        => value is null || oldValue is null || newValue is null
            ? null
            : value.Replace(oldValue, newValue, StringComparison.OrdinalIgnoreCase);

    private static string? Reverse(string? value)
    {
        if (value is null)
        {
            return null;
        }

        Rune[] runes = value.EnumerateRunes().ToArray();
        Array.Reverse(runes);
        StringBuilder builder = new(value.Length);
        foreach (Rune rune in runes)
        {
            builder.Append(rune.ToString());
        }

        return builder.ToString();
    }

    private static string?[]? StringToArray(string? value, string? delimiter, string? nullString)
    {
        if (value is null)
        {
            return null;
        }

        string?[] result = delimiter switch
        {
            null => value.Select(c => c.ToString()).ToArray(),
            "" => [value],
            _ => value.Split(delimiter)
        };

        if (nullString is not null)
        {
            for (int i = 0; i < result.Length; i++)
            {
                if (result[i] == nullString)
                {
                    result[i] = null;
                }
            }
        }

        return result;
    }

    private static TimeSpan? Distance(DateTime? a, DateTime? b)
        => a is null || b is null ? null : (a.Value - b.Value).Duration();

    private static int? DistanceDate(DateOnly? a, DateOnly? b)
        => a is null || b is null ? null : Math.Abs(a.Value.DayNumber - b.Value.DayNumber);

    private static DateOnly? ToDate(string? value, string? format)
        => TryParse(value, format, out DateTime parsed) ? DateOnly.FromDateTime(parsed) : null;

    private static DateTimeOffset? ToTimestamp(string? value, string? format)
        => TryParse(value, format, out DateTime parsed)
            ? new DateTimeOffset(parsed, TimeSpan.Zero)
            : null;

    private static bool TryParse(string? value, string? format, out DateTime result)
    {
        result = default;
        if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(format))
        {
            return false;
        }

        string netFormat = ToDotNetFormat(format!);
        if (DateTime.TryParseExact(
                value, netFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
        {
            return true;
        }

        // PostgreSQL ignores input beyond the template: to_date('1997-06-28 00:00:00',
        // 'YYYY-MM-DD') still answers the date.
        return value!.Length > netFormat.Length
            && DateTime.TryParseExact(
                value[..netFormat.Length], netFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out result);
    }

    private static string ToDotNetFormat(string format)
        => format
            .Replace("HH24", "HH", StringComparison.Ordinal)
            .Replace("HH12", "hh", StringComparison.Ordinal)
            .Replace("YYYY", "yyyy", StringComparison.Ordinal)
            .Replace("YY", "yy", StringComparison.Ordinal)
            .Replace("DD", "dd", StringComparison.Ordinal)
            .Replace("MI", "mm", StringComparison.Ordinal)
            .Replace("MS", "fff", StringComparison.Ordinal)
            .Replace("US", "ffffff", StringComparison.Ordinal)
            .Replace("SS", "ss", StringComparison.Ordinal);
}
