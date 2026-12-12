using System.Text.Json.Serialization;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener;

/// <summary>Defines JsonSerializerContext for public UrlShortener module types.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ShortUrlDto))]
public partial class UrlShortenerJsonSerializerContextPublic : JsonSerializerContext;
