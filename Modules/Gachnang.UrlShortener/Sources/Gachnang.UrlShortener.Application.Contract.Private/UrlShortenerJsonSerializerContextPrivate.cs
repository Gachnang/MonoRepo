using System.Text.Json.Serialization;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener;

/// <summary>Defines JsonSerializerContext for private UrlShortener module types.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ShortUrlDto))]
[JsonSerializable(typeof(ShortUrlCreateDto))]
public partial class UrlShortenerJsonSerializerContextPrivate : JsonSerializerContext;
