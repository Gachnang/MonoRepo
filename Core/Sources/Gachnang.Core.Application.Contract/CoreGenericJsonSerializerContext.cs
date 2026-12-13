using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Gachnang.Core.Pagination;

namespace Gachnang.Core;

internal sealed class CoreGenericJsonSerializerContext : IJsonTypeInfoResolver
{
    private static readonly JsonSerializerOptions DefaultOptions = new() { WriteIndented = true };

    private readonly JsonSerializerOptions _options;

    public CoreGenericJsonSerializerContext(JsonSerializerOptions options)
    {
        _options = options;
    }

    /// <summary>
    ///     The default <see cref="global::System.Text.Json.Serialization.JsonSerializerContext" /> associated with a
    ///     default <see cref="global::System.Text.Json.JsonSerializerOptions" /> instance.
    /// </summary>
    public static CoreGenericJsonSerializerContext Default { get; } = new(new(DefaultOptions));

    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        if (!type.IsGenericType)
        {
            return null;
        }

        Type genericType = type.GetGenericTypeDefinition();
        if (genericType == typeof(PagedResult<>))
        {
            // Todo: Implement a custom JsonTypeInfo for PagedResult<T> if needed
            return JsonTypeInfo.CreateJsonTypeInfo(type, _options);
        }

        return null;
    }
}
