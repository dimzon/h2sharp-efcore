using System.Text.Json;
using H2Sharp.Data;
using H2Sharp.Data.Extensions;

namespace H2Sharp.EntityFrameworkCore.Storage.Internal;

/// <summary>
///     Provider-owned JSON path functions. H2 2.5 has only JSON_OBJECT/JSON_ARRAY, so EF's
///     JsonScalarExpression paths are translated to these registered .NET functions (ADR-001)
///     instead of PostgreSQL's -&gt; operators.
/// </summary>
internal static class H2JsonPathUdfs
{
    internal const string ExtractName = "____ef_json_extract";
    internal const string QueryName = "____ef_json_query";
    internal const string ArrayElementsText = "____ef_json_array_elements_text";
    internal const string JsonEach = "____ef_json_each";

    internal static void Register(IH2Extensions extensions)
    {
        extensions.RegisterUdf<byte[]?, string?, string?>(
            ExtractName, (document, segment) => JsonPath.ExtractText(document, segment), deterministic: true);
        extensions.RegisterUdf<byte[]?, string?, byte[]?>(
            QueryName, (document, segment) => JsonPath.QueryJson(document, segment), deterministic: true);
        extensions.RegisterTableUdf<byte[]?>(ArrayElementsText, JsonPath.ArrayElementsText, deterministic: true);
        extensions.RegisterTableUdf<byte[]?, string?>(
            JsonEach, (document, path) => JsonPath.JsonEach(document, path), deterministic: true);
    }

    internal static class JsonPath
    {
        internal static string? ExtractText(byte[]? document, string? segment)
        {
            if (document is null || segment is null)
            {
                return null;
            }

            using JsonDocument json = ParseDocument(document);
            JsonElement value = Select(json.RootElement, segment);
            return value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : value.GetRawText();
        }

        internal static byte[]? QueryJson(byte[]? document, string? segment)
        {
            if (document is null || segment is null)
            {
                return null;
            }

            using JsonDocument json = ParseDocument(document);
            return System.Text.Encoding.UTF8.GetBytes(Select(json.RootElement, segment).GetRawText());
        }

        internal static H2TableUdfResult JsonEach(byte[]? document, string? path)
        {
            H2TableUdfColumn[] columns =
            [
                new("key", typeof(int)),
                // The element is a JSON document, not the text it was printed as: EF's JSON
                // mapping materializes it through DbDataReader.GetStream.
                new("value", typeof(JsonElement))
            ];
            if (document is null)
            {
                return new H2TableUdfResult(columns, Array.Empty<object?[]>());
            }

            using JsonDocument json = ParseDocument(document);
            JsonElement array = Navigate(json.RootElement, path);
            object?[][] rows = array.EnumerateArray()
                .Select((element, index) => new object?[]
                {
                    index,
                    element.Clone()
                })
                .ToArray();
            return new H2TableUdfResult(columns, rows);
        }

        internal static H2TableUdfResult ArrayElementsText(byte[]? document)
        {
            H2TableUdfColumn[] columns =
            [
                new("value", typeof(string)),
                new("ordinality", typeof(int))
            ];
            if (document is null)
            {
                return new H2TableUdfResult(columns, Array.Empty<object?[]>());
            }

            using JsonDocument json = ParseDocument(document);
            object?[][] rows = json.RootElement.EnumerateArray()
                .Select((element, index) => new object?[]
                {
                    element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText(),
                    index + 1
                })
                .ToArray();
            return new H2TableUdfResult(columns, rows);
        }

        // The PG test suites seed JSON with plain string literals, which H2 stores as JSON
        // string scalars. The provider's own writes are documents; unwrap the scalar form so
        // both shapes answer the same EF path.
        private static JsonDocument ParseDocument(byte[] bytes)
        {
            JsonDocument document = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes));
            if (document.RootElement.ValueKind != JsonValueKind.String)
            {
                return document;
            }

            string inner = document.RootElement.GetString()!;
            document.Dispose();
            return JsonDocument.Parse(inner);
        }

        private static JsonElement Navigate(JsonElement root, string? path)
        {
            JsonElement current = root;
            if (string.IsNullOrEmpty(path) || path == "$")
            {
                return current;
            }

            int position = path[0] == '$' ? 1 : 0;
            while (position < path.Length)
            {
                if (path[position] == '.')
                {
                    position++;
                    int start = position;
                    while (position < path.Length && path[position] is not ('.' or '['))
                    {
                        position++;
                    }

                    current = current.GetProperty(path[start..position]);
                }
                else if (path[position] == '[')
                {
                    int start = ++position;
                    while (position < path.Length && path[position] != ']')
                    {
                        position++;
                    }

                    current = current[int.Parse(path[start..position])];
                    position++;
                }
                else
                {
                    position++;
                }
            }

            return current;
        }

        private static JsonElement Select(JsonElement element, string segment)
        {
            if (segment.Length >= 2 && segment[0] == '[' && segment[^1] == ']')
            {
                return element[int.Parse(segment[1..^1])];
            }

            // EF Core passes an array index as a bare decimal segment when the index comes from a
            // variable or a captured closure member (CAST($1 AS VARCHAR) on the SQL side).
            return element.ValueKind == JsonValueKind.Array && int.TryParse(segment, out int index)
                ? element[index]
                : element.GetProperty(segment);
        }
    }
}
