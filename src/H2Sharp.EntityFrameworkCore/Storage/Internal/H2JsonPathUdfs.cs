using System.Text.Json;
using System.Text.Json.Nodes;
using H2Sharp.Data;
using H2Sharp.Data.Extensions;
using H2Sharp.EntityFrameworkCore.Storage.Internal.Mapping;
using Microsoft.EntityFrameworkCore.Storage.Json;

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
    internal const string BytesName = "____ef_json_bytes";
    internal const string ArrayElementsText = "____ef_json_array_elements_text";
    internal const string JsonEach = "____ef_json_each";
    internal const string SetName = "____ef_json_set";
    internal const string SetDateName = "____ef_json_set_date";
    internal const string SetTimeName = "____ef_json_set_time";
    internal const string SetTimestampName = "____ef_json_set_timestamp";
    internal const string SetTimestampTzName = "____ef_json_set_timestamptz";
    internal const string SetIntervalName = "____ef_json_set_interval";
    internal const string SetUuidName = "____ef_json_set_uuid";
    internal const string SetBinaryName = "____ef_json_set_binary";
    internal const string ContainsName = "____ef_json_contains";
    internal const string ContainedName = "____ef_json_contained";
    internal const string ExistsName = "____ef_json_exists";
    internal const string ExistsAnyName = "____ef_json_exists_any";
    internal const string ExistsAllName = "____ef_json_exists_all";
    internal const string TypeofName = "____ef_json_typeof";
    internal const string ParseName = "____ef_json_parse";
    internal const string ArrayLengthName = "____ef_json_array_length";

    internal static void Register(IH2Extensions extensions)
    {
        extensions.RegisterUdf<byte[]?, string?, string?>(
            ExtractName, (document, segment) => JsonPath.ExtractText(document, segment), deterministic: true);
        extensions.RegisterUdf<byte[]?, string?, byte[]?>(
            QueryName, (document, segment) => JsonPath.QueryJson(document, segment), deterministic: true);
        extensions.RegisterUdf<byte[]?, string?, byte[]?>(
            BytesName, (document, segment) => JsonPath.DecodeBytes(document, segment), deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, string?, int, JsonElement?>(
            SetName, JsonPath.Set, deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, DateOnly?, JsonElement?>(
            SetDateName,
            (document, path, value) => JsonPath.SetSerialized(
                document, path, H2DateOnlyTypeMapping.H2JsonDateOnlyReaderWriter.Instance, value),
            deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, TimeOnly?, JsonElement?>(
            SetTimeName,
            (document, path, value) => JsonPath.SetSerialized(
                document, path, JsonTimeOnlyReaderWriter.Instance, value),
            deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, DateTime?, JsonElement?>(
            SetTimestampName,
            (document, path, value) => JsonPath.SetSerialized(
                document, path, H2TimestampTypeMapping.H2JsonTimestampReaderWriter.Instance, value),
            deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, DateTimeOffset?, JsonElement?>(
            SetTimestampTzName,
            (document, path, value) => JsonPath.SetSerialized(
                document, path, H2TimestampTzTypeMapping.H2JsonTimestampTzDateTimeOffsetReaderWriter.Instance, value),
            deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, TimeSpan?, JsonElement?>(
            SetIntervalName,
            (document, path, value) => JsonPath.SetSerialized(
                document, path, H2IntervalTypeMapping.H2JsonTimeSpanReaderWriter.Instance, value),
            deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, Guid?, JsonElement?>(
            SetUuidName,
            (document, path, value) => JsonPath.SetSerializedJson(document, path, value),
            deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, byte[]?, JsonElement?>(
            SetBinaryName,
            (document, path, value) => JsonPath.SetSerializedJson(document, path, value),
            deterministic: true);
        extensions.RegisterTableUdf<byte[]?>(ArrayElementsText, JsonPath.ArrayElementsText, deterministic: true);
        extensions.RegisterTableUdf<byte[]?, string?>(
            JsonEach, (document, path) => JsonPath.JsonEach(document, path), deterministic: true);

        // Containment and existence are PostgreSQL's jsonb operators, which H2 2.5 does not
        // have. The provider registers them as functions over the JSON type's text.
        extensions.RegisterUdf<JsonElement?, JsonElement?, bool>(
            ContainsName, JsonPath.Contains, deterministic: true);
        extensions.RegisterUdf<JsonElement?, JsonElement?, bool>(
            ContainedName, (contained, json) => JsonPath.Contains(json, contained), deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?, bool>(
            ExistsName, JsonPath.Exists, deterministic: true);
        extensions.RegisterUdf<JsonElement?, JsonElement?, bool>(
            ExistsAnyName, JsonPath.ExistsAny, deterministic: true);
        extensions.RegisterUdf<JsonElement?, JsonElement?, bool>(
            ExistsAllName, JsonPath.ExistsAll, deterministic: true);
        extensions.RegisterUdf<JsonElement?, string?>(
            TypeofName, JsonPath.Typeof, deterministic: true);
        extensions.RegisterUdf<string?, JsonElement?>(
            ParseName, JsonPath.Parse, deterministic: true);
        extensions.RegisterUdf<JsonElement?, int?>(
            ArrayLengthName, JsonPath.ArrayLength, deterministic: true);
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
            return value.ValueKind switch
            {
                JsonValueKind.Undefined or JsonValueKind.Null => null,
                JsonValueKind.String => value.GetString(),
                _ => value.GetRawText()
            };
        }

        internal static byte[]? QueryJson(byte[]? document, string? segment)
        {
            if (document is null || segment is null)
            {
                return null;
            }

            using JsonDocument json = ParseDocument(document);
            JsonElement value = Select(json.RootElement, segment);
            return value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
                ? null
                : System.Text.Encoding.UTF8.GetBytes(value.GetRawText());
        }

        internal static byte[]? DecodeBytes(byte[]? document, string? segment)
        {
            if (document is null || segment is null)
            {
                return null;
            }

            using JsonDocument json = ParseDocument(document);
            JsonElement value = Select(json.RootElement, segment);
            return value.ValueKind switch
            {
                JsonValueKind.Undefined or JsonValueKind.Null => null,
                JsonValueKind.String => Convert.FromBase64String(value.GetString()!),
                _ => System.Text.Encoding.UTF8.GetBytes(value.GetRawText())
            };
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
                    // JSON null is SQL NULL, as in ExtractText: the raw text "null" is not
                    // an integer and would fail the CAST around the element.
                    element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
                        ? null
                        : element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText(),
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

            // The PG test suites seed JSON columns with plain string literals, which H2 stores
            // as JSON string scalars. A string that is itself a document is unwrapped; a real
            // JSON string such as "foo" stays the string it is, and path lookup finds nothing.
            string inner = document.RootElement.GetString()!;
            try
            {
                JsonDocument nested = JsonDocument.Parse(inner);
                document.Dispose();
                return nested;
            }
            catch (JsonException)
            {
                return document;
            }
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

        internal static JsonElement? Set(
            JsonElement? document, string? path, string? value, int mode)
        {
            if (document is null)
            {
                return null;
            }

            JsonNode? node = ParseValue(value, mode);
            if (path is null || path == "$")
            {
                return node is null ? null : JsonSerializer.SerializeToElement(node);
            }

            JsonNode? root = JsonNode.Parse(document.Value.GetRawText());
            if (root is null)
            {
                return null;
            }

            SetPath(root, path, node);
            return JsonSerializer.SerializeToElement(root);
        }

        // 0: JSON_ARRAY(value NULL ON NULL) from a scalar; 1: a primitive-collection
        // fragment; 2: a complete JSON value.
        private static JsonNode? ParseValue(string? value, int mode)
        {
            if (value is null)
            {
                // SQL NULL means the value itself is JSON null, not a one-element array.
                return null;
            }

            switch (mode)
            {
                case 0:
                    JsonArray? array = JsonNode.Parse(value) as JsonArray;
                    if (array is null || array.Count == 0 || array[0] is null)
                    {
                        return null;
                    }

                    return JsonNode.Parse(array[0]!.ToJsonString());

                case 1:
                    string fragment = value.Trim();
                    if (fragment.Length == 0)
                    {
                        return new JsonArray();
                    }

                    return JsonNode.Parse(
                        fragment[0] == '[' ? fragment : "[" + fragment + "]");

                default:
                    return JsonNode.Parse(value);
            }
        }

        internal static JsonElement? SetSerialized<T>(
            JsonElement? document, string? path, JsonValueReaderWriter<T> writer, T? value)
            where T : struct
            => Set(
                document,
                path,
                value.HasValue ? writer.ToJsonString(value.Value) : "null",
                2);

        internal static JsonElement? SetSerializedJson<T>(
            JsonElement? document, string? path, T value)
            => Set(document, path, JsonSerializer.Serialize(value), 2);

        private static void SetPath(JsonNode root, string path, JsonNode? value)
        {
            (string? Property, int? Index)[] segments = ParsePath(path);
            JsonNode current = root;
            for (int i = 0; i < segments.Length; i++)
            {
                (string? property, int? index) = segments[i];
                bool last = i == segments.Length - 1;
                if (property is not null)
                {
                    if (current is not JsonObject obj)
                    {
                        throw new InvalidOperationException("JSON path property expects an object.");
                    }

                    if (last)
                    {
                        obj[property] = value;
                        return;
                    }

                    if (obj[property] is not JsonNode next)
                    {
                        next = segments[i + 1].Index is not null ? new JsonArray() : new JsonObject();
                        obj[property] = next;
                    }

                    current = next;
                }
                else
                {
                    if (current is not JsonArray array || index is null)
                    {
                        throw new InvalidOperationException("JSON path index expects an array.");
                    }

                    while (array.Count <= index)
                    {
                        array.Add(null);
                    }

                    if (last)
                    {
                        array[index.Value] = value;
                        return;
                    }

                    if (array[index.Value] is not JsonNode next)
                    {
                        next = segments[i + 1].Index is not null ? new JsonArray() : new JsonObject();
                        array[index.Value] = next;
                    }

                    current = next;
                }
            }
        }

        private static (string? Property, int? Index)[] ParsePath(string path)
        {
            List<(string?, int?)> segments = [];
            int position = path.StartsWith('$') ? 1 : 0;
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

                    segments.Add((path[start..position], null));
                }
                else if (path[position] == '[')
                {
                    int start = ++position;
                    while (position < path.Length && path[position] != ']')
                    {
                        position++;
                    }

                    segments.Add((null, int.Parse(path[start..position])));
                    position++;
                }
                else
                {
                    position++;
                }
            }

            return [.. segments];
        }

        private static JsonElement Select(JsonElement element, string segment)
        {
            if (segment.Length >= 2 && segment[0] == '[' && segment[^1] == ']')
            {
                return SelectArrayIndex(element, int.Parse(segment[1..^1]));
            }

            // EF Core passes an array index as a bare decimal segment when the index comes from a
            // variable or a captured closure member (CAST($1 AS VARCHAR) on the SQL side).
            if (element.ValueKind == JsonValueKind.Array && int.TryParse(segment, out int index))
            {
                return SelectArrayIndex(element, index);
            }

            return element.ValueKind == JsonValueKind.Object
                && element.TryGetProperty(segment, out JsonElement property)
                    ? property
                    : default;
        }

        private static JsonElement SelectArrayIndex(JsonElement element, int index)
            => element.ValueKind == JsonValueKind.Array && index >= 0 && index < element.GetArrayLength()
                ? element[index]
                : default;

        internal static int? ArrayLength(JsonElement? document)
            => document is { ValueKind: JsonValueKind.Array } array ? array.GetArrayLength() : null;

        internal static JsonElement? Parse(string? text)
        {
            if (text is null)
            {
                return null;
            }

            using JsonDocument document = JsonDocument.Parse(text);
            return document.RootElement.Clone();
        }

        internal static bool Contains(JsonElement? document, JsonElement? contained)
            => document is { } left && contained is { } right && Contains(left, right);

        private static bool Contains(JsonElement left, JsonElement right)
        {
            switch (right.ValueKind)
            {
                case JsonValueKind.Object:
                    if (left.ValueKind != JsonValueKind.Object)
                    {
                        return false;
                    }

                    foreach (JsonProperty property in right.EnumerateObject())
                    {
                        if (!left.TryGetProperty(property.Name, out JsonElement value)
                            || !Contains(value, property.Value))
                        {
                            return false;
                        }
                    }

                    return true;

                case JsonValueKind.Array:
                    if (left.ValueKind != JsonValueKind.Array)
                    {
                        return false;
                    }

                    foreach (JsonElement item in right.EnumerateArray())
                    {
                        bool found = false;
                        foreach (JsonElement candidate in left.EnumerateArray())
                        {
                            if (Contains(candidate, item))
                            {
                                found = true;
                                break;
                            }
                        }

                        if (!found)
                        {
                            return false;
                        }
                    }

                    return true;

                case JsonValueKind.Number:
                    if (left.ValueKind != JsonValueKind.Number)
                    {
                        return false;
                    }

                    if (left.TryGetDecimal(out decimal leftDecimal) && right.TryGetDecimal(out decimal rightDecimal))
                    {
                        return leftDecimal == rightDecimal;
                    }

                    return left.TryGetDouble(out double leftDouble)
                        && right.TryGetDouble(out double rightDouble)
                        && leftDouble.Equals(rightDouble);

                case JsonValueKind.String:
                    return left.ValueKind == JsonValueKind.String
                        && left.GetString() == right.GetString();

                case JsonValueKind.True:
                case JsonValueKind.False:
                case JsonValueKind.Null:
                    return left.ValueKind == right.ValueKind;

                default:
                    return false;
            }
        }

        internal static bool Exists(JsonElement? document, string? key)
            => document is { } value && HasKey(value, key);

        private static bool HasKey(JsonElement document, string? key)
        {
            if (key is null)
            {
                return false;
            }

            return document.ValueKind switch
            {
                JsonValueKind.Object => document.TryGetProperty(key, out _),
                JsonValueKind.Array => document.EnumerateArray()
                    .Any(element => element.ValueKind == JsonValueKind.String && element.GetString() == key),
                _ => false
            };
        }

        internal static bool ExistsAny(JsonElement? document, JsonElement? keys)
            => document is { } value
                && keys is { ValueKind: JsonValueKind.Array } keyArray
                && keyArray.EnumerateArray().Any(key => HasKey(value, KeyText(key)));

        internal static bool ExistsAll(JsonElement? document, JsonElement? keys)
            => document is { } value
                && keys is { ValueKind: JsonValueKind.Array } keyArray
                && keyArray.EnumerateArray().All(key => HasKey(value, KeyText(key)));

        private static string? KeyText(JsonElement key)
            => key.ValueKind == JsonValueKind.String ? key.GetString() : null;

        internal static string? Typeof(JsonElement? document)
            => document?.ValueKind switch
            {
                JsonValueKind.Object => "object",
                JsonValueKind.Array => "array",
                JsonValueKind.String => "string",
                JsonValueKind.Number => "number",
                JsonValueKind.True or JsonValueKind.False => "boolean",
                JsonValueKind.Null => "null",
                _ => null
            };
    }
}
